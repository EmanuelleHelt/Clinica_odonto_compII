using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Clinica_odonto_compII.Models;

namespace Clinica_odonto_compII.Services
{
    public static class SegurancaClinicaService
    {
        private static readonly string[] BetaLactamicos =
            { "amoxicilina", "ampicilina", "penicilina", "clavulan", "benzetacil", "cefalexina", "cefadroxila" };

        private static readonly string[] OutrosAntibioticos =
            { "azitromicina", "clindamicina", "metronidazol", "ciprofloxacino", "eritromicina", "tetraciclina", "doxiciclina" };

        private static readonly string[] Aines =
            { "ibuprofeno", "nimesulida", "diclofenaco", "cetoprofeno", "naproxeno", "meloxicam", "piroxicam", "aas", "acido acetilsalicilico", "aspirina", "celecoxibe", "etoricoxibe" };

        private static readonly string[] Corticoides =
            { "dexametasona", "prednisona", "prednisolona", "betametasona", "hidrocortisona" };

        private static readonly string[] AnestesicosLocais =
            { "lidocaina", "mepivacaina", "articaina", "prilocaina", "bupivacaina", "anestesico" };

        private static readonly string[] RestritosGestante =
            { "tetraciclina", "doxiciclina", "diazepam", "alprazolam", "lorazepam", "clonazepam", "codeina", "tramadol", "metronidazol" };

        public static List<string> VerificarPrescricao(Paciente? paciente, IEnumerable<ItemReceita> itens)
        {
            var alertas = new List<string>();
            if (paciente == null) return alertas;

            var anamnese = Normalizar(paciente.AnamneseAlertas);
            var obsAlergias = Normalizar(paciente.AlergiasObs);

            foreach (var item in itens)
            {
                var medNorm = Normalizar(item.MedicamentoDose);
                if (string.IsNullOrWhiteSpace(medNorm)) continue;

                // 1. Alergia a Penicilina / Antibióticos
                if (anamnese.Contains("penicilina") || anamnese.Contains("antibiotico"))
                {
                    if (ContemAlgum(medNorm, BetaLactamicos))
                        alertas.Add($"ALTO RISCO — '{item.MedicamentoDose}': paciente com Anamnese de Alergia a Penicilina/Antibiótico (beta-lactâmico contraindicado; risco de anafilaxia).");
                    else if (ContemAlgum(medNorm, OutrosAntibioticos))
                        alertas.Add($"ATENÇÃO — '{item.MedicamentoDose}': paciente relata alergia a antibiótico na Anamnese; confirmar tolerância antes de prescrever.");
                }

                // 2. Alergia a Anestésico
                if (anamnese.Contains("anestesico") && ContemAlgum(medNorm, AnestesicosLocais))
                    alertas.Add($"ALTO RISCO — '{item.MedicamentoDose}': paciente com histórico de Alergia a Anestésico registrado na Anamnese.");

                // 3. Gestante
                if (anamnese.Contains("gestante"))
                {
                    if (ContemAlgum(medNorm, Aines))
                        alertas.Add($"ALTO RISCO — '{item.MedicamentoDose}': AINE contraindicado em gestantes (especialmente 3º trimestre — risco de fechamento precoce do ducto arterioso).");
                    if (ContemAlgum(medNorm, RestritosGestante))
                        alertas.Add($"ALTO RISCO — '{item.MedicamentoDose}': fármaco com restrição/risco fetal em gestantes.");
                }

                // 4. Uso de Anticoagulante
                if (anamnese.Contains("anticoagulante") && ContemAlgum(medNorm, Aines))
                    alertas.Add($"ALTO RISCO — '{item.MedicamentoDose}': interação grave AINE × Anticoagulante (risco aumentado de hemorragia e sangramento gastrointestinal).");

                // 5. Hipertensão / Cardiopatia
                if ((anamnese.Contains("hipertensao") || anamnese.Contains("cardiopatia")) && ContemAlgum(medNorm, Aines))
                    alertas.Add($"ATENÇÃO — '{item.MedicamentoDose}': AINEs podem elevar a pressão arterial e reduzir o efeito de anti-hipertensivos.");

                // 6. Diabetes × Corticoides
                if (anamnese.Contains("diabetes") && ContemAlgum(medNorm, Corticoides))
                    alertas.Add($"ATENÇÃO — '{item.MedicamentoDose}': corticoide pode causar descompensação hiperglicêmica em paciente diabético.");

                // 7. Cruzamento livre com Observações de Alergias (ex.: "alergia a dipirona")
                if (!string.IsNullOrWhiteSpace(obsAlergias))
                {
                    var primeiraPalavraMed = medNorm.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
                    if (primeiraPalavraMed.Length >= 4 && obsAlergias.Contains(primeiraPalavraMed))
                        alertas.Add($"ALTO RISCO — '{item.MedicamentoDose}': substância citada diretamente nas observações de alergias do paciente (\"{paciente.AlergiasObs}\").");
                }
            }

            return alertas.Distinct().ToList();
        }

        private static bool ContemAlgum(string texto, string[] termos) =>
            termos.Any(t => texto.Contains(t, StringComparison.Ordinal));

        private static string Normalizar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            var formD = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(formD.Length);
            foreach (var c in formD)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}