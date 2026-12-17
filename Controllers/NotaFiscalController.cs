using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Filters;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clinica_odonto_compII.Controllers
{
    public class NotaFiscalController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AuditoriaService _auditoria;

        public NotaFiscalController(AppDbContext db, AuditoriaService auditoria)
        {
            _db = db;
            _auditoria = auditoria;
        }

        // ==================== EMITIR PRÉ-NOTA / DANFSE (HOMOLOGAÇÃO) ====================
        [Papel("secretaria")]
        [HttpPost]
        public IActionResult Emitir(int consultaId, string? aliquotaIss)
        {
            var consulta = _db.Consultas
                .Include(c => c.Paciente)
                .Include(c => c.Medico)
                .FirstOrDefault(c => c.Id == consultaId);

            if (consulta?.Paciente == null)
            {
                TempData["Erro"] = "Consulta não encontrada para emissão fiscal.";
                return RedirectToAction("Index", "Caixa");
            }

            if (!consulta.Finalizada)
            {
                TempData["Erro"] = "Emissão bloqueada: aguarde o dentista finalizar a consulta.";
                return RedirectToAction("Index", "Caixa");
            }

            var itens = _db.ItensOrcamento
                .Where(i => i.ConsultaId == consultaId)
                .OrderBy(i => i.Id)
                .ToList();

            if (!itens.Any() || itens.Any(i => i.Status != "Pago"))
            {
                TempData["Erro"] = "Emissão bloqueada: todos os itens do orçamento precisam estar quitados (Pagos) no Caixa.";
                return RedirectToAction("Index", "Caixa");
            }

            bool jaEmitida = _db.NotasFiscais.Any(n => n.ConsultaId == consultaId && n.Status == "Emitida");
            if (jaEmitida)
            {
                TempData["Erro"] = "Já existe uma NFS-e ativa para esta consulta. Cancele a anterior caso precise reemitir.";
                return RedirectToAction("Index", "Caixa");
            }

            var aliquota = ParseDecimalPtBr(aliquotaIss);
            if (aliquota < 2.0m || aliquota > 5.0m) aliquota = 2.0m; // Faixa legal do ISS (LC 116/2003)

            var valorBruto = itens.Sum(i => i.Valor);
            var descPerc = consulta.DescontoPercentual;
            var valorLiquido = Math.Max(0, Math.Round(valorBruto * (1m - (descPerc / 100m)), 2));
            var valorIss = Math.Round(valorLiquido * (aliquota / 100m), 2);

            var proximoRps = _db.NotasFiscais.Any()
                ? _db.NotasFiscais.Max(n => n.NumeroRps) + 1
                : 1;

            var listaProcs = string.Join("; ", itens.Select(i =>
                string.IsNullOrWhiteSpace(i.DenteRegiao)
                    ? $"{i.Procedimento} (R$ {i.Valor:N2})"
                    : $"{i.Procedimento} [{i.DenteRegiao}] (R$ {i.Valor:N2})"));

            var discriminacao = $"Serviços odontológicos prestados (Item 04.12 LC 116/2003): {listaProcs}. " +
                                $"Profissional responsável: {consulta.Medico?.Nome} ({consulta.Medico?.Cro}). " +
                                $"Atendimento em {consulta.Data:dd/MM/yyyy} às {consulta.Horario}.";

            var clinica = _db.Consultorios.FirstOrDefault();
            var agora = DateTime.Now;
            var chaveBase = $"{clinica?.Cnpj ?? "00000000000000"}|{proximoRps:D6}|{consulta.Id}|{consulta.Paciente.Cpf}|{valorLiquido:F2}|{agora:O}";
            var hashHex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(chaveBase)))[..32];

            var nota = new NotaFiscalServico
            {
                NumeroRps = proximoRps,
                ConsultaId = consulta.Id,
                PacienteId = consulta.PacienteId,
                CodigoServico = "04.12",
                DescricaoServico = "Odontologia",
                Discriminacao = discriminacao,
                ValorBruto = valorBruto,
                DescontoPercentual = descPerc,
                ValorLiquido = valorLiquido,
                AliquotaIss = aliquota,
                ValorIss = valorIss,
                ChaveHash = hashHex,
                Status = "Emitida",
                DataEmissao = agora
            };

            _db.NotasFiscais.Add(nota);
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "NFS-e (Homologação) Emitida",
                $"RPS #{nota.NumeroRps:D6} | Paciente: {consulta.Paciente.Nome} | Líquido: R$ {nota.ValorLiquido:N2} | ISS ({nota.AliquotaIss:0.##}%): R$ {nota.ValorIss:N2} | Hash: {nota.ChaveHash[..12]}...");

            TempData["Sucesso"] = $"DANFSE / Pré-Nota #{nota.NumeroRps:D6} emitida em homologação! Agora você pode imprimir o PDF, baixar o XML ou vincular a NFS-e oficial.";
            return RedirectToAction("Index", "Caixa");
        }

        // ==================== VINCULAR NFS-e OFICIAL (GOV.BR / PREFEITURA) ====================
        [Papel("secretaria")]
        [HttpPost]
        public IActionResult VincularOficial(int id, string? numeroNfseOficial, string? linkNfseOficial)
        {
            var nota = _db.NotasFiscais.Include(n => n.Paciente).FirstOrDefault(n => n.Id == id);
            if (nota == null) return RedirectToAction("Index", "Caixa");

            if (nota.Status != "Emitida")
            {
                TempData["Erro"] = "Não é possível vincular nota oficial a um RPS cancelado.";
                return RedirectToAction("Index", "Caixa");
            }

            var linkLimpo = (linkNfseOficial ?? "").Trim();
            if (!string.IsNullOrEmpty(linkLimpo) &&
                !linkLimpo.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !linkLimpo.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Erro"] = "O link da NFS-e oficial precisa começar com https:// ou http://.";
                return RedirectToAction("Index", "Caixa");
            }

            nota.NumeroNfseOficial = string.IsNullOrWhiteSpace(numeroNfseOficial) ? null : numeroNfseOficial.Trim();
            nota.LinkNfseOficial = string.IsNullOrWhiteSpace(linkLimpo) ? null : linkLimpo;
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "NFS-e Oficial Vinculada",
                $"RPS #{nota.NumeroRps:D6} | Paciente: {nota.Paciente?.Nome} | Nº Oficial: {nota.NumeroNfseOficial ?? "-"}");

            TempData["Sucesso"] = $"Dados da NFS-e oficial vinculados ao RPS #{nota.NumeroRps:D6} e liberados no Portal do Paciente!";
            return RedirectToAction("Index", "Caixa");
        }

        // ==================== CANCELAR NOTA (IMUTABILIDADE FISCAL — NUNCA EXCLUI) ====================
        [Papel("secretaria")]
        [HttpPost]
        public IActionResult Cancelar(int id, string motivoCancelamento)
        {
            var nota = _db.NotasFiscais.Include(n => n.Paciente).FirstOrDefault(n => n.Id == id);
            if (nota == null) return RedirectToAction("Index", "Caixa");

            var motivo = (motivoCancelamento ?? "").Trim();
            if (motivo.Length < 5)
            {
                TempData["Erro"] = "Informe uma justificativa válida (mínimo 5 caracteres) para cancelar a nota fiscal.";
                return RedirectToAction("Index", "Caixa");
            }

            if (nota.Status == "Cancelada")
            {
                TempData["Erro"] = "Esta nota já se encontra cancelada.";
                return RedirectToAction("Index", "Caixa");
            }

            nota.Status = "Cancelada";
            nota.MotivoCancelamento = motivo;
            nota.DataCancelamento = DateTime.Now;
            _db.SaveChanges();

            _auditoria.Registrar(HttpContext, "NFS-e Cancelada",
                $"RPS #{nota.NumeroRps:D6} | Paciente: {nota.Paciente?.Nome} | Motivo: {motivo}");

            TempData["Sucesso"] = $"Nota #{nota.NumeroRps:D6} cancelada e registrada na trilha de auditoria. Se desejar, você já pode emitir uma nova.";
            return RedirectToAction("Index", "Caixa");
        }

        // ==================== DANFSE IMPRIMÍVEL / PDF ====================
        [Papel("secretaria", "paciente", "admin")]
        public IActionResult Danfse(int id)
        {
            var nota = _db.NotasFiscais
                .Include(n => n.Paciente).ThenInclude(p => p!.Convenio)
                .Include(n => n.Consulta).ThenInclude(c => c!.Medico)
                .FirstOrDefault(n => n.Id == id);

            if (nota == null) return NotFound();

            if (!UsuarioPodeAcessarNota(nota)) return Forbid();

            ViewBag.Consultorio = _db.Consultorios.FirstOrDefault();
            ViewBag.Itens = _db.ItensOrcamento
                .Where(i => i.ConsultaId == nota.ConsultaId)
                .OrderBy(i => i.Id)
                .ToList();

            return View(nota);
        }

        // ==================== DOWNLOAD XML REAL (PADRÃO DPS / NFS-e) ====================
        [Papel("secretaria", "paciente", "admin")]
        public IActionResult Xml(int id)
        {
            var nota = _db.NotasFiscais
                .Include(n => n.Paciente)
                .Include(n => n.Consulta).ThenInclude(c => c!.Medico)
                .FirstOrDefault(n => n.Id == id);

            if (nota == null) return NotFound();

            if (!UsuarioPodeAcessarNota(nota)) return Forbid();

            var clinica = _db.Consultorios.FirstOrDefault();
            var itens = _db.ItensOrcamento.Where(i => i.ConsultaId == nota.ConsultaId).OrderBy(i => i.Id).ToList();

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("NFSe",
                    new XAttribute("versao", "1.00"),
                    new XElement("infNFSe",
                        new XAttribute("Id", $"NFS{nota.NumeroRps:D6}{nota.ChaveHash[..12]}"),
                        new XElement("tpAmb", "2"), // 2 = Homologacao (Sem Valor Fiscal)
                        new XElement("ambiente", "HOMOLOGACAO_SEM_VALOR_FISCAL"),
                        new XElement("nRPS", nota.NumeroRps.ToString("D6")),
                        new XElement("dhEmi", nota.DataEmissao.ToString("yyyy-MM-ddTHH:mm:ss-03:00")),
                        new XElement("status", nota.Status),
                        nota.Status == "Cancelada"
                            ? new XElement("cancelamento",
                                new XElement("dhCanc", nota.DataCancelamento?.ToString("yyyy-MM-ddTHH:mm:ss-03:00") ?? ""),
                                new XElement("xMotivo", nota.MotivoCancelamento ?? ""))
                            : null,
                        !string.IsNullOrWhiteSpace(nota.NumeroNfseOficial)
                            ? new XElement("nfseOficial",
                                new XElement("numero", nota.NumeroNfseOficial),
                                new XElement("urlConsulta", nota.LinkNfseOficial ?? "https://www.gov.br/nfse/pt-br"))
                            : null,
                        new XElement("cVerifSHA256", nota.ChaveHash),
                        new XElement("prestador",
                            new XElement("CNPJ", ApenasDigitos(clinica?.Cnpj)),
                            new XElement("xNome", clinica?.NomeClinica ?? "OdontoCare Clinica Odontologica"),
                            new XElement("xEnd", clinica?.Endereco ?? ""),
                            new XElement("fone", clinica?.Telefone ?? "")
                        ),
                        new XElement("tomador",
                            new XElement("CPF", ApenasDigitos(nota.Paciente?.Cpf)),
                            new XElement("xNome", nota.Paciente?.Nome ?? ""),
                            new XElement("email", nota.Paciente?.Email ?? "")
                        ),
                        new XElement("servico",
                            new XElement("cTribNac", nota.CodigoServico),
                            new XElement("xTribNac", nota.DescricaoServico),
                            new XElement("profissionalResponsavel", nota.Consulta?.Medico?.Nome ?? ""),
                            new XElement("CRO", nota.Consulta?.Medico?.Cro ?? ""),
                            new XElement("xDescServ", nota.Discriminacao),
                            new XElement("itens",
                                itens.Select(i => new XElement("item",
                                    new XElement("procedimento", i.Procedimento),
                                    new XElement("regiao", i.DenteRegiao ?? "Geral"),
                                    new XElement("vUnit", i.Valor.ToString("0.00", CultureInfo.InvariantCulture))
                                ))
                            )
                        ),
                        new XElement("valores",
                            new XElement("vServBruto", nota.ValorBruto.ToString("0.00", CultureInfo.InvariantCulture)),
                            new XElement("pDesc", nota.DescontoPercentual.ToString("0.00", CultureInfo.InvariantCulture)),
                            new XElement("vBC", nota.ValorLiquido.ToString("0.00", CultureInfo.InvariantCulture)),
                            new XElement("pAliqISS", nota.AliquotaIss.ToString("0.00", CultureInfo.InvariantCulture)),
                            new XElement("vISS", nota.ValorIss.ToString("0.00", CultureInfo.InvariantCulture)),
                            new XElement("vLiq", nota.ValorLiquido.ToString("0.00", CultureInfo.InvariantCulture))
                        )
                    )
                )
            );

            _auditoria.Registrar(HttpContext, "Exportação XML NFS-e", $"RPS #{nota.NumeroRps:D6} baixado.");
            var bytes = Encoding.UTF8.GetBytes(doc.ToString());
            return File(bytes, "application/xml; charset=utf-8", $"NFSe_Homologacao_RPS_{nota.NumeroRps:D6}.xml");
        }

        private bool UsuarioPodeAcessarNota(NotaFiscalServico nota)
        {
            var papel = HttpContext.Session.GetString("Papel");
            if (papel == "paciente")
                return HttpContext.Session.GetInt32("PacienteId") == nota.PacienteId;
            return true;
        }

        private static string ApenasDigitos(string? texto) =>
            new string((texto ?? "").Where(char.IsDigit).ToArray());

        private static decimal ParseDecimalPtBr(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 2.0m;
            var limpo = texto.Replace("%", "").Replace(" ", "").Replace(",", ".").Trim();
            return decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : 2.0m;
        }
    }
}