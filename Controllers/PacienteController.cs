using System;
using System.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clinica_odonto_compII.Controllers
{
    [Papel("paciente")]
    public class PacienteController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AgendaService _agenda;

        public PacienteController(AppDbContext db, AgendaService agenda)
        {
            _db = db;
            _agenda = agenda;
        }

        public IActionResult Index()
        {
            var pacienteId = HttpContext.Session.GetInt32("PacienteId");
            if (pacienteId == null) return RedirectToAction("Login", "Login");

            var paciente = _db.Pacientes
                .Include(p => p.Convenio)
                .FirstOrDefault(p => p.Id == pacienteId.Value);

            if (paciente == null) return RedirectToAction("Logout", "Login");

            ViewBag.Paciente = paciente;
            ViewBag.Consultorio = _db.Consultorios.FirstOrDefault();
            ViewBag.Consultas = _db.Consultas
                .Include(c => c.Medico)
                .Include(c => c.Sala)
                .Where(c => c.PacienteId == paciente.Id)
                .OrderByDescending(c => c.Data)
                .ThenBy(c => c.Horario)
                .ToList();

            ViewBag.Receitas = _db.Receituarios
                .Include(r => r.Medico)
                .Where(r => r.PacienteId == paciente.Id && r.EnviadaHistorico)
                .OrderByDescending(r => r.DataCriacao)
                .ToList();

            ViewBag.Atestados = _db.Atestados
                .Include(a => a.Medico)
                .Where(a => a.PacienteId == paciente.Id)
                .OrderByDescending(a => a.DataCriacao)
                .ToList();

            ViewBag.Exames = _db.PedidosExame
                .Include(e => e.Medico)
                .Where(e => e.PacienteId == paciente.Id)
                .OrderByDescending(e => e.DataCriacao)
                .ToList();

            return View();
        }

        [HttpGet]
        public IActionResult Agendar()
        {
            ViewBag.Medicos = _db.Medicos.OrderBy(m => m.Nome).ToList();
            return View();
        }

        [HttpPost]
        public IActionResult Agendar(int medicoId, DateTime data, string horario, string procedimento)
        {
            var pacienteId = HttpContext.Session.GetInt32("PacienteId");
            if (pacienteId == null) return RedirectToAction("Login", "Login");

            if (string.IsNullOrWhiteSpace(horario))
            {
                TempData["Erro"] = "Selecione um horário livre antes de confirmar.";
                return RedirectToAction("Agendar");
            }

            var (sucesso, mensagem, _) = _agenda.Agendar(
                pacienteId.Value, medicoId, data, horario, procedimento, origem: "PortalPaciente");

            TempData[sucesso ? "Sucesso" : "Erro"] = mensagem;
            return RedirectToAction(sucesso ? "Index" : "Agendar");
        }

        [HttpPost]
        public IActionResult CancelarConsulta(int id)
        {
            var pacienteId = HttpContext.Session.GetInt32("PacienteId");
            if (pacienteId == null) return RedirectToAction("Login", "Login");

            var consulta = _db.Consultas.FirstOrDefault(c => c.Id == id && c.PacienteId == pacienteId.Value);
            if (consulta == null)
            {
                TempData["Erro"] = "Consulta não encontrada.";
                return RedirectToAction("Index");
            }

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consultas já finalizadas não podem ser canceladas.";
                return RedirectToAction("Index");
            }

            _db.Consultas.Remove(consulta);
            _db.SaveChanges();
            TempData["Sucesso"] = "Consulta cancelada. O horário foi liberado na agenda.";
            return RedirectToAction("Index");
        }
    }
}