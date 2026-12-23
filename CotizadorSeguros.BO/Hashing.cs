using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace CotizadorSeguros.BO
{
    // Hash de password con PBKDF2 (Rfc2898DeriveBytes / HMAC-SHA256, 100k iteraciones)
    // + sal aleatoria de 16 bytes por usuario.
    // Formato nuevo: "pbkdf2:<iteraciones>:<sal-hex>:<hash-hex>".
    //
    // SHA-256 de una sola pasada (formato legado "<sal-hex>:<hash-hex>") es demasiado
    // rapido y vulnerable a fuerza bruta/diccionario en GPU. Verificar() sigue
    // soportando el formato legado para no romper hashes ya almacenados; los nuevos
    // (alta / cambio de password) usan PBKDF2, y los legados se re-hashean a PBKDF2
    // en el primer login exitoso (NecesitaRehash, BO_Usuario.IniciarSesion).
    public static class Hashing
    {
        private const int BytesDeSal = 16;
        private const int BytesDeHash = 32;
        private const int Iteraciones = 100_000;
        private const string PrefijoPbkdf2 = "pbkdf2";

        public static string Calcular(string password)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));
            var sal = new byte[BytesDeSal];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(sal);
            var hash = Pbkdf2(password, sal, Iteraciones, BytesDeHash);
            return string.Join(":",
                PrefijoPbkdf2,
                Iteraciones.ToString(CultureInfo.InvariantCulture),
                AHexadecimal(sal),
                AHexadecimal(hash));
        }

        public static bool Verificar(string password, string almacenado)
        {
            if (string.IsNullOrEmpty(almacenado) || password == null) return false;
            var partes = almacenado.Split(':');

            // Formato nuevo: pbkdf2:<iter>:<sal-hex>:<hash-hex>
            if (partes.Length == 4 && partes[0] == PrefijoPbkdf2)
            {
                if (!int.TryParse(partes[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var iter) || iter <= 0)
                    return false;
                byte[] sal, esperado;
                try { sal = DesdeHex(partes[2]); esperado = DesdeHex(partes[3]); }
                catch { return false; }
                // Rfc2898DeriveBytes exige una sal de al menos 8 bytes: con una mas corta
                // lanzaria ArgumentException y cortaria el login en vez de rechazar el hash.
                if (sal.Length < 8 || esperado.Length == 0) return false;
                var actual = Pbkdf2(password, sal, iter, esperado.Length);
                return IgualesEnTiempoConstante(actual, esperado);
            }

            // Formato legado: <sal-hex>:<hash-hex> (SHA-256 de una pasada).
            if (partes.Length == 2)
            {
                byte[] sal;
                try { sal = DesdeHex(partes[0]); }
                catch { return false; }
                var esperado = AHexadecimal(CalcularSha256(sal, password));
                return IgualesEnTiempoConstante(esperado, partes[1]);
            }

            return false;
        }

        // El formato legado (SHA-256 de una pasada) o un PBKDF2 con menos iteraciones
        // que las actuales se reemplazan en el primer login exitoso: es el unico
        // momento en que tenemos la contrasena en claro para volver a hashearla.
        // Sin esto, un hash legado quedaba para siempre (hasta que el usuario
        // cambiara la contrasena) y era el mas facil de romper si se filtraba la tabla.
        public static bool NecesitaRehash(string almacenado)
        {
            if (string.IsNullOrEmpty(almacenado)) return false;
            var partes = almacenado.Split(':');
            if (partes.Length == 2) return true;   // legado
            if (partes.Length == 4 && partes[0] == PrefijoPbkdf2)
                return int.TryParse(partes[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var iter)
                       && iter < Iteraciones;
            return false;
        }

        // Verificacion contra un hash de relleno, con el mismo costo que una real. La
        // usa el login cuando el usuario no existe, esta inactivo o bloqueado: si en
        // esos casos se contestara al instante, el tiempo de respuesta revelaria que
        // nombres de usuario existen aunque el mensaje sea el mismo.
        private static readonly Lazy<string> _hashDeRelleno =
            new Lazy<string>(() => Calcular(Guid.NewGuid().ToString("N")));

        public static void VerificarDeRelleno(string password) =>
            Verificar(password ?? string.Empty, _hashDeRelleno.Value);

        private static byte[] Pbkdf2(string password, byte[] sal, int iteraciones, int bytes)
        {
            using (var derivador = new Rfc2898DeriveBytes(password, sal, iteraciones, HashAlgorithmName.SHA256))
                return derivador.GetBytes(bytes);
        }

        private static byte[] CalcularSha256(byte[] sal, string password)
        {
            var pw = Encoding.UTF8.GetBytes(password);
            var buffer = new byte[sal.Length + pw.Length];
            Buffer.BlockCopy(sal, 0, buffer, 0, sal.Length);
            Buffer.BlockCopy(pw, 0, buffer, sal.Length, pw.Length);
            using (var sha = SHA256.Create()) return sha.ComputeHash(buffer);
        }

        private static string AHexadecimal(byte[] bytes)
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

        // Comparacion en tiempo constante para evitar timing attacks en Verificar.
        private static bool IgualesEnTiempoConstante(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        // Publica: la usa tambien la GUI para el token de sesion (SesionSeguridad).
        public static bool IgualesEnTiempoConstante(string a, string b)
        {
            if (a == null || b == null) return false;
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
