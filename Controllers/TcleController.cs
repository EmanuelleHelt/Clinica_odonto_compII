using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clinica_odonto_compII.Controllers
{
    public class TcleController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AuditoriaService _auditoria;

        public TcleController(AppDbContext db, AuditoriaService auditoria)
        {
            _db = db;
            _auditoria = auditoria;
        }

        // ==================== DENTISTA: CRIAR / COLETAR ASSINATURA PRESENCIAL ====================
        [Papel("medico")]
        [HttpGet]
        public IActionResult Novo(int consultaId)
        {
            var medicoId = HttpContext.Session.GetInt32("MedicoId");
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .Include(c => c.Medico)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

            if (consulta == null) return RedirectToAction("Index", "Medico");

            ViewBag.Termos = _db.TermosConsentimento
                .Where(t => t.ConsultaId == consultaId)
                .OrderByDescending(t => t.DataCriacao)
                .ToList();

            return View(consulta);
        }

        [Papel("medico")]
        [HttpPost]
        public IActionResult Criar(
            int consultaId,
            string tituloProcedimento,
            string textoTermo,
            string? nomeAssinante,
            string? documentoAssinante,
            string? assinaturaBase64,
            string modo = "presencial")
        {
            var medicoId = HttpContext.Session.GetInt32("MedicoId");
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .Include(c => c.Medico)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

            if (consulta?.Paciente == null) return RedirectToAction("Index", "Medico");

            if (consulta.Finalizada)
            {
                TempData["Erro"] = "Consulta finalizada: não é permitido gerar novos termos (RNF022).";
                return RedirectToAction("Novo", new { consultaId });
            }

            var titulo = (tituloProcedimento ?? "").Trim();
            var texto = (textoTermo ?? "").Trim();

            if (string.IsNullOrWhiteSpace(titulo) || texto.Length < 20)
            {
                TempData["Erro"] = "Informe o procedimento e o texto completo do Termo de Consentimento.";
                return RedirectToAction("Novo", new { consultaId });
            }

            var nomeFinal = string.IsNullOrWhiteSpace(nomeAssinante) ? consulta.Paciente.Nome : nomeAssinante.Trim();
            var docFinal = string.IsNullOrWhiteSpace(documentoAssinante) ? consulta.Paciente.Cpf : documentoAssinante.Trim();

            var termo = new TermoConsentimento
            {
                ConsultaId = consulta.Id,
                PacienteId = consulta.PacienteId,
                MedicoId = consulta.MedicoId,
                TituloProcedimento = titulo,
                TextoTermo = texto,
                NomeAssinante = nomeFinal,
                DocumentoAssinante = docFinal,
                DataCriacao = DateTime.Now,
                Assinado = false
            };

            if (modo == "presencial")
            {
                if (!ValidarAssinaturaPng(assinaturaBase64))
                {
                    TempData["Erro"] = "Colete a assinatura manuscrita no quadro antes de emitir presencialmente (ou envie para o paciente assinar no portal).";
                    return RedirectToAction("Novo", new { consultaId });
                }

                termo.AssinaturaBase64 = assinaturaBase64;
                termo.DataAssinatura = DateTime.Now;
                termo.Assinado = true;
                termo.HashIntegridade = GerarHash(termo);

                _db.TermosConsentimento.Add(termo);
                _db.SaveChanges();

                _auditoria.Registrar(HttpContext, "TCLE Assinado Presencialmente",
                    $"TCLE #{termo.Id} | Paciente: {consulta.Paciente.Nome} | Procedimento: {titulo} | Hash: {termo.HashIntegridade[..12]}...");

                TempData["Sucesso"] = $"TCLE #{termo.Id} assinado digitalmente com sucesso e selado com SHA-256!";
                return RedirectToAction("Pdf", new { id = termo.Id });
            }

            _db.TermosConsentimento.Add(termo);
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "TCLE Enviado ao Portal do Paciente",
                $"TCLE #{termo.Id} | Paciente: {consulta.Paciente.Nome} | Procedimento: {titulo}");

            TempData["Sucesso"] = $"TCLE #{termo.Id} enviado! O paciente já pode abrir o Portal no celular e assinar com o dedo.";
            return RedirectToAction("Novo", new { consultaId });
        }

        // ==================== ASSINATURA DIGITAL NO CANVAS (PACIENTE OU DENTISTA) ====================
        [Papel("paciente", "medico")]
        [HttpGet]
        public IActionResult Assinar(int id)
        {
            var termo = _db.TermosConsentimento
                .Include(t => t.Paciente)
                .Include(t => t.Medico)
                .Include(t => t.Consulta)
                .FirstOrDefault(t => t.Id == id);

            if (termo == null) return NotFound();
            if (!UsuarioPodeAcessar(termo)) return Forbid();

            if (termo.Assinado)
                return RedirectToAction("Pdf", new { id = termo.Id });

            ViewBag.Consultorio = _db.Consultorios.FirstOrDefault();
            return View(termo);
        }

        [Papel("paciente", "medico")]
        [HttpPost]
        public IActionResult SalvarAssinatura(int id, string? nomeAssinante, string? documentoAssinante, string? assinaturaBase64)
        {
            var termo = _db.TermosConsentimento
                .Include(t => t.Paciente)
                .Include(t => t.Medico)
                .FirstOrDefault(t => t.Id == id);

            if (termo == null) return NotFound();
            if (!UsuarioPodeAcessar(termo)) return Forbid();

            if (termo.Assinado)
            {
                TempData["Erro"] = "Este TCLE já foi assinado e encontra-se travado contra alterações.";
                return RedirectToAction("Pdf", new { id = termo.Id });
            }

            if (!ValidarAssinaturaPng(assinaturaBase64))
            {
                TempData["Erro"] = "Desenhe sua assinatura no quadro antes de confirmar.";
                return RedirectToAction("Assinar", new { id });
            }

            termo.NomeAssinante = string.IsNullOrWhiteSpace(nomeAssinante) ? termo.Paciente?.Nome : nomeAssinante.Trim();
            termo.DocumentoAssinante = string.IsNullOrWhiteSpace(documentoAssinante) ? termo.Paciente?.Cpf : documentoAssinante.Trim();
            termo.AssinaturaBase64 = assinaturaBase64;
            termo.DataAssinatura = DateTime.Now;
            termo.Assinado = true;
            termo.HashIntegridade = GerarHash(termo);

            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "TCLE Assinado Digitalmente",
                $"TCLE #{termo.Id} | Assinante: {termo.NomeAssinante} ({termo.DocumentoAssinante}) | Procedimento: {termo.TituloProcedimento} | Hash: {termo.HashIntegridade[..12]}...");

            TempData["Sucesso"] = "Termo de Consentimento assinado digitalmente e registrado no prontuário!";
            return RedirectToAction("Pdf", new { id = termo.Id });
        }

        // ==================== PDF IMPRIMÍVEL COM ASSINATURA E SELO SHA-256 ====================
        [Papel("medico", "paciente", "secretaria")]
        [HttpGet]
        public IActionResult Pdf(int id)
        {
            var termo = _db.TermosConsentimento
                .Include(t => t.Paciente)
                .Include(t => t.Medico)
                .Include(t => t.Consulta)
                .FirstOrDefault(t => t.Id == id);

            if (termo == null) return NotFound();
            if (!UsuarioPodeAcessar(termo)) return Forbid();

            ViewBag.Consultorio = _db.Consultorios.FirstOrDefault();
            return View(termo);
        }

        private bool UsuarioPodeAcessar(TermoConsentimento termo)
        {
            var papel = HttpContext.Session.GetString("Papel");
            if (papel == "paciente")
                return HttpContext.Session.GetInt32("PacienteId") == termo.PacienteId;
            if (papel == "medico")
                return HttpContext.Session.GetInt32("MedicoId") == termo.MedicoId;
            return papel == "secretaria";
        }

        private static bool ValidarAssinaturaPng(string? base64) =>
            !string.IsNullOrWhiteSpace(base64)
            && base64.StartsWith("data:image/png;base64,", StringComparison.Ordinal)
            && base64.Length > 400
            && base64.Length < 600_000;

        private static string GerarHash(TermoConsentimento t)
        {
            var payload = $"{t.ConsultaId}|{t.PacienteId}|{t.MedicoId}|{t.TituloProcedimento}|{t.TextoTermo}|{t.NomeAssinante}|{t.DocumentoAssinante}|{t.DataAssinatura:O}|{t.AssinaturaBase64?.Length}";
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)))[..32];
        }
    }
}