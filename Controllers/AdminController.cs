using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clinica_odonto_compII.Controllers
{
    [Papel("admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AuditoriaService _auditoria;

        public AdminController(AppDbContext db, AuditoriaService auditoria)
        {
            _db = db;
            _auditoria = auditoria;
        }

        // ==================== DASHBOARD & GRÁFICOS + FINANCEIRO (RNF010 / RNF016) ====================
        public IActionResult Index()
        {
            var consultas = _db.Consultas
                .Include(c => c.Medico)
                .ToList();

            var itensOrcamento = _db.ItensOrcamento
                .Include(i => i.Consulta)
                .ToList();

            var hoje = DateTime.Today;

            ViewBag.TotalConsultas = consultas.Count;
            ViewBag.ConsultasHoje = consultas.Count(c => c.Data.Date == hoje);
            ViewBag.ConsultasFinalizadas = consultas.Count(c => c.Finalizada);
            ViewBag.TotalRetornos = consultas.Count(c => c.EhRetorno);
            ViewBag.TotalPacientesAtivos = _db.Pacientes.Count(p => p.Ativo);
            ViewBag.TotalMedicos = _db.Medicos.Count();
            ViewBag.TotalConveniosAtivos = _db.Convenios.Count(c => c.Ativo);
            ViewBag.TotalLogsAuditoria = _db.LogsAuditoria.Count();

            // Financeiro líquido (respeitando desconto da consulta)
            decimal faturamentoRecebido = 0m;
            decimal faturamentoAReceber = 0m;
            decimal faturamentoTotal = 0m;
            var recebidoPorMedico = new Dictionary<int, decimal>();

            foreach (var item in itensOrcamento)
            {
                var desc = item.Consulta?.DescontoPercentual ?? 0m;
                var liquido = Math.Round(item.Valor * (1m - (desc / 100m)), 2);
                faturamentoTotal += liquido;

                if (item.Status == "Pago")
                {
                    faturamentoRecebido += liquido;
                    if (item.Consulta != null)
                    {
                        recebidoPorMedico.TryGetValue(item.Consulta.MedicoId, out var atual);
                        recebidoPorMedico[item.Consulta.MedicoId] = atual + liquido;
                    }
                }
                else
                {
                    faturamentoAReceber += liquido;
                }
            }

            ViewBag.FaturamentoTotal = faturamentoTotal;
            ViewBag.FaturamentoRecebido = faturamentoRecebido;
            ViewBag.FaturamentoAReceber = faturamentoAReceber;

            // Gráfico 1: Movimentação de Consultas por Data
            var porData = consultas
                .GroupBy(c => c.Data.Date)
                .OrderBy(g => g.Key)
                .Select(g => new { Data = g.Key.ToString("dd/MM/yyyy"), Total = g.Count() })
                .ToList();

            ViewBag.LabelsDatasJson = JsonSerializer.Serialize(porData.Select(x => x.Data));
            ViewBag.ValoresDatasJson = JsonSerializer.Serialize(porData.Select(x => x.Total));

            // Gráfico 2: Origem dos Agendamentos
            var porOrigem = consultas
                .GroupBy(c => string.IsNullOrWhiteSpace(c.OrigemAgendamento) ? "Recepcao" : c.OrigemAgendamento)
                .Select(g => new { Origem = TraduzirOrigem(g.Key), Total = g.Count() })
                .OrderByDescending(x => x.Total)
                .ToList();

            ViewBag.LabelsOrigemJson = JsonSerializer.Serialize(porOrigem.Select(x => x.Origem));
            ViewBag.ValoresOrigemJson = JsonSerializer.Serialize(porOrigem.Select(x => x.Total));

            // Tabela de movimentação e receita por Dentista
            var medicos = _db.Medicos.OrderBy(m => m.Nome).ToList();
            ViewBag.ResumoMedicos = medicos.Select(m => new
            {
                m.Nome,
                m.Cro,
                m.Especialidade,
                Total = consultas.Count(c => c.MedicoId == m.Id),
                Finalizadas = consultas.Count(c => c.MedicoId == m.Id && c.Finalizada),
                EmAberto = consultas.Count(c => c.MedicoId == m.Id && !c.Finalizada),
                ReceitaPaga = recebidoPorMedico.TryGetValue(m.Id, out var r) ? r : 0m
            }).ToList();

            return View();
        }

        private static string TraduzirOrigem(string origem) => origem switch
        {
            "Recepcao" => "Recepção",
            "Dentista" => "Dentista",
            "PortalPaciente" => "Portal do Paciente",
            "AssistenteVirtual" => "Assistente Virtual",
            _ => origem
        };

        // ==================== AUDITORIA LGPD ====================
        public IActionResult Auditoria(string? pesquisa, string? papelFiltro)
        {
            var query = _db.LogsAuditoria.AsQueryable();

            if (!string.IsNullOrWhiteSpace(papelFiltro))
                query = query.Where(l => l.Papel == papelFiltro);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.Trim().ToLower();
                query = query.Where(l =>
                    l.UsuarioLogin.ToLower().Contains(termo) ||
                    l.Acao.ToLower().Contains(termo) ||
                    (l.Detalhes != null && l.Detalhes.ToLower().Contains(termo)));
            }

            ViewBag.Pesquisa = pesquisa ?? "";
            ViewBag.PapelFiltro = papelFiltro ?? "";

            var logs = query
                .OrderByDescending(l => l.DataHora)
                .Take(200)
                .ToList();

            return View(logs);
        }

        // ==================== EXPORTAÇÃO CSV (EXCEL PT-BR / LGPD) ====================
        public IActionResult ExportarConsultasCsv()
        {
            var consultas = _db.Consultas
                .Include(c => c.Medico)
                .Include(c => c.Sala)
                .OrderByDescending(c => c.Data)
                .ThenBy(c => c.Horario)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("ID;Data;Horario;Dentista;CRO;Especialidade;Sala;Procedimento;Retorno;CanalAgendamento;Status;DescontoPercentual");

            foreach (var c in consultas)
            {
                sb.AppendLine(string.Join(";",
                    c.Id,
                    c.Data.ToString("dd/MM/yyyy"),
                    Csv(c.Horario),
                    Csv(c.Medico?.Nome),
                    Csv(c.Medico?.Cro),
                    Csv(c.Medico?.Especialidade),
                    Csv(c.Sala?.Nome ?? "Sem sala"),
                    Csv(c.Procedimento),
                    c.EhRetorno ? "Sim" : "Nao",
                    Csv(TraduzirOrigem(c.OrigemAgendamento)),
                    c.Finalizada ? "Finalizada" : "Agendada",
                    c.DescontoPercentual.ToString("0.##")
                ));
            }

            _auditoria.Registrar(HttpContext, "Exportação CSV: Consultas", $"{consultas.Count} registro(s) exportado(s) sem dados sensíveis (RNF020/LGPD).");
            return GerarArquivoCsv(sb.ToString(), $"odontocare_consultas_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        public IActionResult ExportarFinanceiroCsv()
        {
            var itens = _db.ItensOrcamento
                .Include(i => i.Consulta).ThenInclude(c => c!.Medico)
                .OrderByDescending(i => i.DataCriacao)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("ID;DataLancamento;DataConsulta;Dentista;Procedimento;DenteRegiao;ValorBase;DescontoPercentual;ValorLiquido;StatusPagamento;ConsultaFinalizada");

            foreach (var i in itens)
            {
                var desc = i.Consulta?.DescontoPercentual ?? 0m;
                var liquido = Math.Round(i.Valor * (1m - (desc / 100m)), 2);

                sb.AppendLine(string.Join(";",
                    i.Id,
                    i.DataCriacao.ToString("dd/MM/yyyy HH:mm"),
                    i.Consulta?.Data.ToString("dd/MM/yyyy") ?? "",
                    Csv(i.Consulta?.Medico?.Nome),
                    Csv(i.Procedimento),
                    Csv(i.DenteRegiao ?? "Geral"),
                    i.Valor.ToString("0.00"),
                    desc.ToString("0.##"),
                    liquido.ToString("0.00"),
                    Csv(i.Status),
                    i.Consulta?.Finalizada == true ? "Sim" : "Nao"
                ));
            }

            _auditoria.Registrar(HttpContext, "Exportação CSV: Financeiro", $"{itens.Count} item(ns) de orçamento exportado(s).");
            return GerarArquivoCsv(sb.ToString(), $"odontocare_financeiro_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        public IActionResult ExportarAuditoriaCsv()
        {
            var logs = _db.LogsAuditoria
                .OrderByDescending(l => l.DataHora)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("ID;DataHora;Usuario;Papel;Acao;Detalhes");

            foreach (var l in logs)
            {
                sb.AppendLine(string.Join(";",
                    l.Id,
                    l.DataHora.ToString("dd/MM/yyyy HH:mm:ss"),
                    Csv(l.UsuarioLogin),
                    Csv(l.Papel),
                    Csv(l.Acao),
                    Csv(l.Detalhes)
                ));
            }

            _auditoria.Registrar(HttpContext, "Exportação CSV: Auditoria LGPD", $"{logs.Count} evento(s) exportado(s).");
            return GerarArquivoCsv(sb.ToString(), $"odontocare_auditoria_lgpd_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        private FileContentResult GerarArquivoCsv(string conteudo, string nomeArquivo)
        {
            var bom = Encoding.UTF8.GetPreamble();
            var bytes = Encoding.UTF8.GetBytes(conteudo);
            var completo = new byte[bom.Length + bytes.Length];
            Buffer.BlockCopy(bom, 0, completo, 0, bom.Length);
            Buffer.BlockCopy(bytes, 0, completo, bom.Length, bytes.Length);
            return File(completo, "text/csv; charset=utf-8", nomeArquivo);
        }

        private static string Csv(string? valor)
        {
            var limpo = (valor ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (limpo.Contains(';') || limpo.Contains('"'))
                return $"\"{limpo.Replace("\"", "\"\"")}\"";
            return limpo;
        }

        // ==================== GESTÃO DE USUÁRIOS & EQUIPE ====================
        public IActionResult Usuarios(string? pesquisa, string? papelFiltro)
        {
            var query = _db.Usuarios
                .Include(u => u.Medico)
                .Include(u => u.Recepcionista)
                .Include(u => u.Paciente)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(papelFiltro))
                query = query.Where(u => u.Papel == papelFiltro);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.Trim().ToLower();
                query = query.Where(u =>
                    u.Login.ToLower().Contains(termo) ||
                    (u.Email != null && u.Email.ToLower().Contains(termo)) ||
                    (u.Medico != null && (u.Medico.Nome.ToLower().Contains(termo) || u.Medico.Cro.ToLower().Contains(termo))) ||
                    (u.Recepcionista != null && u.Recepcionista.Nome.ToLower().Contains(termo)) ||
                    (u.Paciente != null && u.Paciente.Nome.ToLower().Contains(termo)));
            }

            ViewBag.Pesquisa = pesquisa ?? "";
            ViewBag.PapelFiltro = papelFiltro ?? "";
            ViewBag.UsuarioLogadoId = HttpContext.Session.GetInt32("UsuarioId") ?? 0;

            return View(query.OrderBy(u => u.Papel).ThenBy(u => u.Login).ToList());
        }

        [HttpPost]
        public IActionResult SalvarUsuario(
            int id, string login, string? email, string? senha, string papel,
            string? nomeCompleto, string? cpf, string? cro, string? especialidade)
        {
            var loginNorm = (login ?? "").Trim().ToLower();
            var emailLimpo = email?.Trim();
            var papelNorm = (papel ?? "admin").Trim().ToLower();

            if (string.IsNullOrWhiteSpace(loginNorm))
            {
                TempData["Erro"] = "Informe um login válido.";
                return RedirectToAction("Usuarios");
            }

            if (_db.Usuarios.Any(u => u.Login == loginNorm && u.Id != id))
            {
                TempData["Erro"] = "Já existe um usuário com este login.";
                return RedirectToAction("Usuarios");
            }

            if (papelNorm == "medico")
            {
                if (string.IsNullOrWhiteSpace(nomeCompleto) || string.IsNullOrWhiteSpace(cro) ||
                    string.IsNullOrWhiteSpace(cpf) || string.IsNullOrWhiteSpace(especialidade))
                {
                    TempData["Erro"] = "Para cadastrar dentista informe Nome, CRO, CPF e Especialidade (RNF002).";
                    return RedirectToAction("Usuarios");
                }

                var croLimpo = cro.Trim();
                if (_db.Medicos.Any(m => m.Cro == croLimpo && m.UsuarioId != id))
                {
                    TempData["Erro"] = "Já existe outro dentista cadastrado com este CRO.";
                    return RedirectToAction("Usuarios");
                }
            }
            else if (papelNorm == "secretaria")
            {
                if (string.IsNullOrWhiteSpace(nomeCompleto) || string.IsNullOrWhiteSpace(cpf))
                {
                    TempData["Erro"] = "Para cadastrar recepcionista informe Nome e CPF (RNF003).";
                    return RedirectToAction("Usuarios");
                }
            }

            if (id == 0)
            {
                if (string.IsNullOrWhiteSpace(senha))
                {
                    TempData["Erro"] = "Informe uma senha para o novo usuário (RNF004).";
                    return RedirectToAction("Usuarios");
                }

                var user = new Usuario
                {
                    Login = loginNorm,
                    Email = emailLimpo,
                    Senha = senha,
                    Papel = papelNorm,
                    Ativo = true
                };
                _db.Usuarios.Add(user);
                _db.SaveChanges();

                if (papelNorm == "medico")
                {
                    _db.Medicos.Add(new Medico
                    {
                        UsuarioId = user.Id,
                        Nome = nomeCompleto!.Trim(),
                        Cro = cro!.Trim(),
                        Cpf = cpf!.Trim(),
                        Especialidade = especialidade!.Trim(),
                        ProntuarioBase = "Queixa principal:\nAnamnese:\nExame clínico:\nProcedimento realizado:",
                        AtestadoBase = "Atesto para os devidos fins que o(a) paciente esteve sob cuidados odontológicos nesta data."
                    });
                    _db.SaveChanges();
                }
                else if (papelNorm == "secretaria")
                {
                    _db.Recepcionistas.Add(new Recepcionista
                    {
                        UsuarioId = user.Id,
                        Nome = nomeCompleto!.Trim(),
                        Cpf = cpf!.Trim()
                    });
                    _db.SaveChanges();
                }

                _auditoria.Registrar(HttpContext, "Usuário Criado", $"Login: {user.Login} | Nível: {user.Papel}");
                TempData["Sucesso"] = $"Usuário '{user.Login}' ({papelNorm}) criado com sucesso!";
            }
            else
            {
                var user = _db.Usuarios
                    .Include(u => u.Medico)
                    .Include(u => u.Recepcionista)
                    .Include(u => u.Paciente)
                    .FirstOrDefault(u => u.Id == id);

                if (user == null) return RedirectToAction("Usuarios");

                user.Login = loginNorm;
                user.Email = emailLimpo;
                if (!string.IsNullOrWhiteSpace(senha))
                    user.Senha = senha;

                if (user.Papel == "medico")
                {
                    if (user.Medico == null)
                    {
                        user.Medico = new Medico { UsuarioId = user.Id };
                        _db.Medicos.Add(user.Medico);
                    }
                    user.Medico.Nome = nomeCompleto!.Trim();
                    user.Medico.Cro = cro!.Trim();
                    user.Medico.Cpf = cpf!.Trim();
                    user.Medico.Especialidade = especialidade!.Trim();
                }
                else if (user.Papel == "secretaria")
                {
                    if (user.Recepcionista == null)
                    {
                        user.Recepcionista = new Recepcionista { UsuarioId = user.Id };
                        _db.Recepcionistas.Add(user.Recepcionista);
                    }
                    user.Recepcionista.Nome = nomeCompleto!.Trim();
                    user.Recepcionista.Cpf = cpf!.Trim();
                }

                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Usuário Atualizado", $"Login: {user.Login} | Nível: {user.Papel}");
                TempData["Sucesso"] = $"Usuário '{user.Login}' atualizado!";
            }

            return RedirectToAction("Usuarios");
        }

        [HttpPost]
        public IActionResult AlternarStatusUsuario(int id)
        {
            var logadoId = HttpContext.Session.GetInt32("UsuarioId");
            if (logadoId == id)
            {
                TempData["Erro"] = "Você não pode desativar o próprio usuário logado.";
                return RedirectToAction("Usuarios");
            }

            var user = _db.Usuarios.Find(id);
            if (user == null) return RedirectToAction("Usuarios");

            user.Ativo = !user.Ativo;
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "Status de Usuário Alterado", $"Login: {user.Login} -> {(user.Ativo ? "Ativo" : "Inativo")}");
            TempData["Sucesso"] = $"Usuário '{user.Login}' {(user.Ativo ? "ativado" : "desativado")} com sucesso.";
            return RedirectToAction("Usuarios");
        }

        [HttpPost]
        public IActionResult ExcluirUsuario(int id)
        {
            var logadoId = HttpContext.Session.GetInt32("UsuarioId");
            if (logadoId == id)
            {
                TempData["Erro"] = "Você não pode excluir o próprio usuário logado.";
                return RedirectToAction("Usuarios");
            }

            var user = _db.Usuarios
                .Include(u => u.Medico)
                .Include(u => u.Recepcionista)
                .Include(u => u.Paciente)
                .FirstOrDefault(u => u.Id == id);

            if (user == null) return RedirectToAction("Usuarios");

            if (user.Paciente != null)
            {
                user.Ativo = false;
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Acesso Paciente Desativado (Soft)", $"Login: {user.Login}");
                TempData["Erro"] = "Usuários vinculados a pacientes não podem ser apagados fisicamente (RNF007). O acesso foi desativado.";
                return RedirectToAction("Usuarios");
            }

            if (user.Medico != null)
            {
                bool temRegistros = _db.Consultas.Any(c => c.MedicoId == user.Medico.Id)
                    || _db.Receituarios.Any(r => r.MedicoId == user.Medico.Id)
                    || _db.Atestados.Any(a => a.MedicoId == user.Medico.Id)
                    || _db.PedidosExame.Any(e => e.MedicoId == user.Medico.Id);

                if (temRegistros)
                {
                    user.Ativo = false;
                    _db.SaveChanges();
                    _auditoria.Registrar(HttpContext, "Acesso Dentista Desativado (Soft)", $"Login: {user.Login}");
                    TempData["Erro"] = "Este dentista já possui consultas ou documentos clínicos vinculados. O acesso foi desativado para preservar o histórico.";
                    return RedirectToAction("Usuarios");
                }

                _db.Medicos.Remove(user.Medico);
            }

            if (user.Recepcionista != null)
                _db.Recepcionistas.Remove(user.Recepcionista);

            var loginExcluido = user.Login;
            _db.Usuarios.Remove(user);
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "Usuário Excluído", $"Login: {loginExcluido}");
            TempData["Sucesso"] = $"Usuário '{loginExcluido}' excluído permanentemente.";
            return RedirectToAction("Usuarios");
        }

        // ==================== CONVÊNIOS / PLANOS ====================
        public IActionResult Convenios()
        {
            return View(_db.Convenios.OrderBy(c => c.Nome).ToList());
        }

        [HttpPost]
        public IActionResult SalvarConvenio(int id, string nome, string? nomeFantasia, string registroAns, bool ativo = true)
        {
            var ans = (registroAns ?? "").Trim();
            if (_db.Convenios.Any(c => c.RegistroAns == ans && c.Id != id))
            {
                TempData["Erro"] = "Já existe um convênio cadastrado com este Registro ANS.";
                return RedirectToAction("Convenios");
            }

            if (id == 0)
            {
                _db.Convenios.Add(new Convenio
                {
                    Nome = nome.Trim(),
                    NomeFantasia = string.IsNullOrWhiteSpace(nomeFantasia) ? nome.Trim() : nomeFantasia.Trim(),
                    RegistroAns = ans,
                    Ativo = ativo
                });
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Convênio Cadastrado", $"{nome} (ANS: {ans})");
                TempData["Sucesso"] = $"Convênio '{nome}' cadastrado!";
            }
            else
            {
                var conv = _db.Convenios.Find(id);
                if (conv == null) return RedirectToAction("Convenios");

                conv.Nome = nome.Trim();
                conv.NomeFantasia = string.IsNullOrWhiteSpace(nomeFantasia) ? nome.Trim() : nomeFantasia.Trim();
                conv.RegistroAns = ans;
                conv.Ativo = ativo;
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Convênio Atualizado", $"{conv.Nome} (ANS: {ans})");
                TempData["Sucesso"] = $"Convênio '{conv.Nome}' atualizado!";
            }

            return RedirectToAction("Convenios");
        }

        [HttpPost]
        public IActionResult AlternarConvenio(int id)
        {
            var conv = _db.Convenios.Find(id);
            if (conv == null) return RedirectToAction("Convenios");

            conv.Ativo = !conv.Ativo;
            _db.SaveChanges();
            _auditoria.Registrar(HttpContext, "Convênio Status", $"{conv.NomeFantasia} -> {(conv.Ativo ? "Ativo" : "Inativo")}");
            TempData["Sucesso"] = $"Convênio '{conv.NomeFantasia}' {(conv.Ativo ? "ativado" : "desativado")}.";
            return RedirectToAction("Convenios");
        }

        [HttpPost]
        public IActionResult ExcluirConvenio(int id)
        {
            var conv = _db.Convenios.Find(id);
            if (conv == null) return RedirectToAction("Convenios");

            if (_db.Pacientes.Any(p => p.ConvenioId == id))
            {
                conv.Ativo = false;
                _db.SaveChanges();
                TempData["Erro"] = "Há pacientes vinculados a este convênio. Ele foi desativado em vez de excluído.";
                return RedirectToAction("Convenios");
            }

            var nomeConv = conv.Nome;
            _db.Convenios.Remove(conv);
            _db.SaveChanges();
            _auditoria.Registrar(HttpContext, "Convênio Excluído", nomeConv);
            TempData["Sucesso"] = "Convênio excluído com sucesso.";
            return RedirectToAction("Convenios");
        }

        // ==================== DADOS DO CONSULTÓRIO ====================
        [HttpGet]
        public IActionResult Consultorio()
        {
            var clinica = _db.Consultorios.FirstOrDefault() ?? new Consultorio();
            return View(clinica);
        }

        [HttpPost]
        public IActionResult Consultorio(int id, string nomeClinica, string cnpj, string endereco, string telefone, string? email, string? horarioFuncionamento)
        {
            var clinica = id > 0 ? _db.Consultorios.Find(id) : _db.Consultorios.FirstOrDefault();
            if (clinica == null)
            {
                clinica = new Consultorio();
                _db.Consultorios.Add(clinica);
            }

            clinica.NomeClinica = nomeClinica.Trim();
            clinica.Cnpj = cnpj.Trim();
            clinica.Endereco = endereco.Trim();
            clinica.Telefone = telefone.Trim();
            clinica.Email = email?.Trim();
            clinica.HorarioFuncionamento = horarioFuncionamento?.Trim();

            _db.SaveChanges();
            _auditoria.Registrar(HttpContext, "Dados do Consultório Atualizados", $"{clinica.NomeClinica} | CNPJ: {clinica.Cnpj}");
            TempData["Sucesso"] = "Informações do consultório atualizadas (refletidas nos documentos e no Assistente Virtual)!";
            return RedirectToAction("Consultorio");
        }
    }
}