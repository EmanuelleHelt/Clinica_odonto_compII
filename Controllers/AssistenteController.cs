using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Clinica_odonto_compII.Controllers
{
    [Papel("paciente")]
    [Route("Assistente")]
    public class AssistenteController : Controller
    {
        private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(25) };
        private readonly AppDbContext _db;
        private readonly AgendaService _agenda;
        private readonly IConfiguration _config;

        public AssistenteController(AppDbContext db, AgendaService agenda, IConfiguration config)
        {
            _db = db;
            _agenda = agenda;
            _config = config;
        }

        public record MensagemRequest(string? Texto);
        public record AgendarRapidoRequest(int MedicoId, string DataIso, string Horario, string Procedimento);
        private record ChatMsg(string role, string content);

        [HttpPost("Mensagem")]
        public async Task<IActionResult> Mensagem([FromBody] MensagemRequest req)
        {
            var pacienteId = HttpContext.Session.GetInt32("PacienteId");
            if (pacienteId == null) return Unauthorized();

            var textoUsuario = (req?.Texto ?? "").Trim();
            if (string.IsNullOrWhiteSpace(textoUsuario)) textoUsuario = "oi";

            var sugestoesPadrao = new[]
            {
                "Quero marcar consulta",
                "Estou com dor de dente",
                "Quais convênios aceitam?",
                "Minhas consultas"
            };

            // Tenta responder com a IA real (com contexto vivo do banco + memória de sessão)
            var (okIa, respostaIa) = await TentarChamarIaAsync(pacienteId.Value, textoUsuario);

            if (okIa && !string.IsNullOrWhiteSpace(respostaIa))
            {
                var slots = new List<object>();
                var match = Regex.Match(respostaIa, @"\[SLOTS:([a-zA-Z]+)\]", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var categoria = match.Groups[1].Value.ToLowerInvariant();
                    slots = MontarSlotsDisponiveis(categoria);
                    respostaIa = Regex.Replace(respostaIa, @"\[SLOTS:[a-zA-Z]+\]", "", RegexOptions.IgnoreCase).Trim();
                }

                return Json(new
                {
                    resposta = respostaIa,
                    sugestoes = slots.Any()
                        ? new[] { "Quais convênios aceitam?", "Endereço e telefone" }
                        : sugestoesPadrao,
                    slots,
                    usouIa = true
                });
            }

            // Fallback automático se a IA estiver offline ou sem chave configurada
            return ResponderFallback(pacienteId.Value, textoUsuario, sugestoesPadrao);
        }

        private async Task<(bool Ok, string Resposta)> TentarChamarIaAsync(int pacienteId, string textoUsuario)
        {
            var endpoint = _config["IA:Endpoint"];
            var apiKey = _config["IA:ApiKey"];
            var modelo = _config["IA:Modelo"];

            if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(modelo))
                return (false, "");

            bool ehLocal = endpoint.Contains("localhost", StringComparison.OrdinalIgnoreCase)
                        || endpoint.Contains("127.0.0.1");

            if (!ehLocal && (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("COLE_SUA_CHAVE")))
                return (false, "");

            try
            {
                var systemPrompt = MontarContextoClinica(pacienteId);
                var historico = CarregarHistorico();

                var mensagens = new List<ChatMsg> { new("system", systemPrompt) };
                mensagens.AddRange(historico.TakeLast(8));
                mensagens.Add(new("user", textoUsuario));

                var payload = new
                {
                    model = modelo,
                    messages = mensagens,
                    temperature = 0.5,
                    max_tokens = 350
                };

                using var httpReq = new HttpRequestMessage(HttpMethod.Post, endpoint);
                if (!string.IsNullOrWhiteSpace(apiKey))
                    httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                httpReq.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                using var resp = await _http.SendAsync(httpReq);
                if (!resp.IsSuccessStatusCode) return (false, "");

                var body = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                var conteudo = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? "";

                if (!string.IsNullOrWhiteSpace(conteudo))
                {
                    historico.Add(new("user", textoUsuario));
                    historico.Add(new("assistant", conteudo));
                    SalvarHistorico(historico);
                    return (true, conteudo.Trim());
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Fallback IA ativado: " + ex.Message);
            }

            return (false, "");
        }

        private string MontarContextoClinica(int pacienteId)
        {
            var clinica = _db.Consultorios.FirstOrDefault();
            var paciente = _db.Pacientes.Include(p => p.Convenio).FirstOrDefault(p => p.Id == pacienteId);
            var convenios = _db.Convenios.Where(c => c.Ativo).Select(c => c.NomeFantasia ?? c.Nome).ToList();
            var medicos = _db.Medicos.Select(m => $"{m.Nome} ({m.Cro} - {m.Especialidade})").ToList();

            var hoje = DateTime.Today;
            var futuras = _db.Consultas
                .Include(c => c.Medico)
                .Where(c => c.PacienteId == pacienteId && c.Data >= hoje && !c.Finalizada)
                .OrderBy(c => c.Data).ThenBy(c => c.Horario)
                .Select(c => $"{c.Data:dd/MM/yyyy} às {c.Horario} - {c.Procedimento} com {c.Medico!.Nome}")
                .ToList();

            var qtdRec = _db.Receituarios.Count(r => r.PacienteId == pacienteId && r.EnviadaHistorico);
            var qtdAtest = _db.Atestados.Count(a => a.PacienteId == pacienteId);
            var qtdEx = _db.PedidosExame.Count(e => e.PacienteId == pacienteId);

            return $"""
            Você é a assistente virtual oficial da clínica odontológica '{clinica?.NomeClinica ?? "OdontoCare"}'.
            Responda sempre em português do Brasil, de forma acolhedora, clara e concisa (máximo 4 linhas).
            NUNCA invente diagnósticos definitivos nem prescreva medicamentos — oriente avaliação com o dentista.

            DADOS REAIS DA CLÍNICA:
            - Endereço: {clinica?.Endereco ?? "Não informado"}
            - Telefone: {clinica?.Telefone ?? "Não informado"}
            - Horário: {clinica?.HorarioFuncionamento ?? "Segunda a Sexta, 08:00 às 18:00"}
            - Convênios aceitos: {(convenios.Any() ? string.Join(", ", convenios) : "Apenas particular")}
            - Dentistas: {(medicos.Any() ? string.Join(" | ", medicos) : "Nenhum cadastrado")}

            DADOS DO PACIENTE LOGADO:
            - Nome: {paciente?.Nome ?? "Paciente"}
            - Convênio: {paciente?.Convenio?.NomeFantasia ?? "Particular"}
            - Próximas consultas: {(futuras.Any() ? string.Join("; ", futuras) : "Nenhuma agendada")}
            - Documentos no portal: {qtdRec} receita(s), {qtdAtest} atestado(s), {qtdEx} pedido(s) de exame.

            REGRA ESPECIAL DE AGENDAMENTO:
            Se o paciente quiser marcar/agendar consulta, perguntar horários livres ou relatar dor/sintoma odontológico, sugira que ele clique em um dos horários disponíveis abaixo e termine sua resposta EXATAMENTE com UMA destas tags (sem explicar a tag):
            - [SLOTS:urgencia] se houver dor, cárie, dente quebrado ou canal
            - [SLOTS:orto] se falar de aparelho, ortodontia ou gengiva/sangramento
            - [SLOTS:limpeza] se pedir limpeza ou profilaxia
            - [SLOTS:clareamento] se pedir clareamento
            - [SLOTS:retorno] se pedir retorno
            - [SLOTS:geral] para agendamento geral ou avaliação
            Caso o paciente NÃO esteja querendo agendar nem relatando sintomas, NÃO inclua nenhuma tag [SLOTS:...].
            """;
        }

        private List<object> MontarSlotsDisponiveis(string categoria)
        {
            string procedimento = categoria switch
            {
                "urgencia" => "Avaliação de Urgência / Dor de Dente",
                "orto" => "Avaliação Ortodôntica / Periodontal",
                "limpeza" => "Limpeza / Profilaxia",
                "clareamento" => "Avaliação para Clareamento Dental",
                "retorno" => "Consulta de Retorno",
                _ => "Avaliação Odontológica"
            };

            string? filtroEsp = categoria switch
            {
                "urgencia" => "endo",
                "orto" => "orto",
                _ => null
            };

            var medicos = _db.Medicos.ToList();
            var medicoEscolhido = (!string.IsNullOrEmpty(filtroEsp)
                ? medicos.FirstOrDefault(m => m.Especialidade.ToLowerInvariant().Contains(filtroEsp))
                : null) ?? medicos.FirstOrDefault();

            var slots = new List<object>();
            if (medicoEscolhido == null) return slots;

            for (int i = 0; i < 7 && slots.Count < 6; i++)
            {
                var dia = DateTime.Today.AddDays(i);
                if (dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

                foreach (var h in _agenda.ObterHorariosLivres(dia, medicoEscolhido.Id).Take(2))
                {
                    slots.Add(new
                    {
                        medicoId = medicoEscolhido.Id,
                        medicoNome = medicoEscolhido.Nome,
                        dataIso = dia.ToString("yyyy-MM-dd"),
                        dataTexto = dia == DateTime.Today ? "Hoje" : dia.ToString("dd/MM"),
                        horario = h,
                        procedimento
                    });
                    if (slots.Count >= 6) break;
                }
            }

            return slots;
        }

        private List<ChatMsg> CarregarHistorico()
        {
            var json = HttpContext.Session.GetString("ChatHistorico");
            if (string.IsNullOrEmpty(json)) return new();
            try { return JsonSerializer.Deserialize<List<ChatMsg>>(json) ?? new(); }
            catch { return new(); }
        }

        private void SalvarHistorico(List<ChatMsg> historico)
        {
            var cortado = historico.TakeLast(10).ToList();
            HttpContext.Session.SetString("ChatHistorico", JsonSerializer.Serialize(cortado));
        }

        private IActionResult ResponderFallback(int pacienteId, string texto, string[] sugestoesPadrao)
        {
            var txt = texto.ToLowerInvariant();
            var paciente = _db.Pacientes.Find(pacienteId);
            var primeiroNome = (paciente?.Nome ?? "Paciente").Split(' ')[0];

            if (Contem(txt, "marcar", "agendar", "consulta", "horario", "horário", "dor", "dente", "limpeza", "canal", "aparelho", "gengiva", "clareamento", "retorno"))
            {
                var cat = Contem(txt, "dor", "canal", "quebrou") ? "urgencia"
                        : Contem(txt, "aparelho", "gengiva") ? "orto"
                        : Contem(txt, "limpeza") ? "limpeza"
                        : Contem(txt, "clareamento") ? "clareamento"
                        : Contem(txt, "retorno") ? "retorno" : "geral";

                return Json(new
                {
                    resposta = $"Separei os próximos horários livres para você, {primeiroNome}. Clique em um abaixo para confirmar na hora:",
                    sugestoes = new[] { "Quais convênios aceitam?", "Endereço e telefone" },
                    slots = MontarSlotsDisponiveis(cat),
                    usouIa = false
                });
            }

            if (Contem(txt, "convenio", "convênio", "plano"))
            {
                var convs = _db.Convenios.Where(c => c.Ativo).Select(c => c.NomeFantasia ?? c.Nome).ToList();
                return Json(new
                {
                    resposta = $"Aceitamos: {(convs.Any() ? string.Join(", ", convs) : "Atendimento particular")}.",
                    sugestoes = sugestoesPadrao,
                    slots = Array.Empty<object>(),
                    usouIa = false
                });
            }

            var clinica = _db.Consultorios.FirstOrDefault();
            return Json(new
            {
                resposta = $"Olá, {primeiroNome}! Posso informar sobre a {clinica?.NomeClinica ?? "OdontoCare"}, seus agendamentos ou encontrar horários livres. Como posso ajudar?",
                sugestoes = sugestoesPadrao,
                slots = Array.Empty<object>(),
                usouIa = false
            });
        }

        [HttpPost("AgendarRapido")]
        public IActionResult AgendarRapido([FromBody] AgendarRapidoRequest req)
        {
            var pacienteId = HttpContext.Session.GetInt32("PacienteId");
            if (pacienteId == null) return Unauthorized();

            if (!DateTime.TryParse(req.DataIso, out var data))
                return Json(new { sucesso = false, mensagem = "Data inválida." });

            var (sucesso, mensagem, _) = _agenda.Agendar(
                pacienteId.Value,
                req.MedicoId,
                data,
                req.Horario,
                req.Procedimento,
                ehRetorno: req.Procedimento.Contains("Retorno", StringComparison.OrdinalIgnoreCase),
                origem: "AssistenteVirtual");

            if (!sucesso) return Json(new { sucesso = false, mensagem });

            var med = _db.Medicos.Find(req.MedicoId);
            return Json(new
            {
                sucesso = true,
                mensagem = $"⏳ Solicitação registrada! {req.Procedimento} com {med?.Nome} em {data:dd/MM/yyyy} às {req.Horario}. Aguarde a validação da Secretaria para confirmação."
            });
        }

        private static bool Contem(string texto, params string[] termos) =>
            termos.Any(t => texto.Contains(t, StringComparison.OrdinalIgnoreCase));
    }
}