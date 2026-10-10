using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CotizadorSeguros.DAL
{
    // LEGADO. Hasta la version anterior los datos de Cliente se cifraban en C# con
    // AES-256 y la clave embebida aca. Ahora el cifrado lo hace SQL Server (ver
    // BaseDAL.Cifrar/Descifrar) y esta clase solo sirve para LEER esos valores viejos
    // una unica vez, en DAL_MigracionCifrado. Cuando todas las bases esten migradas
    // se puede borrar el archivo (y con el, la clave).
    //
    // Formatos que entiende: "enc:" + base64(IV aleatorio + cifrado) y
    // "encd:" + base64(cifrado con IV fijo). Sin prefijo = texto plano.
    internal static class CifradoAes
    {
        private const string PrefijoAleatorio    = "enc:";
        private const string PrefijoDeterminista = "encd:";

        // Clave AES-256 (32 bytes) e IV determinista (16 bytes), en base64.
        private const string ClaveBase64 = "+cR5ULXZtBSrsw2arxo8orWOFhrRFc6eFSyOOQfvOrU=";
        private const string IvDeterministaBase64 = "fHxsGfTIPpaBlLohD0evtw==";

        private static readonly byte[] Clave = Convert.FromBase64String(ClaveBase64);
        private static readonly byte[] IvDeterminista = Convert.FromBase64String(IvDeterministaBase64);

        public static string Descifrar(string valor)
        {
            if (string.IsNullOrEmpty(valor)) return valor;

            if (valor.StartsWith(PrefijoDeterminista, StringComparison.Ordinal))
            {
                var datos = Convert.FromBase64String(valor.Substring(PrefijoDeterminista.Length));
                using (var aes = CrearAes())
                {
                    aes.IV = IvDeterminista;
                    return Encoding.UTF8.GetString(Transformar(aes.CreateDecryptor(), datos));
                }
            }

            if (valor.StartsWith(PrefijoAleatorio, StringComparison.Ordinal))
            {
                var todo = Convert.FromBase64String(valor.Substring(PrefijoAleatorio.Length));
                using (var aes = CrearAes())
                {
                    var iv = new byte[16];
                    var cifrado = new byte[todo.Length - 16];
                    Buffer.BlockCopy(todo, 0, iv, 0, 16);
                    Buffer.BlockCopy(todo, 16, cifrado, 0, cifrado.Length);
                    aes.IV = iv;
                    return Encoding.UTF8.GetString(Transformar(aes.CreateDecryptor(), cifrado));
                }
            }

            // Sin prefijo: registro viejo en texto plano.
            return valor;
        }

        private static Aes CrearAes()
        {
            var aes = Aes.Create();
            aes.Key = Clave;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            return aes;
        }

        private static byte[] Transformar(ICryptoTransform t, byte[] entrada)
        {
            using (t)
            using (var ms = new MemoryStream())
            {
                using (var cs = new CryptoStream(ms, t, CryptoStreamMode.Write))
                    cs.Write(entrada, 0, entrada.Length);
                return ms.ToArray();
            }
        }
    }
}
