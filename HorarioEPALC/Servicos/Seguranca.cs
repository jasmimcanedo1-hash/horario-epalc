using System.Security.Cryptography;
using HorarioEPALC.Models;
using Microsoft.AspNetCore.Identity;

namespace HorarioEPALC.Servicos
{
    public static class Seguranca
    {
        private static readonly PasswordHasher<Utilizador> Hasher = new();

        public static string CriarHash(Utilizador utilizador, string password)
        {
            return Hasher.HashPassword(utilizador, password);
        }

        public static bool Verificar(Utilizador utilizador, string password)
        {
            if (string.IsNullOrEmpty(utilizador.PasswordHash))
            {
                return false;
            }

            return Hasher.VerifyHashedPassword(utilizador, utilizador.PasswordHash, password)
                != PasswordVerificationResult.Failed;
        }

        /// <summary>Palavra-passe aleatória fácil de ler (sem 0/O, 1/l/I).</summary>
        public static string GerarPassword(int tamanho = 10)
        {
            const string letras = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var caracteres = new char[tamanho];
            for (int i = 0; i < tamanho; i++)
            {
                caracteres[i] = letras[RandomNumberGenerator.GetInt32(letras.Length)];
            }

            return new string(caracteres);
        }
    }
}
