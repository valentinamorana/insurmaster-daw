using System;
using System.Security.Cryptography;
using System.Text;

namespace CotizadorSeguros.BO.Seguridad
{
    // Codigos de un solo uso basados en el tiempo (TOTP, RFC 6238), sin servicios
    // externos: HMAC-SHA1, 6 digitos y periodos de 30 segundos. Es el formato que leen
    // Google Authenticator, Microsoft Authenticator y las demas apps compatibles.
    public static class Totp
    {
        public const int Digitos = 6;
        public const int SegundosPorPaso = 30;
        // Se acepta el periodo actual y uno antes o despues (relojes desfasados).
        public const int Tolerancia = 1;
        public const int BytesSecreto = 20;   // 160 bits, lo que recomienda la RFC 4226 para SHA-1

        private static readonly DateTime Epoca = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static byte[] GenerarSecreto()
        {
            var bytes = new byte[BytesSecreto];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes;
        }

        // Numero de periodo de 30 s desde 1970 (T de la RFC 6238).
        public static long Paso(DateTime utc) =>
            (long)Math.Floor((utc.ToUniversalTime() - Epoca).TotalSeconds / SegundosPorPaso);

        // HOTP (RFC 4226) del contador: HMAC-SHA1, truncado dinamico y 6 digitos.
        public static string Codigo(byte[] secreto, long paso)
        {
            var contador = BitConverter.GetBytes(paso);
            if (BitConverter.IsLittleEndian) Array.Reverse(contador);
            byte[] hash;
            using (var hmac = new HMACSHA1(secreto)) hash = hmac.ComputeHash(contador);
            var desplazamiento = hash[hash.Length - 1] & 0x0F;
            var binario = ((hash[desplazamiento] & 0x7F) << 24)
                        | (hash[desplazamiento + 1] << 16)
                        | (hash[desplazamiento + 2] << 8)
                        | hash[desplazamiento + 3];
            return (binario % 1000000).ToString("D6");
        }

        // Compara el codigo con los periodos de la ventana (sin cortar en el primero
        // distinto: tiempo constante). Devuelve el periodo que coincidio.
        public static bool Verificar(byte[] secreto, string codigo, DateTime utc, out long pasoAceptado)
        {
            pasoAceptado = -1;
            codigo = (codigo ?? "").Replace(" ", "");
            if (codigo.Length != Digitos) return false;
            foreach (var c in codigo) if (c < '0' || c > '9') return false;

            var actual = Paso(utc);
            var encontrado = false;
            for (var d = -Tolerancia; d <= Tolerancia; d++)
            {
                if (IgualesEnTiempoConstante(Codigo(secreto, actual + d), codigo) && !encontrado)
                {
                    encontrado = true;
                    pasoAceptado = actual + d;
                }
            }
            return encontrado;
        }

        internal static bool IgualesEnTiempoConstante(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            var diferencia = 0;
            for (var i = 0; i < a.Length; i++) diferencia |= a[i] ^ b[i];
            return diferencia == 0;
        }

        // otpauth://totp/Emisor:cuenta?secret=...&issuer=Emisor (formato de Google
        // Authenticator, que leen todas las apps).
        public static string UriOtpAuth(string emisor, string cuenta, string secretoBase32)
        {
            var etiqueta = Uri.EscapeDataString(emisor) + ":" + Uri.EscapeDataString(cuenta);
            return "otpauth://totp/" + etiqueta + "?secret=" + secretoBase32 + "&issuer=" + Uri.EscapeDataString(emisor)
                   + "&algorithm=SHA1&digits=" + Digitos + "&period=" + SegundosPorPaso;
        }

        // ---- Base32 (RFC 4648, sin relleno), el formato de las claves de las apps ----

        private const string Alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        public static string Base32(byte[] datos)
        {
            var sb = new StringBuilder((datos.Length * 8 + 4) / 5);
            int buffer = 0, bits = 0;
            foreach (var b in datos)
            {
                buffer = (buffer << 8) | b;
                bits += 8;
                while (bits >= 5)
                {
                    sb.Append(Alfabeto[(buffer >> (bits - 5)) & 31]);
                    bits -= 5;
                }
            }
            if (bits > 0) sb.Append(Alfabeto[(buffer << (5 - bits)) & 31]);
            return sb.ToString();
        }

        public static byte[] DesdeBase32(string texto)
        {
            texto = (texto ?? "").Replace(" ", "").Replace("-", "").TrimEnd('=').ToUpperInvariant();
            var salida = new byte[texto.Length * 5 / 8];
            int buffer = 0, bits = 0, i = 0;
            foreach (var c in texto)
            {
                var valor = Alfabeto.IndexOf(c);
                if (valor < 0) throw new FormatException("Clave Base32 invalida.");
                buffer = (buffer << 5) | valor;
                bits += 5;
                if (bits >= 8)
                {
                    salida[i++] = (byte)((buffer >> (bits - 8)) & 0xFF);
                    bits -= 8;
                }
            }
            return salida;
        }

        // "JBSW Y3DP EHPK 3PXP": la clave en grupos de 4 para copiarla a mano.
        public static string EnGrupos(string base32)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < base32.Length; i++)
            {
                if (i > 0 && i % 4 == 0) sb.Append(' ');
                sb.Append(base32[i]);
            }
            return sb.ToString();
        }
    }
}
