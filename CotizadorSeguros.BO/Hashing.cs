using System;
using System.Security.Cryptography;
using System.Text;

namespace CotizadorSeguros.BO
{
    // Hash de password con SHA-256 + sal aleatoria de 16 bytes por usuario.
    // Formato: "<sal-hex>:<hash-hex>" (32 + 1 + 64 = 97 chars, entra en NVARCHAR(200)).
    public static class Hashing
    {
        private const int BytesDeSal = 16;

        public static string Calcular(string password)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));
            var sal = new byte[BytesDeSal];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(sal);
            return AHex(sal) + ":" + AHex(CalcularSha256(sal, password));
        }

        public static bool Verificar(string password, string almacenado)
        {
            if (string.IsNullOrEmpty(almacenado) || password == null) return false;
            var partes = almacenado.Split(':');
            if (partes.Length != 2) return false;

            byte[] sal;
            try { sal = DesdeHex(partes[0]); }
            catch { return false; }

            var esperado = AHex(CalcularSha256(sal, password));
            return IgualesEnTiempoConstante(esperado, partes[1]);
        }

        private static byte[] CalcularSha256(byte[] sal, string password)
        {
            var pw = Encoding.UTF8.GetBytes(password);
            var buffer = new byte[sal.Length + pw.Length];
            Buffer.BlockCopy(sal, 0, buffer, 0, sal.Length);
            Buffer.BlockCopy(pw, 0, buffer, sal.Length, pw.Length);
            using (var sha = SHA256.Create()) return sha.ComputeHash(buffer);
        }

        private static string AHex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        private static byte[] DesdeHex(string hex)
        {
            if (hex.Length % 2 != 0) throw new FormatException();
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }

        // Comparacion tiempo-constante para evitar timing attacks en Verificar.
        private static bool IgualesEnTiempoConstante(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
