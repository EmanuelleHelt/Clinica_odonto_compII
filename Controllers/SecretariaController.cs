using System;
using System.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clinica_odonto_compII.Controllers
{
    [Papel("secretaria")]
    public class SecretariaController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AgendaService _agenda;

        public SecretariaController(AppDbContext db, AgendaService agenda)
        {
            _db = db;
            _agenda = agenda;
        }

        // ==================== PACIENTES (RF008 / RNF005 / RNF007) ====================
        public IActionResult Index(string? pesquisa, bool mostrarInativos = false)
        {
            var query = _db.Pacientes
                .Include(p => p.Convenio)
                .Include(p => p.Usuario)
                .AsQueryable();

            if (!mostrarInativos)
                query = query.Where(p => p.Ativo);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.Trim().ToLower();
                query = query.Where(p =>
                    p.Nome.ToLower().Contains(termo) ||
                    p.Cpf.ToLower().Contains(termo) ||
                    p.Telefone.ToLower().Contains(termo) ||
                    p.Rg.ToLower().Contains(termo));
            }

            ViewBag.Pesquisa = pesquisa ?? "";
            ViewBag.MostrarInativos = mostrarInativos;
            return View(query.OrderBy(p => p.Nome).ToList());
        }

        [HttpGet]
        public IActionResult PacienteForm(int? id)
        {
            ViewBag.Convenios = _db.Convenios.Where(c => c.Ativo).OrderBy(c => c.Nome).ToList();

            if (id == null)
                return View(new Paciente { DataNascimento = new DateTime(2000, 1, 1), Nacionalidade = "Brasileira", StatusAtendimento = "Cadastrado" });

            var paciente = _db.Pacientes
                .Include(p => p.Usuario)
                .Include(p => p.HistoricoPesos.OrderByDescending(h => h.DataEdicao))
                .FirstOrDefault(p => p.Id == id.Value);

            if (paciente == null)
            {
                TempData["Erro"] = "Paciente não encontrado.";
                return RedirectToAction("Index");
            }

            return View(paciente);
        }

        [HttpPost]
        public IActionResult SalvarPaciente(
            int id, string nome, string cpf, string rg, string telefone, string? email,
            DateTime dataNascimento, string sexoBiologico, string nacionalidade,
            string? tipoSanguineo, string? peso, string? altura, int? convenioId,
            string? statusAtendimento, string? loginUsuario, string? senhaUsuario,
            string[]? anamneseAlertas, string? alergiasObs)
        {
            var cpfLimpo = (cpf ?? "").Trim();
            var rgLimpo = (rg ?? "").Trim();
            var loginNorm = (loginUsuario ?? "").Trim().ToLower();
            var alertasStr = anamneseAlertas != null && anamneseAlertas.Length > 0
                ? string.Join(",", anamneseAlertas)
                : null;

            if (_db.Pacientes.Any(p => p.Cpf == cpfLimpo && p.Id != id))
            {
                TempData["Erro"] = "Já existe outro paciente com este CPF.";
                return RedirectToAction("PacienteForm", new { id = id == 0 ? (int?)null : id });
            }

            if (id == 0)
            {
                int? novoUsuarioId = null;
                if (!string.IsNullOrWhiteSpace(loginNorm))
                {
                    if (_db.Usuarios.Any(u => u.Login == loginNorm))
                    {
                        TempData["Erro"] = "Este login já está em uso por outro usuário.";
                        return RedirectToAction("PacienteForm");
                    }

                    var novoUser = new Usuario
                    {
                        Login = loginNorm,
                        Email = email,
                        Senha = string.IsNullOrWhiteSpace(senhaUsuario) ? "123456" : senhaUsuario,
                        Papel = "paciente",
                        Ativo = true
                    };
                    _db.Usuarios.Add(novoUser);
                    _db.SaveChanges();
                    novoUsuarioId = novoUser.Id;
                }

                var paciente = new Paciente
                {
                    UsuarioId = novoUsuarioId,
                    Nome = nome.Trim(),
                    Cpf = cpfLimpo,
                    Rg = rgLimpo,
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
                    StatusAtendimento = string.IsNullOrWhiteSpace(statusAtendimento) ? "Cadastrado" : statusAtendimento.Trim(),
                    AnamneseAlertas = alertasStr,
                    AlergiasObs = alergiasObs?.Trim(),
                    DataCriacao = DateTime.Now,
                    Ativo = true
                };

                _db.Pacientes.Add(paciente);
                _db.SaveChanges();

                if (!string.IsNullOrWhiteSpace(paciente.Peso))
                {
                    _db.HistoricoPesos.Add(new HistoricoPeso { PacienteId = paciente.Id, Peso = paciente.Peso, DataEdicao = DateTime.Now });
                    _db.SaveChanges();
                }

                TempData["Sucesso"] = $"Paciente {paciente.Nome} cadastrado com sucesso!";
                return RedirectToAction("Index");
            }
            else
            {
                var paciente = _db.Pacientes.Include(p => p.Usuario).FirstOrDefault(p => p.Id == id);
                if (paciente == null)
                {
                    TempData["Erro"] = "Paciente não encontrado.";
                    return RedirectToAction("Index");
                }

                var pesoAnterior = paciente.Peso?.Trim();
                var pesoNovo = peso?.Trim();

                paciente.Nome = nome.Trim();
                paciente.Cpf = cpfLimpo;
                paciente.Rg = rgLimpo;
                paciente.Telefone = telefone.Trim();
                paciente.Email = email?.Trim();
                paciente.DataNascimento = dataNascimento;
                paciente.SexoBiologico = sexoBiologico;
                paciente.Idade = AgendaService.CalcularIdade(dataNascimento);
                paciente.Nacionalidade = string.IsNullOrWhiteSpace(nacionalidade) ? "Brasileira" : nacionalidade.Trim();
                paciente.TipoSanguineo = tipoSanguineo?.Trim();
                paciente.Peso = pesoNovo;
                paciente.Altura = altura?.Trim();
                paciente.ConvenioId = convenioId;
                paciente.StatusAtendimento = string.IsNullOrWhiteSpace(statusAtendimento) ? paciente.StatusAtendimento : statusAtendimento.Trim();
                paciente.AnamneseAlertas = alertasStr;
                paciente.AlergiasObs = alergiasObs?.Trim();
                paciente.DataEdicao = DateTime.Now;

                if (!string.IsNullOrWhiteSpace(pesoNovo) && pesoNovo != pesoAnterior)
                {
                    _db.HistoricoPesos.Add(new HistoricoPeso
                    {
                        PacienteId = paciente.Id,
                        Peso = pesoNovo,
                        DataEdicao = DateTime.Now
                    });
                }

                if (!string.IsNullOrWhiteSpace(loginNorm))
                {
                    if (paciente.Usuario == null)
                    {
                        if (_db.Usuarios.Any(u => u.Login == loginNorm))
                        {
                            TempData["Erro"] = "Este login já pertence a outro usuário.";
                            return RedirectToAction("PacienteForm", new { id });
                        }
                        var u = new Usuario
                        {
                            Login = loginNorm,
                            Email = email,
                            Senha = string.IsNullOrWhiteSpace(senhaUsuario) ? "123456" : senhaUsuario,
                            Papel = "paciente",
                            Ativo = paciente.Ativo
                        };
                        _db.Usuarios.Add(u);
                        _db.SaveChanges();
                        paciente.UsuarioId = u.Id;
                    }
                    else
                    {
                        if (_db.Usuarios.Any(u => u.Login == loginNorm && u.Id != paciente.Usuario.Id))
                        {
                            TempData["Erro"] = "Este login já pertence a outro usuário.";
                            return RedirectToAction("PacienteForm", new { id });
                        }
                        paciente.Usuario.Login = loginNorm;
                        paciente.Usuario.Email = email;
                        if (!string.IsNullOrWhiteSpace(senhaUsuario))
                            paciente.Usuario.Senha = senhaUsuario;
                    }
                }

                _db.SaveChanges();
                TempData["Sucesso"] = $"Ficha de {paciente.Nome} atualizada!";
                return RedirectToAction("Index");
            }
        }

        // RNF007: Exclusão lógica (nunca apagar fisicamente por exigência legal)
        [HttpPost]
        public IActionResult InativarPaciente(int id)
        {
            var paciente = _db.Pacientes.Include(p => p.Usuario).FirstOrDefault(p => p.Id == id);
            if (paciente == null) return RedirectToAction("Index");

            paciente.Ativo = false;
            paciente.DataEdicao = DateTime.Now;
            if (paciente.Usuario != null) paciente.Usuario.Ativo = false;

            _db.SaveChanges();
            TempData["Sucesso"] = $"Paciente {paciente.Nome} inativado (histórico preservado conforme legislação — RNF007).";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ReativarPaciente(int id)
        {
            var paciente = _db.Pacientes.Include(p => p.Usuario).FirstOrDefault(p => p.Id == id);
            if (paciente == null) return RedirectToAction("Index");

            paciente.Ativo = true;
            paciente.DataEdicao = DateTime.Now;
            if (paciente.Usuario != null) paciente.Usuario.Ativo = true;

            _db.SaveChanges();
            TempData["Sucesso"] = $"Paciente {paciente.Nome} reativado com sucesso!";
            return RedirectToAction("Index", new { mostrarInativos = true });
        }

        // ==================== CONSULTAS (RF004 / RF006 / RNF008 / RNF011 / RNF017) ====================
        public IActionResult Consultas(string? pesquisa, bool mostrarTodas = false)
        {
            var hoje = DateTime.Today;
            var query = _db.Consultas
                .Include(c => c.Paciente)
                .Include(c => c.Medico)
                .Include(c => c.Sala)
                .AsQueryable();

            if (!mostrarTodas)
                query = query.Where(c => c.Data >= hoje);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.Trim().ToLower();
                query = query.Where(c =>
                    (c.Paciente != null && c.Paciente.Nome.ToLower().Contains(termo)) ||
                    (c.Medico != null && c.Medico.Nome.ToLower().Contains(termo)) ||
                    c.Procedimento.ToLower().Contains(termo));
            }

            ViewBag.Pesquisa = pesquisa ?? "";
            ViewBag.MostrarTodas = mostrarTodas;
            ViewBag.Pacientes = _db.Pacientes.Where(p => p.Ativo).OrderBy(p => p.Nome).ToList();
            ViewBag.Medicos = _db.Medicos.OrderBy(m => m.Nome).ToList();
            ViewBag.Salas = _db.Salas.OrderBy(s => s.Nome).ToList();
            var lista = query
             .OrderByDescending(c => c.StatusValidacao == "Pendente")
             .ThenBy(c => c.Data)
             .ThenBy(c => c.Horario)
             .ToList();
            ViewBag.PendentesCount = lista.Count(c => c.StatusValidacao == "Pendente");
            return View(lista);
        }

        [HttpPost]
        public IActionResult AgendarConsulta(int pacienteId, int medicoId, int? salaId, DateTime data, string horario, string procedimento, bool ehRetorno = false)
        {
            if (string.IsNullOrWhiteSpace(horario))
            {
                TempData["Erro"] = "Selecione um horário livre na grade.";
                return RedirectToAction("Consultas");
            }

            var (sucesso, mensagem, _) = _agenda.Agendar(
                pacienteId, medicoId, data, horario, procedimento, salaId, ehRetorno, origem: "Recepcao");

            TempData[sucesso ? "Sucesso" : "Erro"] = mensagem;
            return RedirectToAction("Consultas");
        }

        [HttpPost]
        public IActionResult EditarConsulta(int id, int medicoId, int? salaId, DateTime data, string horario, string procedimento)
        {
            var consulta = _db.Consultas.Find(id);
            if (consulta == null)
            {
                TempData["Erro"] = "Consulta não encontrada.";
                return RedirectToAction("Consultas");
            }

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consultas finalizadas não podem ser alteradas.";
                return RedirectToAction("Consultas");
            }

            var dia = data.Date;
            bool conflito = _db.Consultas.Any(c => c.Id != id && c.MedicoId == medicoId && c.Data == dia && c.Horario == horario);
            if (conflito)
            {
                TempData["Erro"] = "Conflito de horário: o dentista já tem atendimento nesse dia e hora.";
                return RedirectToAction("Consultas");
            }

            consulta.MedicoId = medicoId;
            consulta.SalaId = salaId;
            consulta.Data = dia;
            consulta.Horario = horario;
            consulta.Procedimento = procedimento.Trim();
            _db.SaveChanges();

            TempData["Sucesso"] = "Consulta reagendada/atualizada com sucesso!";
            return RedirectToAction("Consultas");
        }

        [HttpPost]
        public IActionResult ExcluirConsulta(int id)
        {
            var consulta = _db.Consultas
                .Include(c => c.Receituarios)
                .Include(c => c.Atestados)
                .Include(c => c.PedidosExame)
                .FirstOrDefault(c => c.Id == id);

            if (consulta == null) return RedirectToAction("Consultas");

            if (consulta.Finalizada || consulta.Receituarios.Any() || consulta.Atestados.Any() || consulta.PedidosExame.Any())
            {
                TempData["Erro"] = "Não é permitido excluir consultas finalizadas ou que já possuem documentos clínicos emitidos.";
                return RedirectToAction("Consultas");
            }

            _db.Consultas.Remove(consulta);
            _db.SaveChanges();
            TempData["Sucesso"] = "Consulta excluída e horário liberado na agenda.";
            return RedirectToAction("Consultas");
        }

        // RNF017: Enviar lembrete de consulta para o paciente
        [HttpPost]
        public IActionResult EnviarLembrete(int id)
        {
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .Include(c => c.Medico)
                .FirstOrDefault(c => c.Id == id);

            if (consulta == null) return RedirectToAction("Consultas");

            consulta.LembreteEnviado = true;
            consulta.DataLembrete = DateTime.Now;
            _db.SaveChanges();

            var destino = !string.IsNullOrWhiteSpace(consulta.Paciente?.Email)
                ? $"{consulta.Paciente.Telefone} / {consulta.Paciente.Email}"
                : consulta.Paciente?.Telefone ?? "contato do paciente";

            TempData["Sucesso"] = $"🔔 Lembrete enviado para {consulta.Paciente?.Nome} ({destino}): consulta com {consulta.Medico?.Nome} em {consulta.Data:dd/MM/yyyy} às {consulta.Horario}.";
            return RedirectToAction("Consultas");
        }
        [HttpPost]
        public IActionResult AprovarConsulta(int id)
        {
            var consulta = _db.Consultas.Include(c => c.Paciente).FirstOrDefault(c => c.Id == id);
            if (consulta == null) return RedirectToAction("Consultas");

            consulta.StatusValidacao = "Confirmada";
            _db.SaveChanges();

            TempData["Sucesso"] = $"Consulta de {consulta.Paciente?.Nome} ({consulta.Data:dd/MM/yyyy} às {consulta.Horario}) validada e enviada para a agenda do dentista!";
            return RedirectToAction("Consultas");
        }

        [HttpPost]
        public IActionResult RecusarConsulta(int id)
        {
            var consulta = _db.Consultas.Include(c => c.Paciente).FirstOrDefault(c => c.Id == id);
            if (consulta == null) return RedirectToAction("Consultas");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consultas finalizadas não podem ser recusadas.";
                return RedirectToAction("Consultas");
            }

            consulta.StatusValidacao = "Recusada";
            _db.SaveChanges();

            TempData["Sucesso"] = $"Solicitação de {consulta.Paciente?.Nome} recusada e horário liberado novamente na agenda.";
            return RedirectToAction("Consultas");
        }

        // ==================== DENTISTAS (RF010 / RNF002) ====================
        public IActionResult Dentistas(string? pesquisa)
        {
            var query = _db.Medicos.Include(m => m.Usuario).AsQueryable();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.Trim().ToLower();
                query = query.Where(m =>
                    m.Nome.ToLower().Contains(termo) ||
                    m.Cro.ToLower().Contains(termo) ||
                    m.Especialidade.ToLower().Contains(termo));
            }

            ViewBag.Pesquisa = pesquisa ?? "";
            return View(query.OrderBy(m => m.Nome).ToList());
        }

        [HttpPost]
        public IActionResult SalvarDentista(int id, string nome, string cro, string cpf, string especialidade, string login, string? senha)
        {
            var loginNorm = (login ?? "").Trim().ToLower();
            var croLimpo = (cro ?? "").Trim();

            if (_db.Medicos.Any(m => m.Cro == croLimpo && m.Id != id))
            {
                TempData["Erro"] = "Já existe um dentista cadastrado com este CRO.";
                return RedirectToAction("Dentistas");
            }

            if (id == 0)
            {
                if (_db.Usuarios.Any(u => u.Login == loginNorm))
                {
                    TempData["Erro"] = "Esse login já pertence a outro usuário.";
                    return RedirectToAction("Dentistas");
                }

                var user = new Usuario
                {
                    Login = loginNorm,
                    Senha = string.IsNullOrWhiteSpace(senha) ? "123" : senha,
                    Papel = "medico",
                    Ativo = true
                };
                _db.Usuarios.Add(user);
                _db.SaveChanges();

                _db.Medicos.Add(new Medico
                {
                    UsuarioId = user.Id,
                    Nome = nome.Trim(),
                    Cro = croLimpo,
                    Cpf = cpf.Trim(),
                    Especialidade = especialidade.Trim(),
                    ProntuarioBase = "Queixa principal:\nAnamnese:\nExame clínico:\nProcedimento realizado:",
                    AtestadoBase = "Atesto para os devidos fins que o(a) paciente esteve sob cuidados odontológicos nesta data."
                });
                _db.SaveChanges();

                TempData["Sucesso"] = $"Dentista {nome} contratado e liberado no sistema!";
            }
            else
            {
                var medico = _db.Medicos.Include(m => m.Usuario).FirstOrDefault(m => m.Id == id);
                if (medico == null) return RedirectToAction("Dentistas");

                if (medico.Usuario != null && _db.Usuarios.Any(u => u.Login == loginNorm && u.Id != medico.Usuario.Id))
                {
                    TempData["Erro"] = "Esse login já está em uso.";
                    return RedirectToAction("Dentistas");
                }

                medico.Nome = nome.Trim();
                medico.Cro = croLimpo;
                medico.Cpf = cpf.Trim();
                medico.Especialidade = especialidade.Trim();

                if (medico.Usuario != null)
                {
                    medico.Usuario.Login = loginNorm;
                    if (!string.IsNullOrWhiteSpace(senha))
                        medico.Usuario.Senha = senha;
                }

                _db.SaveChanges();
                TempData["Sucesso"] = $"Cadastro de {medico.Nome} atualizado!";
            }

            return RedirectToAction("Dentistas");
        }

        // ==================== LIMPEZA DE SALAS ====================
        public IActionResult Salas()
        {
            return View(_db.Salas.OrderBy(s => s.Nome).ToList());
        }

        [HttpPost]
        public IActionResult AtualizarLimpeza(int id, string statusLimpeza, string? observacao)
        {
            var sala = _db.Salas.Find(id);
            if (sala == null) return RedirectToAction("Salas");

            sala.StatusLimpeza = statusLimpeza;
            sala.Observacao = observacao?.Trim();
            if (statusLimpeza == "Limpa")
                sala.UltimaLimpeza = DateTime.Now;

            _db.SaveChanges();
            TempData["Sucesso"] = $"Status da {sala.Nome} atualizado para '{statusLimpeza}'.";
            return RedirectToAction("Salas");
        }

        [HttpPost]
        public IActionResult CriarSala(string nome, string? observacao)
        {
            var nomeLimpo = (nome ?? "").Trim();
            if (string.IsNullOrWhiteSpace(nomeLimpo)) return RedirectToAction("Salas");

            if (_db.Salas.Any(s => s.Nome.ToLower() == nomeLimpo.ToLower()))
            {
                TempData["Erro"] = "Já existe uma sala com esse nome.";
                return RedirectToAction("Salas");
            }

            _db.Salas.Add(new Sala
            {
                Nome = nomeLimpo,
                StatusLimpeza = "Limpa",
                UltimaLimpeza = DateTime.Now,
                Observacao = observacao?.Trim()
            });
            _db.SaveChanges();
            TempData["Sucesso"] = $"Sala '{nomeLimpo}' adicionada ao controle de limpeza.";
            return RedirectToAction("Salas");
        }
    }
}