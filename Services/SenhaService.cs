using System;
using System.Security.Cryptography;

namespace Clinica_odonto_compII.Services
{
    public static class SenhaService
    {
        private const string Prefixo = "PBKDF2$";
        private const int Iteracoes = 100_000;
        private const int TamanhoSalt = 16;
        private const int TamanhoHash = 32;

        public static bool EhHash(string? valor) =>
            !string.IsNullOrWhiteSpace(valor) && valor.StartsWith(Prefixo, StringComparison.Ordinal);

        public static string Hash(string senha)
        {
            if (EhHash(senha)) return senha;

            var salt = RandomNumberGenerator.GetBytes(TamanhoSalt);
            var hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, TamanhoHash);

            return $"{Prefixo}{Iteracoes}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool Verificar(string senhaDigitada, string senhaSalva)
        {
            if (string.IsNullOrEmpty(senhaDigitada) || string.IsNullOrEmpty(senhaSalva))
                return false;

            if (!EhHash(senhaSalva))
                return senhaDigitada == senhaSalva;

            var partes = senhaSalva.Split('$');
            if (partes.Length != 4 || !int.TryParse(partes[1], out var iteracoes))
                return false;

            try
            {
                var salt = Convert.FromBase64String(partes[2]);
                var hashEsperado = Convert.FromBase64String(partes[3]);
                var hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                    senhaDigitada, salt, iteracoes, HashAlgorithmName.SHA256, hashEsperado.Length);

                return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
            }
            catch
            {
                return false;
            }
        }
    }
}