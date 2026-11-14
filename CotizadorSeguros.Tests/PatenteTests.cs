using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Formato de patente (BO_Vehiculo.PatronPatente): auto anterior, auto Mercosur,
    // moto anterior y moto Mercosur. Cualquier otra combinacion se rechaza.
    [TestClass]
    public class PatenteTests
    {
        private static bool Valida(string patente) => Regex.IsMatch(patente, BO_Vehiculo.PatronPatente);

        [DataTestMethod]
        [DataRow("ABC123")]   // auto, formato anterior
        [DataRow("AB123CD")]  // auto, Mercosur
        [DataRow("123ABC")]   // moto, formato anterior
        [DataRow("A123BCD")]  // moto, Mercosur
        [DataRow("ab123cd")]  // minusculas
        public void Patente_FormatosValidos(string patente)
        {
            Assert.IsTrue(Valida(patente), patente);
        }

        [DataTestMethod]
        [DataRow("AB123")]
        [DataRow("AB123C")]
        [DataRow("ABC123D")]
        [DataRow("ABC123DE")]
        [DataRow("AB 123 CD")]
        [DataRow("")]
        public void Patente_FormatosInvalidos(string patente)
        {
            Assert.IsFalse(Valida(patente), patente);
        }
    }
}
