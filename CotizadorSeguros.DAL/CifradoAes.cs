using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CotizadorSeguros.DAL
{
    // LEGADO. Hasta la version anterior los datos de Cliente se cifraban en C# con
    // AES-256 y una clave embebida en el codigo. Ahora el cifrado lo hace SQL Server (ver
    // BaseDAL.Cifrar/Descifrar) y esta clase solo sirve para LEER esos valores viejos
    // una unica vez, en DAL_MigracionCifrado. Cuando todas las bases esten migradas
    // se puede borrar el archivo.
    //
    // Formatos que entiende: "enc:" + base64(IV aleatorio + cifrado) y
    // "encd:" + base64(cifrado con IV fijo). Sin prefijo = texto plano.
    internal static class CifradoAes
    {
        private const string PrefijoAleatorio    = "enc:";
        private const string PrefijoDeterminista = "encd:";

        // La clave vieja ya no esta en el codigo: produccion esta migrada y solo hace
        // falta para migrar una base que todavia tenga columnas *_Legado. En ese caso se
        // pasa por la variable de entorno INSURMASTER_AES_LEGADO = "<clave base64>:<iv base64>"
        // (la clave AES-256 de 32 bytes y el IV determinista de 16 que usaba la version
        // anterior; estan en el historial de git, en CifradoAes.cs antes de este cambio).
        public const string VariableClave = "INSURMASTER_AES_LEGADO";

        private static readonly Lazy<Tuple<byte[], byte[]>> ClaveEIv = new Lazy<Tuple<byte[], byte[]>>(() =>
        {
            var valor = Environment.GetEnvironmentVariable(VariableClave);
            var partes = valor?.Split(':');
            if (partes == null || partes.Length != 2)
                throw new InvalidOperationException(
                    "Hay clientes con el cifrado viejo de C# y falta la variable de entorno "
                    + VariableClave + " (formato <clave base64>:<iv base64>) para migrarlos.");
            return Tuple.Create(Convert.FromBase64String(partes[0]), Convert.FromBase64String(partes[1]));
        });

        private static byte[] Clave => ClaveEIv.Value.Item1;
        private static byte[] IvDeterminista => ClaveEIv.Value.Item2;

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
