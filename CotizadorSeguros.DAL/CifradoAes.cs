using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CotizadorSeguros.DAL
{
    // Cifrado REVERSIBLE (AES-256) para datos sensibles at-rest (tabla Cliente).
    // A diferencia del hashing (irreversible, una via), aca el dato se recupera con la
    // clave. Vive en la capa DAL porque el cifrado de columnas es una preocupacion de
    // persistencia (el DAL no puede depender del BO).
    //
    // Dos modos:
    //  - Cifrar/Descifrar: IV aleatorio por valor (no determinista). Mas seguro; para
    //    campos de texto libre que no se buscan ni agrupan (Nombre, Apellido, etc.).
    //  - CifrarDeterminista: IV fijo. El mismo texto siempre da el mismo cifrado, asi se
    //    preservan '=' y GROUP BY en BD (Dni, CodigoPostal). Filtra igualdad entre
    //    valores, por eso solo se usa donde hace falta.
    //
    // Cada salida lleva prefijo ("enc:" / "encd:") para que Descifrar sepa el modo y
    // deje pasar tal cual los valores sin prefijo (registros legados en texto plano).
    // La clave va embebida como constante, misma decision que la connection string.
    public static class CifradoAes
    {
        private const string PrefijoAleatorio    = "enc:";
        private const string PrefijoDeterminista = "encd:";

        // Clave AES-256 (32 bytes) e IV determinista (16 bytes), en base64.
        private const string ClaveBase64 = "+cR5ULXZtBSrsw2arxo8orWOFhrRFc6eFSyOOQfvOrU=";
        private const string IvDeterministaBase64 = "fHxsGfTIPpaBlLohD0evtw==";

        private static readonly byte[] Clave = Convert.FromBase64String(ClaveBase64);
        private static readonly byte[] IvDeterminista = Convert.FromBase64String(IvDeterministaBase64);

        public static string Cifrar(string texto)
        {
            if (texto == null) return null;
            using (var aes = CrearAes())
            {
                aes.GenerateIV();
                var cifrado = Transformar(aes.CreateEncryptor(), Encoding.UTF8.GetBytes(texto));
                // [IV (16 bytes)][cifrado] -> base64
                var salida = new byte[aes.IV.Length + cifrado.Length];
                Buffer.BlockCopy(aes.IV, 0, salida, 0, aes.IV.Length);
                Buffer.BlockCopy(cifrado, 0, salida, aes.IV.Length, cifrado.Length);
                return PrefijoAleatorio + Convert.ToBase64String(salida);
            }
        }

        public static string CifrarDeterminista(string texto)
        {
            if (texto == null) return null;
            using (var aes = CrearAes())
            {
                aes.IV = IvDeterminista;
                var cifrado = Transformar(aes.CreateEncryptor(), Encoding.UTF8.GetBytes(texto));
                return PrefijoDeterminista + Convert.ToBase64String(cifrado);
            }
        }

        // Reversa ambos modos. Si no tiene prefijo conocido, asume texto plano legado.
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

            // Sin prefijo: registro viejo en texto plano. Se cifra al re-guardarse.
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
