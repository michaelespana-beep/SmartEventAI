using System;
using System.Security.Cryptography;

namespace SmartEventAI.Aplicacion.Servicios
{
    /// <summary>
    /// Hash de contraseñas con PBKDF2-HMACSHA256 (API nativa de .NET, sin
    /// dependencias externas). Formato almacenado: "iteraciones.salt.hash"
    /// en Base64, todo en un solo campo NVARCHAR(256) — nunca se guarda ni
    /// se registra la contraseña en texto plano.
    /// </summary>
    public static class PasswordHasher
    {
        private const int Iteraciones = 100_000;
        private const int TamanoSalt = 16;
        private const int TamanoHash = 32;

        public static string Hashear(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(TamanoSalt);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
            return $"{Iteraciones}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        public static bool Verificar(string password, string hashAlmacenado)
        {
            var partes = hashAlmacenado.Split('.', 3);
            if (partes.Length != 3) return false;

            int iteraciones = int.Parse(partes[0]);
            byte[] salt = Convert.FromBase64String(partes[1]);
            byte[] hashEsperado = Convert.FromBase64String(partes[2]);

            byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                password, salt, iteraciones, HashAlgorithmName.SHA256, hashEsperado.Length);

            return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
        }
    }
}
