using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    [TestClass]
    public class HashingTests
    {
        [TestMethod]
        public void Calcular_UsaFormatoPbkdf2()
        {
            var hash = Hashing.Calcular("Clave123!");

            var partes = hash.Split(':');
            Assert.AreEqual(4, partes.Length);
            Assert.AreEqual("pbkdf2", partes[0]);
            Assert.AreEqual("100000", partes[1]);
            Assert.AreEqual(32, partes[2].Length, "Sal de 16 bytes en hexadecimal");
            Assert.AreEqual(64, partes[3].Length, "Hash de 32 bytes en hexadecimal");
        }

        [TestMethod]
        public void Calcular_MismaClave_DistintaSal()
        {
            var h1 = Hashing.Calcular("Clave123!");
            var h2 = Hashing.Calcular("Clave123!");

            Assert.AreNotEqual(h1, h2);
        }

        [TestMethod]
        public void Calcular_NoGuardaLaClaveEnTextoPlano()
        {
            var hash = Hashing.Calcular("Clave123!");

            Assert.IsFalse(hash.Contains("Clave123!"));
        }

        [TestMethod]
        public void Calcular_ClaveNull_Lanza()
        {
            Assert.ThrowsException<ArgumentNullException>(() => Hashing.Calcular(null));
        }

        [TestMethod]
        public void Verificar_ClaveCorrecta_DevuelveTrue()
        {
            var hash = Hashing.Calcular("Clave123!");

            Assert.IsTrue(Hashing.Verificar("Clave123!", hash));
        }

        [TestMethod]
        public void Verificar_ClaveIncorrecta_DevuelveFalse()
        {
            var hash = Hashing.Calcular("Clave123!");

            Assert.IsFalse(Hashing.Verificar("clave123!", hash));
            Assert.IsFalse(Hashing.Verificar("", hash));
            Assert.IsFalse(Hashing.Verificar(null, hash));
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("basura")]
        [DataRow("pbkdf2:abc:00:00")]
        [DataRow("pbkdf2:100000:zz:zz")]
        [DataRow("a:b:c")]
        [DataRow("pbkdf2:100000:0011:00")] // sal de 2 bytes: Rfc2898DeriveBytes exige 8
        public void Verificar_HashCorrupto_DevuelveFalseSinLanzar(string almacenado)
        {
            Assert.IsFalse(Hashing.Verificar("Clave123!", almacenado));
        }

        [TestMethod]
        public void Verificar_FormatoLegadoSha256_SigueFuncionando()
        {
            var legado = HashLegado("Clave123!");

            Assert.IsTrue(Hashing.Verificar("Clave123!", legado));
            Assert.IsFalse(Hashing.Verificar("Otra", legado));
        }

        // Auditoria A-14: el token de sesion se compara con esta funcion.
        [TestMethod]
        public void IgualesEnTiempoConstante_ComparaTextoExacto()
        {
            Assert.IsTrue(Hashing.IgualesEnTiempoConstante("abc123", "abc123"));
            Assert.IsFalse(Hashing.IgualesEnTiempoConstante("abc123", "abc124"));
            Assert.IsFalse(Hashing.IgualesEnTiempoConstante("abc123", "ABC123"));
            Assert.IsFalse(Hashing.IgualesEnTiempoConstante("abc123", "abc12"));
            Assert.IsFalse(Hashing.IgualesEnTiempoConstante("abc123", null));
            Assert.IsFalse(Hashing.IgualesEnTiempoConstante(null, "abc123"));
        }

        [TestMethod]
        public void NecesitaRehash_LegadoSi_ActualNo()
        {
            Assert.IsTrue(Hashing.NecesitaRehash(HashLegado("Clave123!")));
            Assert.IsFalse(Hashing.NecesitaRehash(Hashing.Calcular("Clave123!")));
            Assert.IsFalse(Hashing.NecesitaRehash(null));
        }

        [TestMethod]
        public void NecesitaRehash_Pbkdf2ConPocasIteraciones_Si()
        {
            var partes = Hashing.Calcular("Clave123!").Split(':');
            partes[1] = "1000";

            Assert.IsTrue(Hashing.NecesitaRehash(string.Join(":", partes)));
        }

        // Formato anterior: "<sal-hex>:<sha256(sal + clave)-hex>".
        private static string HashLegado(string clave)
        {
            var sal = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();
            var datos = sal.Concat(Encoding.UTF8.GetBytes(clave)).ToArray();
            using (var sha = SHA256.Create())
                return Hex(sal) + ":" + Hex(sha.ComputeHash(datos));
        }

        private static string Hex(byte[] bytes) =>
            string.Concat(bytes.Select(b => b.ToString("x2")));
    }
}
