using System;
using System.Globalization;
using System.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clinica_odonto_compII.Controllers
{
    public class ClinicaExtrasController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AuditoriaService _auditoria;

        public ClinicaExtrasController(AppDbContext db, AuditoriaService auditoria)
        {
            _db = db;
            _auditoria = auditoria;
        }

        private int? GetMedicoId() => HttpContext.Session.GetInt32("MedicoId");

        // ==================== SINAIS VITAIS & CLASSIFICAÇÃO ASA ====================
        [Papel("medico")]
        [HttpPost]
        public IActionResult SalvarSinaisVitais(
            int consultaId, string? pressaoArterial, int? frequenciaCardiaca,
            int? saturacaoO2, int? glicemia, string? classificacaoAsa)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

            if (consulta == null) return RedirectToAction("Index", "Medico");

            consulta.PressaoArterial = pressaoArterial?.Trim();
            consulta.FrequenciaCardiaca = frequenciaCardiaca;
            consulta.SaturacaoO2 = saturacaoO2;
            consulta.Glicemia = glicemia;
            consulta.ClassificacaoAsa = string.IsNullOrWhiteSpace(classificacaoAsa) ? null : classificacaoAsa.Trim();
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "Sinais Vitais / ASA",
                $"Paciente: {consulta.Paciente?.Nome} | PA: {consulta.PressaoArterial ?? "-"} | FC: {frequenciaCardiaca?.ToString() ?? "-"} | SpO2: {saturacaoO2?.ToString() ?? "-"}% | Glicemia: {glicemia?.ToString() ?? "-"} | {consulta.ClassificacaoAsa ?? "ASA N/I"}");

            TempData["Sucesso"] = "Sinais vitais e classificação ASA registrados!";
            return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "prontuario" });
        }

        // ==================== ORÇAMENTO (DENTISTA SÓ LANÇA PROCEDIMENTOS E DESCONTO) ====================
        [Papel("medico")]
        [HttpPost]
        public IActionResult AdicionarOrcamento(int consultaId, int procedimentoTabelaId, string? denteRegiao)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

            if (consulta == null) return RedirectToAction("Index", "Medico");

            var procTabela = _db.ProcedimentosTabela.FirstOrDefault(p => p.Id == procedimentoTabelaId && p.Ativo);
            if (procTabela == null)
            {
                TempData["Erro"] = "Selecione um procedimento válido da tabela oficial da clínica.";
                return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "orcamento" });
            }

            var item = new ItemOrcamento
            {
                ConsultaId = consulta.Id,
                PacienteId = consulta.PacienteId,
                Procedimento = procTabela.Nome,
                DenteRegiao = denteRegiao?.Trim(),
                Valor = procTabela.ValorBase,
                Status = "Pendente",
                DataCriacao = DateTime.Now
            };

            _db.ItensOrcamento.Add(item);
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "Orçamento Adicionado",
                $"Paciente: {consulta.Paciente?.Nome} | {item.Procedimento} ({item.DenteRegiao ?? "Geral"}) — R$ {item.Valor:N2}");

            TempData["Sucesso"] = $"'{item.Procedimento}' (R$ {item.Valor:N2}) adicionado! Aprovação e pagamento liberados no Caixa da Secretaria após finalizar a consulta.";
            return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "orcamento" });
        }

        [Papel("medico")]
        [HttpPost]
        public IActionResult AplicarDesconto(int consultaId, string descontoPercentual)
        {
            var medicoId = GetMedicoId();
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .FirstOrDefault(c => c.Id == consultaId && c.MedicoId == medicoId);

            if (consulta == null) return RedirectToAction("Index", "Medico");

            var tetoAdmin = _db.Consultorios.Any()
                ? _db.Consultorios.Select(c => c.TetoDescontoPercentual).First()
                : 15m;

            var desc = ParseDecimalPtBr(descontoPercentual);
            if (desc < 0)
            {
                TempData["Erro"] = "Informe um percentual de desconto válido (mínimo 0%).";
                return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "orcamento" });
            }

            if (desc > tetoAdmin)
            {
                _auditoria.Registrar(HttpContext, "Tentativa Desconto Acima do Teto",
                    $"Paciente: {consulta.Paciente?.Nome} | Tentou {desc:0.##}% (Teto Admin: {tetoAdmin:0.##}%)");
                TempData["Erro"] = $"Desconto bloqueado: o teto máximo autorizado pela Administração é de {tetoAdmin:0.##}%.";
                return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "orcamento" });
            }

            consulta.DescontoPercentual = desc;
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "Desconto Aplicado no Orçamento",
                $"Paciente: {consulta.Paciente?.Nome} | Desconto total: {desc:0.##}% (Teto Admin: {tetoAdmin:0.##}%)");

            TempData["Sucesso"] = desc > 0
                ? $"Desconto total de {desc:0.##}% aplicado ao orçamento!"
                : "Desconto removido do orçamento.";

            return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "orcamento" });
        }

        [Papel("medico")]
        [HttpPost]
        public IActionResult ExcluirOrcamento(int id, int consultaId)
        {
            var medicoId = GetMedicoId();
            var item = _db.ItensOrcamento
                .Include(i => i.Consulta)
                .FirstOrDefault(i => i.Id == id && i.ConsultaId == consultaId && i.Consulta!.MedicoId == medicoId);

            if (item != null)
            {
                if (item.Status == "Pago")
                {
                    TempData["Erro"] = "Itens já pagos no Caixa da Secretaria não podem ser removidos.";
                    return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "orcamento" });
                }

                _db.ItensOrcamento.Remove(item);
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Item Orçamento Removido", $"{item.Procedimento} (R$ {item.Valor:N2})");
                TempData["Sucesso"] = "Item removido do orçamento.";
            }

            return RedirectToAction("Atendimento", "Medico", new { id = consultaId, aba = "orcamento" });
        }

        [Papel("medico", "secretaria")]
        public IActionResult OrcamentoPdf(int consultaId)
        {
            var papel = HttpContext.Session.GetString("Papel");
            var medicoId = GetMedicoId();

            var query = _db.Consultas
                .Include(c => c.Paciente).ThenInclude(p => p!.Convenio)
                .Include(c => c.Medico)
                .Where(c => c.Id == consultaId);

            if (papel == "medico")
                query = query.Where(c => c.MedicoId == medicoId);

            var consulta = query.FirstOrDefault();
            if (consulta == null) return NotFound();

            ViewBag.Consultorio = _db.Consultorios.FirstOrDefault();
            ViewBag.Itens = _db.ItensOrcamento
                .Where(i => i.ConsultaId == consulta.Id)
                .OrderBy(i => i.Id)
                .ToList();

            return View(consulta);
        }

        private static decimal ParseDecimalPtBr(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return -1;
            var limpo = texto.Replace("R$", "").Replace("%", "").Replace(" ", "").Trim();
            if (limpo.Contains(',') && limpo.Contains('.'))
                limpo = limpo.Replace(".", "").Replace(",", ".");
            else if (limpo.Contains(','))
                limpo = limpo.Replace(",", ".");

            return decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : -1;
        }
    }
}