using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using CotizadorSeguros.DAL;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // DVH generico de una fila y DVV encadenado de una tabla.
    [TestClass]
    public class DigitoVerificadorTests
    {
        private static DataRow Fila(string nombre = "Auto", decimal monto = 1500.50m, string dvh = null, byte[] cifrado = null)
        {
            var tabla = new DataTable("Producto");
            tabla.Columns.Add("Id", typeof(int));
            tabla.Columns.Add("Nombre", typeof(string));
            tabla.Columns.Add("Monto", typeof(decimal));
            tabla.Columns.Add("Fecha", typeof(DateTime));
            tabla.Columns.Add("Activo", typeof(bool));
            tabla.Columns.Add("Descripcion", typeof(byte[]));
            tabla.Columns.Add("DVH", typeof(string));
            return tabla.Rows.Add(1, nombre, monto, new DateTime(2026, 10, 16, 21, 20, 0), true,
                                  (object)cifrado ?? DBNull.Value, (object)dvh ?? DBNull.Value);
        }

        [TestMethod]
        public void Dvh_MismaFila_MismoValor()
        {
            Assert.AreEqual(DigitoVerificadorFila.Calcular(Fila()), DigitoVerificadorFila.Calcular(Fila()));
        }

        [TestMethod]
        public void Dvh_EsSha256EnHexadecimal()
        {
            var dvh = DigitoVerificadorFila.Calcular(Fila());

            Assert.AreEqual(64, dvh.Length);
            StringAssert.Matches(dvh, new System.Text.RegularExpressions.Regex("^[0-9a-f]{64}$"));
        }

        [TestMethod]
        public void Dvh_CambiaSiSeModificaUnDato()
        {
            var original = DigitoVerificadorFila.Calcular(Fila());

            Assert.AreNotEqual(original, DigitoVerificadorFila.Calcular(Fila(nombre: "Moto")));
            Assert.AreNotEqual(original, DigitoVerificadorFila.Calcular(Fila(monto: 1500.51m)));
        }

        [TestMethod]
        public void Dvh_CambiaSiSeModificaUnDatoCifrado()
        {
            var a = DigitoVerificadorFila.Calcular(Fila(cifrado: new byte[] { 1, 2, 3 }));
            var b = DigitoVerificadorFila.Calcular(Fila(cifrado: new byte[] { 1, 2, 4 }));

            Assert.AreNotEqual(a, b);
        }

        [TestMethod]
        public void Dvh_IgnoraLaPropiaColumnaDvh()
        {
            Assert.AreEqual(DigitoVerificadorFila.Calcular(Fila(dvh: null)),
                            DigitoVerificadorFila.Calcular(Fila(dvh: "cualquier cosa")));
        }

        [TestMethod]
        public void Dvh_NoDependeDeLaCulturaDelServidor()
        {
            var cultura = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("es-AR");
                var enEspanol = DigitoVerificadorFila.Calcular(Fila());
                Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");
                var enIngles = DigitoVerificadorFila.Calcular(Fila());

                Assert.AreEqual(enEspanol, enIngles);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = cultura;
            }
        }

        [TestMethod]
        public void Dvh_CerosDecimalesNoCambianElValor()
        {
            Assert.AreEqual(DigitoVerificadorFila.Calcular(Fila(monto: 1.5m)),
                            DigitoVerificadorFila.Calcular(Fila(monto: 1.50m)));
        }

        [TestMethod]
        public void Dvv_EncadenarUnaFilaEquivaleARecalcularTodo()
        {
            var dvvDos = DigitoVerificadorFila.DvvEncadenado(new[] { "a", "b" });

            var incremental = DigitoVerificadorFila.Encadenar(dvvDos, "c");
            var completo = DigitoVerificadorFila.DvvEncadenado(new[] { "a", "b", "c" });

            Assert.AreEqual(completo, incremental);
        }

        [TestMethod]
        public void Dvv_DependeDelOrdenDeLasFilas()
        {
            Assert.AreNotEqual(DigitoVerificadorFila.DvvEncadenado(new[] { "a", "b" }),
                               DigitoVerificadorFila.DvvEncadenado(new[] { "b", "a" }));
        }

        [TestMethod]
        public void Dvv_DetectaFilaBorrada()
        {
            Assert.AreNotEqual(DigitoVerificadorFila.DvvEncadenado(new[] { "a", "b", "c" }),
                               DigitoVerificadorFila.DvvEncadenado(new[] { "a", "c" }));
        }

        [TestMethod]
        public void Dvv_TienePrefijoDeFormatoEncadenado()
        {
            var dvv = DigitoVerificadorFila.DvvEncadenado(new[] { "a" });

            Assert.IsTrue(DigitoVerificadorFila.EsEncadenado(dvv));
            Assert.IsFalse(DigitoVerificadorFila.EsEncadenado("abc123"));
            Assert.IsFalse(DigitoVerificadorFila.EsEncadenado(null));
        }

        [TestMethod]
        public void TablasProtegidas_CubrenLasTablasDeNegocio()
        {
            var esperadas = new[]
            {
                "Usuario", "Componente", "FamiliaHijo", "UsuarioComponente", "Cliente", "Vehiculo",
                "Cotizacion", "CotizacionVehiculo", "CotizacionDescuento", "Poliza", "PolizaVehiculo",
                "PolizaVersion", "EndosoPoliza", "Producto", "TipoCobertura", "FactorRiesgo",
                "FactorRiesgoCliente", "Descuento", "EventoBitacora", "Idioma", "Traduccion",
                "IntentoLogin", "BloqueoIp", "ChatbotRespuesta", "Incidencia", "IncidenciaHistorial",
                "RecuperacionClave", "Configuracion", "SesionActiva",
                "UsuarioDobleFactor", "CodigoRecuperacion"
            };

            foreach (var tabla in esperadas)
                Assert.IsTrue(DigitoVerificadorFila.TablasSelladas.Contains(tabla) ||
                              DigitoVerificadorFila.TablasDvhPropio.Contains(tabla),
                              "Tabla sin DVH: " + tabla);
        }
    }
}
