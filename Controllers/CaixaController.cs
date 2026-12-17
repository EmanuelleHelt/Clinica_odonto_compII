using System;
using System.Collections.Generic;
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
    public class CaixaController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AuditoriaService _auditoria;

        public CaixaController(AppDbContext db, AuditoriaService auditoria)
        {
            _db = db;
            _auditoria = auditoria;
        }

        public IActionResult Index(string? filtro)
        {
            var todosItens = _db.ItensOrcamento
                .OrderBy(i => i.Id)
                .ToList();

            var consultaIds = todosItens.Select(i => i.ConsultaId).Distinct().ToList();

            var query = _db.Consultas
                .Include(c => c.Paciente)
                .Include(c => c.Medico)
                .Where(c => consultaIds.Contains(c.Id))
                .AsQueryable();

            if (filtro == "finalizadas")
                query = query.Where(c => c.Finalizada);
            else if (filtro == "andamento")
                query = query.Where(c => !c.Finalizada);

            var consultas = query
                .OrderByDescending(c => c.Finalizada)
                .ThenByDescending(c => c.Data)
                .ThenBy(c => c.Horario)
                .ToList();

            var porConsulta = todosItens
                .GroupBy(i => i.ConsultaId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var notasPorConsulta = _db.NotasFiscais
                .Where(n => consultaIds.Contains(n.ConsultaId))
                .OrderByDescending(n => n.DataEmissao)
                .ToList()
                .GroupBy(n => n.ConsultaId)
                .ToDictionary(g => g.Key, g => g.ToList());

            ViewBag.Filtro = filtro ?? "todas";
            ViewBag.ItensPorConsulta = porConsulta;
            ViewBag.NotasPorConsulta = notasPorConsulta;

            decimal totalRecebido = 0m;
            decimal totalAReceber = 0m;
            foreach (var c in consultas)
            {
                if (!porConsulta.TryGetValue(c.Id, out var itens)) continue;
                var fator = 1m - (c.DescontoPercentual / 100m);
                var pago = Math.Round(itens.Where(i => i.Status == "Pago").Sum(i => i.Valor) * fator, 2);
                var total = Math.Round(itens.Sum(i => i.Valor) * fator, 2);
                totalRecebido += pago;
                totalAReceber += Math.Max(0, total - pago);
            }

            ViewBag.TotalRecebido = totalRecebido;
            ViewBag.TotalAReceber = totalAReceber;

            return View(consultas);
        }

        [HttpPost]
        public IActionResult AlterarStatus(int id, string status)
        {
            if (status != "Pendente" && status != "Aprovado" && status != "Pago")
            {
                TempData["Erro"] = "Status financeiro inválido.";
                return RedirectToAction("Index");
            }

            var item = _db.ItensOrcamento
                .Include(i => i.Consulta)
                .Include(i => i.Paciente)
                .FirstOrDefault(i => i.Id == id);

            if (item?.Consulta == null) return RedirectToAction("Index");

            if (!item.Consulta.Finalizada)
            {
                TempData["Erro"] = "Ação bloqueada: a aprovação e o pagamento só são liberados depois que o dentista finalizar a consulta.";
                return RedirectToAction("Index");
            }

            item.Status = status;
            _db.SaveChanges();

            var valorLiquido = Math.Round(item.Valor * (1m - (item.Consulta.DescontoPercentual / 100m)), 2);
            _auditoria.Registrar(HttpContext, $"Caixa: Item marcado como {status}",
                $"Paciente: {item.Paciente?.Nome} | {item.Procedimento} — R$ {valorLiquido:N2} (líquido)");

            TempData["Sucesso"] = $"'{item.Procedimento}' marcado como {status}!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult QuitarConsulta(int consultaId)
        {
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .FirstOrDefault(c => c.Id == consultaId);

            if (consulta == null) return RedirectToAction("Index");

            if (!consulta.Finalizada)
            {
                TempData["Erro"] = "Aguarde o dentista finalizar a consulta antes de receber o pagamento.";
                return RedirectToAction("Index");
            }

            var itens = _db.ItensOrcamento.Where(i => i.ConsultaId == consultaId).ToList();
            if (!itens.Any()) return RedirectToAction("Index");

            foreach (var item in itens)
                item.Status = "Pago";

            _db.SaveChanges();

            var totalLiquido = Math.Round(itens.Sum(i => i.Valor) * (1m - (consulta.DescontoPercentual / 100m)), 2);
            _auditoria.Registrar(HttpContext, "Caixa: Consulta Quitada",
                $"Paciente: {consulta.Paciente?.Nome} | {itens.Count} procedimento(s) — Total líquido R$ {totalLiquido:N2}");

            TempData["Sucesso"] = $"Pagamento integral de R$ {totalLiquido:N2} confirmado para {consulta.Paciente?.Nome}! Módulo de NFS-e liberado abaixo.";
            return RedirectToAction("Index");
        }
    }
}