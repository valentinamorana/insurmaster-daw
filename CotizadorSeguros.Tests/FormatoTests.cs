using System;
using System.Globalization;
using System.Threading;
using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // RF-10: fechas, numeros y moneda con el formato del idioma.
    [TestClass]
    public class FormatoTests
    {
        private static readonly DateTime Fecha = new DateTime(2026, 12, 21, 14, 30, 5);

        private static T ConIdioma<T>(string codigo, Func<T> accion)
        {
            var anterior = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = Formato.CulturaDe(codigo);
            try { return accion(); }
            finally { Thread.CurrentThread.CurrentCulture = anterior; }
        }

        [TestMethod]
        public void RF10_Espanol_DiaMesAnio_YPesosConPuntoDeMiles()
        {
            Assert.AreEqual("21/12/2026", ConIdioma("es", () => Formato.Fecha(Fecha)));
            Assert.AreEqual("21/12/2026 14:30", ConIdioma("es", () => Formato.FechaHora(Fecha)));
            Assert.AreEqual("$ 1.234,56", ConIdioma("es", () => Formato.Moneda(1234.56m)));
            Assert.AreEqual("-$ 1.234,56", ConIdioma("es", () => Formato.Moneda(-1234.56m)));
            Assert.AreEqual("1.234.567", ConIdioma("es", () => Formato.Numero(1234567)));
            Assert.AreEqual("0,95", ConIdioma("es", () => Formato.Numero(0.95m, 2)));
        }

        [TestMethod]
        public void RF10_Ingles_MesDiaAnio_YComaDeMiles()
        {
            Assert.AreEqual("12/21/2026", ConIdioma("en", () => Formato.Fecha(Fecha)));
            Assert.AreEqual("$1,234.56", ConIdioma("en", () => Formato.Moneda(1234.56m)));
            Assert.AreEqual("1,234,567", ConIdioma("en", () => Formato.Numero(1234567)));
            StringAssert.StartsWith(ConIdioma("en", () => Formato.FechaHora(Fecha)), "12/21/2026 2:30");
        }

        // La carga de fechas no depende del idioma.
        [TestMethod]
        public void RF10_ElTextoParaCargarUnaFechaEsSiempreAnioMesDia()
        {
            Assert.AreEqual("2026/12/21", ConIdioma("es", () => Formato.TextoFecha(Fecha)));
            Assert.AreEqual("2026/12/21", ConIdioma("en", () => Formato.TextoFecha(Fecha)));
            Assert.AreEqual("", Formato.TextoFecha(null));
        }

        // Un idioma agregado desde el ABM con otro calendario no cambia el año, y uno
        // desconocido usa el formato de es.
        [TestMethod]
        public void RF10_OtrosIdiomas_CalendarioGregoriano()
        {
            StringAssert.Contains(ConIdioma("ar", () => Formato.Fecha(Fecha)), "2026");
            StringAssert.Contains(ConIdioma("th", () => Formato.Fecha(Fecha)), "2026");
            Assert.AreEqual("21/12/2026", ConIdioma("zz", () => Formato.Fecha(Fecha)));
            Assert.AreEqual("21.12.2026", ConIdioma("de", () => Formato.Fecha(Fecha)));
        }

        // El DVH no depende del idioma de quien guarda.
        [TestMethod]
        public void RF10_ElDvhNoCambiaConElIdioma()
        {
            var c = new CotizadorSeguros.Entity.Cliente { Id = 1, Dni = "31163703", Nombre = "Ana", Apellido = "Perez", FechaNacimiento = Fecha.Date };
            var es = ConIdioma("es", () => VerificadorIntegridad.CalcularDVH(c));
            Assert.AreEqual(es, ConIdioma("en", () => VerificadorIntegridad.CalcularDVH(c)));
            Assert.AreEqual(es, ConIdioma("th", () => VerificadorIntegridad.CalcularDVH(c)));
            Assert.AreEqual(es, ConIdioma("ar", () => VerificadorIntegridad.CalcularDVH(c)));
        }
    }
}
