using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Clinica_odonto_compII.Controllers
{
    [Papel("medico")]
    public class MedicoController : Controller
    {
        private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(25) };
        private readonly AppDbContext _db;
        private readonly AgendaService _agenda;
        private readonly IConfiguration _config;

        public MedicoController(AppDbContext db, AgendaService agenda, IConfiguration config)
        {
            _db = db;
            _agenda = agenda;
            _config = config;
        }

        public class OdontogramaRequest
        {
            public int PacienteId { get; set; }
            public string? OdontogramaJson { get; set; }
        }

        private int? GetMedicoId() => HttpContext.Session.GetInt32("MedicoId");

        // ==================== AGENDA DO DIA & CONSULTAS / RETORNOS ====================
        public IActionResult Index(bool mostrarTodas = false, bool apenasRetornos = false)
        {
            var medicoId = GetMedicoId();
            if (medicoId == null) return RedirectToAction("Logout", "Login");

            var hoje = DateTime.Today;

            var consultasHoje = _db.Consultas
             .Include(c => c.Paciente)
             .Include(c => c.Sala)
             .Where(c => c.MedicoId == medicoId.Value && c.Data == hoje && c.StatusValidacao == "Confirmada")
             .OrderBy(c => c.Horario)
             .ToList();

         var query = _db.Consultas
             .Include(c => c.Paciente)
             .Include(c => c.Sala)
             .Where(c => c.MedicoId == medicoId.Value && c.StatusValidacao == "Confirmada")
             .AsQueryable();

            if (!mostrarTodas)
                query = query.Where(c => c.Data >= hoje);

            if (apenasRetornos)
                query = query.Where(c => c.EhRetorno);

            ViewBag.Medico = _db.Medicos.Find(medicoId.Value);
            ViewBag.ConsultasHoje = consultasHoje;
            ViewBag.Pacientes = _db.Pacientes.Where(p => p.Ativo).OrderBy(p => p.Nome).ToList();
            ViewBag.Salas = _db.Salas.OrderBy(s => s.Nome).ToList();
            ViewBag.MostrarTodas = mostrarTodas;
            ViewBag.ApenasRetornos = apenasRetornos;

            return View(query.OrderBy(c => c.Data).ThenBy(c => c.Horario).ToList());
        }

        [HttpPost]
        public IActionResult AgendarConsulta(int pacienteId, int? salaId, DateTime data, string horario, string procedimento, bool ehRetorno = false)
        {
            var medicoId = GetMedicoId();
            if (medicoId == null) return RedirectToAction("Logout", "Login");

            if (string.IsNullOrWhiteSpace(horario))
            {
                TempData["Erro"] = "Selecione um horário livre na grade.";
                return RedirectToAction("Index");
            }

            var (sucesso, mensagem, _) = _agenda.Agendar(
                pacienteId, medicoId.Value, data, horario, procedimento, salaId, ehRetorno, origem: "Dentista");

            TempData[sucesso ? "Sucesso" : "Erro"] = mensagem;
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult EditarConsulta(int id, int? salaId, DateTime data, string horario, string procedimento, bool ehRetorno = false)
        {
            var medicoId = GetMedicoId();
            if (medicoId == null) return RedirectToAction("Logout", "Login");

            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == id && c.MedicoId == medicoId.Value);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consultas finalizadas não podem ser editadas (RNF022).";
                return RedirectToAction("Index");
            }

            var dia = data.Date;
            bool conflito = _db.Consultas.Any(c => c.Id != id && c.MedicoId == medicoId.Value && c.Data == dia && c.Horario == horario);
            if (conflito)
            {
                TempData["Erro"] = "Você já tem outro atendimento neste dia e horário.";
                return RedirectToAction("Index");
            }

            consulta.SalaId = salaId;
            consulta.Data = dia;
            consulta.Horario = horario;
            consulta.Procedimento = procedimento.Trim();
            consulta.EhRetorno = ehRetorno;
            _db.SaveChanges();

            TempData["Sucesso"] = "Consulta atualizada com sucesso!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ExcluirConsulta(int id)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas
                .Include(c => c.Receituarios)
                .Include(c => c.Atestados)
                .Include(c => c.PedidosExame)
                .FirstOrDefault(c => c.Id == id && c.MedicoId == medicoId);

            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Não é possível excluir uma consulta já finalizada (RNF011).";
                return RedirectToAction("Index");
            }

            bool temDocumentos = consulta.Receituarios.Any()
                || consulta.Atestados.Any()
                || consulta.PedidosExame.Any()
                || _db.TermosConsentimento.Any(t => t.ConsultaId == id)
                || _db.NotasFiscais.Any(n => n.ConsultaId == id)
                || _db.ItensOrcamento.Any(i => i.ConsultaId == id)
                || _db.Consultas.Any(c => c.ConsultaOrigemId == id);

            if (temDocumentos)
            {
                TempData["Erro"] = "Exclusão bloqueada (RNF011): esta consulta já possui documentos clínicos, TCLE, orçamento, nota fiscal ou retorno vinculado.";
                return RedirectToAction("Index");
            }

            _db.Consultas.Remove(consulta);
            _db.SaveChanges();

            TempData["Sucesso"] = "Consulta excluída e horário liberado na agenda.";
            return RedirectToAction("Index");
        }

        // ==================== ATENDIMENTO CLÍNICO ====================
        public IActionResult Atendimento(int id)
        {
            var medicoId = GetMedicoId();
            if (medicoId == null) return RedirectToAction("Logout", "Login");

            var consulta = _db.Consultas
                .Include(c => c.Paciente).ThenInclude(p => p!.Convenio)
                .Include(c => c.Paciente).ThenInclude(p => p!.HistoricoPesos.OrderByDescending(h => h.DataEdicao))
                .Include(c => c.Medico)
                .Include(c => c.Sala)
                .Include(c => c.Receituarios)
                .Include(c => c.Atestados)
                .Include(c => c.PedidosExame)
                .FirstOrDefault(c => c.Id == id && c.MedicoId == medicoId.Value);

            if (consulta == null)
            {
                TempData["Erro"] = "Consulta não encontrada na sua agenda.";
                return RedirectToAction("Index");
            }

            ViewBag.Medicamentos = _db.Medicamentos.OrderBy(m => m.NomeDose).ToList();
            ViewBag.Cids = _db.Cids.OrderBy(c => c.Codigo).ToList();
            ViewBag.Salas = _db.Salas.OrderBy(s => s.Nome).ToList();
            ViewBag.HistoricoConsultas = _db.Consultas
                .Include(c => c.Medico)
                .Where(c => c.PacienteId == consulta.PacienteId && c.Id != consulta.Id)
                .OrderByDescending(c => c.Data)
                .Take(10)
                .ToList();

            return View(consulta);
        }

        [HttpPost]
        public IActionResult SalvarProntuario(int consultaId, string? prontuario)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consulta já finalizada: prontuário bloqueado contra alterações (RNF022).";
                return RedirectToAction("Atendimento", new { id = consultaId });
            }

            consulta.Prontuario = prontuario;
            _db.SaveChanges();
            TempData["Sucesso"] = "Prontuário salvo!";
            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        public IActionResult AdicionarReceita(
            int consultaId,
            string? tipoReceita,
            string[]? medicamentoDose,
            string[]? quantidade,
            string[]? posologiaTempo,
            string? cidCodigo,
            bool enviadaHistorico = true,
            bool confirmarRiscoClinico = false,
            [FromServices] AuditoriaService? auditoria = null)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consulta já finalizada: não é permitido emitir ou alterar receitas (RNF022).";
                return RedirectToAction("Atendimento", new { id = consultaId, aba = "documentos" });
            }

            var tipo = tipoReceita is "Antimicrobiano" or "ControleEspecial" ? tipoReceita : "Simples";
            var itens = new List<ItemReceita>();
            int totalLinhas = medicamentoDose?.Length ?? 0;

            for (int i = 0; i < totalLinhas; i++)
            {
                var med = (medicamentoDose?[i] ?? "").Trim();
                var qtd = (quantidade != null && i < quantidade.Length ? quantidade[i] : "")?.Trim() ?? "";
                var pos = (posologiaTempo != null && i < posologiaTempo.Length ? posologiaTempo[i] : "")?.Trim();

                if (string.IsNullOrWhiteSpace(med)) continue;

                itens.Add(new ItemReceita
                {
                    MedicamentoDose = med,
                    Quantidade = string.IsNullOrWhiteSpace(qtd) ? "Uso conforme prescrição" : qtd,
                    PosologiaTempo = pos
                });
            }

            if (!itens.Any())
            {
                TempData["Erro"] = "Informe pelo menos 1 medicamento no receituário.";
                return RedirectToAction("Atendimento", new { id = consultaId, aba = "documentos" });
            }

            if (tipo == "ControleEspecial" && itens.Count > 3)
            {
                TempData["Erro"] = "Bloqueado (Portaria SVS/MS nº 344/1998): Receituário de Controle Especial (Lista C1) permite no máximo 3 substâncias por folha.";
                return RedirectToAction("Atendimento", new { id = consultaId, aba = "documentos" });
            }

            // ALERTA CRUZADO: ANAMNESE x RECEITUÁRIO
            var alertasClinicos = SegurancaClinicaService.VerificarPrescricao(consulta.Paciente, itens);
            if (alertasClinicos.Any() && !confirmarRiscoClinico)
            {
                auditoria?.Registrar(HttpContext, "Prescrição Bloqueada (Alerta Clínico)",
                    $"Paciente: {consulta.Paciente?.Nome} | {string.Join(" || ", alertasClinicos)}");
                TempData["Erro"] = "PRESCRIÇÃO BLOQUEADA POR SEGURANÇA CLÍNICA: " + string.Join(" | ", alertasClinicos) +
                    " — Para sobrescrever sob sua responsabilidade técnica, marque a confirmação de ciência no formulário.";
                return RedirectToAction("Atendimento", new { id = consultaId, aba = "documentos" });
            }

            _db.Receituarios.Add(new Receituario
            {
                ConsultaId = consulta.Id,
                PacienteId = consulta.PacienteId,
                MedicoId = consulta.MedicoId,
                TipoReceita = tipo,
                ItensJson = JsonSerializer.Serialize(itens),
                MedicamentoDose = string.Join(" + ", itens.Select(x => x.MedicamentoDose)),
                Quantidade = itens.Count == 1 ? itens[0].Quantidade : $"{itens.Count} medicamentos prescritos",
                PosologiaTempo = itens.Count == 1
                    ? itens[0].PosologiaTempo
                    : string.Join(" | ", itens.Select((x, idx) => $"{idx + 1}) {x.MedicamentoDose} ({x.Quantidade}): {x.PosologiaTempo}")),
                CidCodigo = string.IsNullOrWhiteSpace(cidCodigo) ? null : cidCodigo.Trim(),
                DataCriacao = DateTime.Now,
                EnviadaHistorico = enviadaHistorico
            });
            _db.SaveChanges();

            if (alertasClinicos.Any())
            {
                auditoria?.Registrar(HttpContext, "Prescrição Emitida com Ciência de Risco",
                    $"Paciente: {consulta.Paciente?.Nome} | Alertas assumidos pelo profissional: {string.Join(" || ", alertasClinicos)}");
            }

            TempData["Sucesso"] = $"Receituário ({tipo}) emitido com {itens.Count} medicamento(s)!" +
                (alertasClinicos.Any() ? " (Ciência de alerta clínico registrada na auditoria.)" : "");
            return RedirectToAction("Atendimento", new { id = consultaId, aba = "documentos" });
        }

        [HttpPost]
        public IActionResult ExcluirReceita(int id, int consultaId)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Bloqueado: consulta finalizada não permite alterar receitas (RNF022).";
                return RedirectToAction("Atendimento", new { id = consultaId });
            }

            var rec = _db.Receituarios.FirstOrDefault(r => r.Id == id && r.ConsultaId == consultaId);
            if (rec != null)
            {
                _db.Receituarios.Remove(rec);
                _db.SaveChanges();
                TempData["Sucesso"] = "Receita removida.";
            }
            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        public IActionResult AdicionarAtestado(int consultaId, string motivo, string dias, string? cidCodigo)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consulta já finalizada: não é permitido emitir ou alterar atestados (RNF022).";
                return RedirectToAction("Atendimento", new { id = consultaId });
            }

            _db.Atestados.Add(new Atestado
            {
                ConsultaId = consulta.Id,
                PacienteId = consulta.PacienteId,
                MedicoId = consulta.MedicoId,
                Motivo = motivo.Trim(),
                Dias = dias.Trim(),
                CidCodigo = string.IsNullOrWhiteSpace(cidCodigo) ? null : cidCodigo.Trim(),
                DataCriacao = DateTime.Now
            });
            _db.SaveChanges();

            TempData["Sucesso"] = "Atestado emitido com sucesso!";
            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        public IActionResult ExcluirAtestado(int id, int consultaId)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Bloqueado: consulta finalizada não permite alterar atestados (RNF022).";
                return RedirectToAction("Atendimento", new { id = consultaId });
            }

            var at = _db.Atestados.FirstOrDefault(a => a.Id == id && a.ConsultaId == consultaId);
            if (at != null)
            {
                _db.Atestados.Remove(at);
                _db.SaveChanges();
                TempData["Sucesso"] = "Atestado removido.";
            }
            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        public IActionResult AdicionarPedidoExame(int consultaId, string tipoExame, string motivoSolicitacao, string? localizacao, string? cidCodigo)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consulta já finalizada: não é permitido emitir ou alterar pedidos de exame (RNF022).";
                return RedirectToAction("Atendimento", new { id = consultaId });
            }

            _db.PedidosExame.Add(new PedidoExame
            {
                ConsultaId = consulta.Id,
                PacienteId = consulta.PacienteId,
                MedicoId = consulta.MedicoId,
                TipoExame = tipoExame.Trim(),
                MotivoSolicitacao = motivoSolicitacao.Trim(),
                Localizacao = localizacao?.Trim(),
                CidCodigo = string.IsNullOrWhiteSpace(cidCodigo) ? null : cidCodigo.Trim(),
                DataCriacao = DateTime.Now
            });
            _db.SaveChanges();

            TempData["Sucesso"] = "Pedido de exame emitido com sucesso!";
            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        public IActionResult ExcluirPedidoExame(int id, int consultaId)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);
            if (consulta == null) return RedirectToAction("Index");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Bloqueado: consulta finalizada não permite alterar pedidos de exame (RNF022).";
                return RedirectToAction("Atendimento", new { id = consultaId });
            }

            var ex = _db.PedidosExame.FirstOrDefault(e => e.Id == id && e.ConsultaId == consultaId);
            if (ex != null)
            {
                _db.PedidosExame.Remove(ex);
                _db.SaveChanges();
                TempData["Sucesso"] = "Pedido de exame removido.";
            }
            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        public IActionResult FinalizarConsulta(int consultaId, string? prontuario)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas
                .Include(c => c.Sala)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

            if (consulta == null) return RedirectToAction("Index");

            if (!string.IsNullOrWhiteSpace(prontuario))
                consulta.Prontuario = prontuario;

            consulta.Finalizada = true;

            if (consulta.Sala != null)
            {
                consulta.Sala.StatusLimpeza = "Aguardando Limpeza";
                consulta.Sala.Observacao = $"Atendimento encerrado às {DateTime.Now:HH:mm} ({consulta.Procedimento})";
            }

            _db.SaveChanges();
            TempData["Sucesso"] = "🔒 Consulta finalizada! Documentos clínicos travados (RNF022) e sala sinalizada para higienização.";
            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        public IActionResult AgendarRetorno(int consultaOrigemId, DateTime data, string horario, int? salaId, string? procedimento)
        {
            var medicoId = GetMedicoId();
            if (medicoId == null) return RedirectToAction("Logout", "Login");

            var origem = _db.Consultas.FirstOrDefault(c => c.Id == consultaOrigemId && c.MedicoId == medicoId.Value);
            if (origem == null) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(horario))
            {
                TempData["Erro"] = "Selecione um horário livre para o retorno.";
                return RedirectToAction("Atendimento", new { id = consultaOrigemId });
            }

            var desc = string.IsNullOrWhiteSpace(procedimento) ? $"Retorno — {origem.Procedimento}" : procedimento.Trim();
            var (sucesso, mensagem, _) = _agenda.Agendar(
                origem.PacienteId, medicoId.Value, data, horario, desc,
                salaId ?? origem.SalaId, ehRetorno: true, consultaOrigemId: origem.Id, origem: "Dentista");

            TempData[sucesso ? "Sucesso" : "Erro"] = mensagem;
            return RedirectToAction("Atendimento", new { id = consultaOrigemId });
        }

        // ==================== ODONTOGRAMA + ANAMNESE + RESUMO IA ====================
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public IActionResult SalvarOdontograma([FromBody] OdontogramaRequest? req)
        {
            try
            {
                if (req == null || req.PacienteId <= 0)
                    return Json(new { sucesso = false, mensagem = "Dados inválidos enviados pelo navegador." });

                var paciente = _db.Pacientes.FirstOrDefault(p => p.Id == req.PacienteId);
                if (paciente == null)
                    return Json(new { sucesso = false, mensagem = "Paciente não encontrado." });

                paciente.OdontogramaJson = string.IsNullOrWhiteSpace(req.OdontogramaJson) ? "{}" : req.OdontogramaJson;
                paciente.DataEdicao = DateTime.Now;
                _db.SaveChanges();

                return Json(new { sucesso = true, mensagem = "Odontograma salvo na ficha do paciente!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERRO SalvarOdontograma: " + ex);
                return Json(new { sucesso = false, mensagem = "Erro no banco: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult SalvarAnamnese(int consultaId, string[]? anamneseAlertas, string? alergiasObs)
        {
            try
            {
                var medicoId = GetMedicoId();
                var consulta = _db.Consultas
                    .Include(c => c.Paciente)
                    .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

                if (consulta?.Paciente == null)
                {
                    TempData["Erro"] = "Não foi possível localizar a consulta ou o paciente para salvar a anamnese.";
                    return RedirectToAction("Index");
                }

                consulta.Paciente.AnamneseAlertas = anamneseAlertas != null && anamneseAlertas.Length > 0
                    ? string.Join(",", anamneseAlertas)
                    : null;
                consulta.Paciente.AlergiasObs = alergiasObs?.Trim();
                consulta.Paciente.DataEdicao = DateTime.Now;
                _db.SaveChanges();

                TempData["Sucesso"] = "Alertas de anamnese salvos na ficha do paciente!";
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERRO SalvarAnamnese: " + ex);
                TempData["Erro"] = "Erro ao salvar anamnese: " + ex.Message;
            }

            return RedirectToAction("Atendimento", new { id = consultaId });
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ResumirHistoricoIa(int consultaId)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

            if (consulta?.Paciente == null) return NotFound();

            var pac = consulta.Paciente;
            var anteriores = _db.Consultas
                .Include(c => c.Medico)
                .Where(c => c.PacienteId == pac.Id && c.Id != consulta.Id)
                .OrderByDescending(c => c.Data)
                .Take(8)
                .ToList();

            var receitas = _db.Receituarios
                .Where(r => r.PacienteId == pac.Id)
                .OrderByDescending(r => r.DataCriacao)
                .Take(5)
                .ToList();

            var alertasTxt = string.IsNullOrWhiteSpace(pac.AnamneseAlertas) ? "Nenhum alerta marcado" : pac.AnamneseAlertas;
            var obsTxt = string.IsNullOrWhiteSpace(pac.AlergiasObs) ? "Nenhuma" : pac.AlergiasObs;
            var odontoTxt = string.IsNullOrWhiteSpace(pac.OdontogramaJson) ? "Sem marcações" : pac.OdontogramaJson;
            var histTxt = anteriores.Any()
                ? string.Join("\n", anteriores.Select(a => $"- {a.Data:dd/MM/yyyy} ({a.Procedimento}): {a.Prontuario ?? "Sem evolução"}"))
                : "Primeira consulta registrada.";
            var recTxt = receitas.Any()
                ? string.Join(", ", receitas.Select(r => $"{r.MedicamentoDose} ({r.DataCriacao:dd/MM/yy})"))
                : "Nenhuma receita anterior.";

            var endpoint = _config["IA:Endpoint"];
            var apiKey = _config["IA:ApiKey"];
            var modelo = _config["IA:Modelo"];
            bool ehLocal = !string.IsNullOrWhiteSpace(endpoint) &&
                           (endpoint.Contains("localhost", StringComparison.OrdinalIgnoreCase) || endpoint.Contains("127.0.0.1"));

            if (!string.IsNullOrWhiteSpace(endpoint) && !string.IsNullOrWhiteSpace(modelo) &&
                (ehLocal || (!string.IsNullOrWhiteSpace(apiKey) && !apiKey.Contains("COLE_SUA_CHAVE"))))
            {
                try
                {
                    var prompt = $"""
                    Gere um briefing clínico ultra-objetivo em português (máximo 4 bullet points curtos) para o dentista ler antes de iniciar o atendimento.
                    Destaque primeiro riscos/alergias, depois dentes alterados no odontograma e o histórico recente. Inclua 1 linha final com precauções odontológicas práticas para os alertas encontrados.

                    Paciente: {pac.Nome}, {pac.Idade} anos, Sexo: {pac.SexoBiologico}, Sangue: {pac.TipoSanguineo ?? "N/I"}
                    Consulta atual: {consulta.Procedimento}
                    Alertas de Anamnese: {alertasTxt} | Obs: {obsTxt}
                    Odontograma (FDI): {odontoTxt}
                    Receitas recentes: {recTxt}
                    Histórico de consultas:
                    {histTxt}
                    """;

                    var payload = new
                    {
                        model = modelo,
                        messages = new[]
                        {
                            new { role = "system", content = "Você é um assistente clínico odontológico objetivo e preciso." },
                            new { role = "user", content = prompt }
                        },
                        temperature = 0.3,
                        max_tokens = 280
                    };

                    using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
                    if (!string.IsNullOrWhiteSpace(apiKey))
                        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                    req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                    using var resp = await _http.SendAsync(req);

                    if (resp.IsSuccessStatusCode)
                    {
                        var body = await resp.Content.ReadAsStringAsync();
                        using var doc = JsonDocument.Parse(body);
                        var texto = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                        if (!string.IsNullOrWhiteSpace(texto))
                            return Json(new { resumo = texto.Trim(), usouIa = true });
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Fallback Resumo Clínico: " + ex.Message);
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"• Alertas de Segurança: {alertasTxt}" + (obsTxt != "Nenhuma" ? $" ({obsTxt})" : ""));
            sb.AppendLine(anteriores.Any()
                ? $"• Último atendimento ({anteriores.First().Data:dd/MM/yyyy}): {anteriores.First().Procedimento} — {(anteriores.First().Prontuario ?? "sem notas")}."
                : "• Primeiro atendimento registrado no sistema.");
            sb.AppendLine($"• Medicações anteriores: {recTxt}");
            if (!string.IsNullOrWhiteSpace(pac.OdontogramaJson) && pac.OdontogramaJson != "{}")
                sb.AppendLine("• Odontograma com marcações registradas na ficha.");

            return Json(new { resumo = sb.ToString().Trim(), usouIa = false });
        }

        // ==================== DOCUMENTO PARA IMPRESSÃO / PDF ====================
        public IActionResult Documento(string tipo, int id)
        {
            ViewBag.Consultorio = _db.Consultorios.FirstOrDefault();
            ViewBag.Tipo = (tipo ?? "").ToLowerInvariant();

            switch (ViewBag.Tipo)
            {
                case "receita":
                    var rec = _db.Receituarios.Include(r => r.Paciente).Include(r => r.Medico).Include(r => r.Consulta).FirstOrDefault(r => r.Id == id);
                    if (rec == null) return NotFound();
                    ViewBag.Doc = rec;
                    break;

                case "atestado":
                    var at = _db.Atestados.Include(a => a.Paciente).Include(a => a.Medico).Include(a => a.Consulta).FirstOrDefault(a => a.Id == id);
                    if (at == null) return NotFound();
                    ViewBag.Doc = at;
                    break;

                case "exame":
                    var ex = _db.PedidosExame.Include(e => e.Paciente).Include(e => e.Medico).Include(e => e.Consulta).FirstOrDefault(e => e.Id == id);
                    if (ex == null) return NotFound();
                    ViewBag.Doc = ex;
                    break;

                default:
                    return NotFound();
            }

            return View();
        }

        // ==================== PACIENTES PELO DENTISTA ====================
        public IActionResult Pacientes(string? pesquisa, bool mostrarInativos = false)
        {
            var query = _db.Pacientes
                .Include(p => p.Convenio)
                .Include(p => p.HistoricoPesos.OrderByDescending(h => h.DataEdicao))
                .AsQueryable();

            if (!mostrarInativos)
                query = query.Where(p => p.Ativo);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.Trim().ToLower();
                query = query.Where(p =>
                    p.Nome.ToLower().Contains(termo) ||
                    p.Cpf.ToLower().Contains(termo) ||
                    p.Telefone.ToLower().Contains(termo));
            }

            ViewBag.Pesquisa = pesquisa ?? "";
            ViewBag.MostrarInativos = mostrarInativos;
            ViewBag.Convenios = _db.Convenios.Where(c => c.Ativo).OrderBy(c => c.Nome).ToList();
            return View(query.OrderBy(p => p.Nome).ToList());
        }

        [HttpPost]
        public IActionResult SalvarPaciente(
            int id, string nome, string cpf, string rg, string telefone, string? email,
            DateTime dataNascimento, string sexoBiologico, string nacionalidade,
            string? tipoSanguineo, string? peso, string? altura, int? convenioId)
        {
            var cpfLimpo = (cpf ?? "").Trim();
            if (_db.Pacientes.Any(p => p.Cpf == cpfLimpo && p.Id != id))
            {
                TempData["Erro"] = "Já existe outro paciente com este CPF.";
                return RedirectToAction("Pacientes");
            }

            if (id == 0)
            {
                var p = new Paciente
                {
                    Nome = nome.Trim(),
                    Cpf = cpfLimpo,
                    Rg = rg.Trim(),
                    Telefone = telefone.Trim(),
                    Email = email?.Trim(),
                    DataNascimento = dataNascimento,
                    SexoBiologico = sexoBiologico,
                    Idade = AgendaService.CalcularIdade(dataNascimento),
                    Nacionalidade = string.IsNullOrWhiteSpace(nacionalidade) ? "Brasileira" : nacionalidade.Trim(),
                    TipoSanguineo = tipoSanguineo?.Trim(),
                    Peso = peso?.Trim(),
                    Altura = altura?.Trim(),
                    ConvenioId = convenioId,
                    StatusAtendimento = "Cadastrado pelo Dentista",
                    Ativo = true
                };
                _db.Pacientes.Add(p);
                _db.SaveChanges();

                if (!string.IsNullOrWhiteSpace(p.Peso))
                {
                    _db.HistoricoPesos.Add(new HistoricoPeso { PacienteId = p.Id, Peso = p.Peso, DataEdicao = DateTime.Now });
                    _db.SaveChanges();
                }

                TempData["Sucesso"] = $"Paciente {p.Nome} cadastrado!";
            }
            else
            {
                var p = _db.Pacientes.Find(id);
                if (p == null) return RedirectToAction("Pacientes");

                var pesoAnterior = p.Peso?.Trim();
                var pesoNovo = peso?.Trim();

                p.Nome = nome.Trim();
                p.Cpf = cpfLimpo;
                p.Rg = rg.Trim();
                p.Telefone = telefone.Trim();
                p.Email = email?.Trim();
                p.DataNascimento = dataNascimento;
                p.SexoBiologico = sexoBiologico;
                p.Idade = AgendaService.CalcularIdade(dataNascimento);
                p.Nacionalidade = string.IsNullOrWhiteSpace(nacionalidade) ? "Brasileira" : nacionalidade.Trim();
                p.TipoSanguineo = tipoSanguineo?.Trim();
                p.Peso = pesoNovo;
                p.Altura = altura?.Trim();
                p.ConvenioId = convenioId;
                p.DataEdicao = DateTime.Now;

                if (!string.IsNullOrWhiteSpace(pesoNovo) && pesoNovo != pesoAnterior)
                {
                    _db.HistoricoPesos.Add(new HistoricoPeso { PacienteId = p.Id, Peso = pesoNovo, DataEdicao = DateTime.Now });
                }

                _db.SaveChanges();
                TempData["Sucesso"] = $"Ficha de {p.Nome} atualizada!";
            }

            return RedirectToAction("Pacientes");
        }

        [HttpPost]
        public IActionResult InativarPaciente(int id)
        {
            var p = _db.Pacientes.Include(x => x.Usuario).FirstOrDefault(x => x.Id == id);
            if (p == null) return RedirectToAction("Pacientes");
            p.Ativo = false;
            p.DataEdicao = DateTime.Now;
            if (p.Usuario != null) p.Usuario.Ativo = false;
            _db.SaveChanges();
            TempData["Sucesso"] = $"Paciente {p.Nome} inativado (histórico preservado por lei — RNF007).";
            return RedirectToAction("Pacientes");
        }

        [HttpPost]
        public IActionResult ReativarPaciente(int id)
        {
            var p = _db.Pacientes.Include(x => x.Usuario).FirstOrDefault(x => x.Id == id);
            if (p == null) return RedirectToAction("Pacientes");
            p.Ativo = true;
            p.DataEdicao = DateTime.Now;
            if (p.Usuario != null) p.Usuario.Ativo = true;
            _db.SaveChanges();
            TempData["Sucesso"] = $"Paciente {p.Nome} reativado!";
            return RedirectToAction("Pacientes", new { mostrarInativos = true });
        }

        // ==================== CID, MEDICAMENTOS & MODELOS BASE ====================
        public IActionResult ClinicaConfig(string? pesquisaCid)
        {
            var medicoId = GetMedicoId();
            if (medicoId == null) return RedirectToAction("Logout", "Login");

            var cidsQuery = _db.Cids.AsQueryable();
            if (!string.IsNullOrWhiteSpace(pesquisaCid))
            {
                var termo = pesquisaCid.Trim().ToLower();
                cidsQuery = cidsQuery.Where(c =>
                    c.Codigo.ToLower().Contains(termo) ||
                    c.Descricao.ToLower().Contains(termo) ||
                    (c.Grupo != null && c.Grupo.ToLower().Contains(termo)));
            }

            ViewBag.Medico = _db.Medicos.Find(medicoId.Value);
            ViewBag.Cids = cidsQuery.OrderBy(c => c.Codigo).ToList();
            ViewBag.Medicamentos = _db.Medicamentos.OrderBy(m => m.NomeDose).ToList();
            ViewBag.PesquisaCid = pesquisaCid ?? "";
            return View();
        }

        [HttpPost]
        public IActionResult SalvarModelosBase(string? prontuarioBase, string? atestadoBase)
        {
            var medicoId = GetMedicoId();
            var medico = _db.Medicos.Find(medicoId);
            if (medico == null) return RedirectToAction("ClinicaConfig");

            medico.ProntuarioBase = prontuarioBase;
            medico.AtestadoBase = atestadoBase;
            _db.SaveChanges();

            TempData["Sucesso"] = "Prontuário base (RF002) e Atestado base (RF001) atualizados!";
            return RedirectToAction("ClinicaConfig");
        }

        [HttpPost]
        public IActionResult SalvarMedicamento(int id, string nomeDose)
        {
            var nomeLimpo = (nomeDose ?? "").Trim();
            if (string.IsNullOrWhiteSpace(nomeLimpo)) return RedirectToAction("ClinicaConfig");

            if (id == 0)
            {
                if (_db.Medicamentos.Any(m => m.NomeDose.ToLower() == nomeLimpo.ToLower()))
                {
                    TempData["Erro"] = "Medicamento já cadastrado.";
                    return RedirectToAction("ClinicaConfig");
                }
                _db.Medicamentos.Add(new Medicamento { NomeDose = nomeLimpo });
                TempData["Sucesso"] = "Medicamento adicionado!";
            }
            else
            {
                var med = _db.Medicamentos.Find(id);
                if (med != null)
                {
                    med.NomeDose = nomeLimpo;
                    TempData["Sucesso"] = "Medicamento atualizado!";
                }
            }

            _db.SaveChanges();
            return RedirectToAction("ClinicaConfig");
        }

        [HttpPost]
        public IActionResult ExcluirMedicamento(int id)
        {
            var med = _db.Medicamentos.Find(id);
            if (med != null)
            {
                _db.Medicamentos.Remove(med);
                _db.SaveChanges();
                TempData["Sucesso"] = "Medicamento excluído.";
            }
            return RedirectToAction("ClinicaConfig");
        }

        [HttpPost]
        public IActionResult SalvarCid(string codigo, string? grupo, string? subgrupo, string? classificacao, string descricao)
        {
            var cod = (codigo ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cod)) return RedirectToAction("ClinicaConfig");

            var existente = _db.Cids.Find(cod);
            if (existente == null)
            {
                _db.Cids.Add(new Cid
                {
                    Codigo = cod,
                    Grupo = grupo?.Trim(),
                    Subgrupo = subgrupo?.Trim(),
                    Classificacao = classificacao?.Trim(),
                    Descricao = descricao.Trim()
                });
                TempData["Sucesso"] = $"CID {cod} cadastrado!";
            }
            else
            {
                existente.Grupo = grupo?.Trim();
                existente.Subgrupo = subgrupo?.Trim();
                existente.Classificacao = classificacao?.Trim();
                existente.Descricao = descricao.Trim();
                TempData["Sucesso"] = $"CID {cod} atualizado!";
            }

            _db.SaveChanges();
            return RedirectToAction("ClinicaConfig");
        }

        [HttpPost]
        public IActionResult ExcluirCid(string codigo)
        {
            var cid = _db.Cids.Find(codigo);
            if (cid != null)
            {
                _db.Cids.Remove(cid);
                _db.SaveChanges();
                TempData["Sucesso"] = $"CID {codigo} removido.";
            }
            return RedirectToAction("ClinicaConfig");
        }
    }
}