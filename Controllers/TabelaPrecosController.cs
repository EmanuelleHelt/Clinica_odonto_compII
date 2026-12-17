using System.Globalization;
using System.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Mvc;

namespace Clinica_odonto_compII.Controllers
{
    [Papel("admin")]
    public class TabelaPrecosController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AuditoriaService _auditoria;

        public TabelaPrecosController(AppDbContext db, AuditoriaService auditoria)
        {
            _db = db;
            _auditoria = auditoria;
        }

        public IActionResult Index()
        {
            var clinica = _db.Consultorios.FirstOrDefault();
            ViewBag.TetoDesconto = clinica?.TetoDescontoPercentual ?? 15m;
            return View(_db.ProcedimentosTabela.OrderBy(p => p.Categoria).ThenBy(p => p.Nome).ToList());
        }

        [HttpPost]
        public IActionResult AtualizarTetoDesconto(string tetoDesconto)
        {
            var valor = ParseDecimalPtBr(tetoDesconto);
            if (valor < 0 || valor > 100)
            {
                TempData["Erro"] = "Informe um percentual entre 0% e 100%.";
                return RedirectToAction("Index");
            }

            var clinica = _db.Consultorios.FirstOrDefault();
            if (clinica == null)
            {
                TempData["Erro"] = "Cadastre os dados do consultório primeiro.";
                return RedirectToAction("Index");
            }

            clinica.TetoDescontoPercentual = valor;
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "Teto de Desconto Alterado", $"Novo teto máximo permitido aos dentistas: {valor:0.##}%");
            TempData["Sucesso"] = $"Teto máximo de desconto atualizado para {valor:0.##}%!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult SalvarProcedimento(int id, string nome, string categoria, string valorBase, bool ativo = true)
        {
            var valor = ParseDecimalPtBr(valorBase);
            if (string.IsNullOrWhiteSpace(nome) || valor <= 0)
            {
                TempData["Erro"] = "Informe o nome do procedimento e um valor maior que zero.";
                return RedirectToAction("Index");
            }

            if (id == 0)
            {
                var p = new ProcedimentoTabela
                {
                    Nome = nome.Trim(),
                    Categoria = string.IsNullOrWhiteSpace(categoria) ? "Clínica Geral" : categoria.Trim(),
                    ValorBase = valor,
                    Ativo = ativo
                };
                _db.ProcedimentosTabela.Add(p);
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Procedimento Precificado", $"{p.Nome} ({p.Categoria}) — R$ {p.ValorBase:N2}");
                TempData["Sucesso"] = $"Procedimento '{p.Nome}' adicionado à tabela oficial!";
            }
            else
            {
                var p = _db.ProcedimentosTabela.Find(id);
                if (p == null) return RedirectToAction("Index");

                p.Nome = nome.Trim();
                p.Categoria = string.IsNullOrWhiteSpace(categoria) ? "Clínica Geral" : categoria.Trim();
                p.ValorBase = valor;
                p.Ativo = ativo;
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Preço Atualizado", $"{p.Nome} -> R$ {p.ValorBase:N2} (Ativo: {p.Ativo})");
                TempData["Sucesso"] = $"Procedimento '{p.Nome}' atualizado!";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult AlternarProcedimento(int id)
        {
            var p = _db.ProcedimentosTabela.Find(id);
            if (p != null)
            {
                p.Ativo = !p.Ativo;
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Procedimento Status", $"{p.Nome} -> {(p.Ativo ? "Ativo" : "Inativo")}");
                TempData["Sucesso"] = $"Procedimento '{p.Nome}' {(p.Ativo ? "ativado" : "desativado")}.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ExcluirProcedimento(int id)
        {
            var p = _db.ProcedimentosTabela.Find(id);
            if (p != null)
            {
                _db.ProcedimentosTabela.Remove(p);
                _db.SaveChanges();
                _auditoria.Registrar(HttpContext, "Procedimento Removido", $"{p.Nome} (R$ {p.ValorBase:N2})");
                TempData["Sucesso"] = "Procedimento removido da tabela.";
            }
            return RedirectToAction("Index");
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