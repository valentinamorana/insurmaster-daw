using System;
using System.Linq;
using CotizadorSeguros.BO.Identidad;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // RF-05: padron simulado coherente y servicio de identidad desacoplado.
    [TestClass]
    public class PadronSimuladoTests
    {
        [TestMethod]
        public void Dni44Millones_NacioEntre2000Y2008()
        {
            foreach (var dni in new[] { "44000001", "44123457", "44999999", "40000001", "44567891" })
            {
                var p = PadronSimulado.Buscar(dni);
                Assert.IsTrue(p.Encontrada, dni);
                Assert.IsTrue(p.FechaNacimiento.Year >= 2000 && p.FechaNacimiento.Year <= 2008, dni + " -> " + p.FechaNacimiento.Year);
            }
        }

        [TestMethod]
        public void Dni64Millones_NoEncontrado()
        {
            foreach (var dni in new[] { "64000001", "60000000", "69999999", "64555555" })
            {
                var p = PadronSimulado.Buscar(dni);
                Assert.IsFalse(p.Encontrada, dni);
                Assert.AreEqual(ResultadoIdentidad.NoEncontrada, ServicioIdentidad.Consultar(dni));
            }
        }

        [TestMethod]
        public void DniMenorA10Millones_NoEncontrado()
        {
            Assert.IsFalse(PadronSimulado.Buscar("09999999").Encontrada);
            Assert.IsFalse(PadronSimulado.Buscar("00000001").Encontrada);
            Assert.IsFalse(PadronSimulado.Buscar("1234567").Encontrada);   // 7 digitos
            Assert.IsFalse(PadronSimulado.Buscar("").Encontrada);
            Assert.IsFalse(PadronSimulado.Buscar(null).Encontrada);
        }

        [TestMethod]
        public void MismoDni_MismaPersona()
        {
            var a = PadronSimulado.Buscar("33456789");
            var b = PadronSimulado.Buscar("33.456.789");
            Assert.AreEqual(a.Nombre, b.Nombre);
            Assert.AreEqual(a.Apellido, b.Apellido);
            Assert.AreEqual(a.FechaNacimiento, b.FechaNacimiento);
            Assert.AreEqual(a.Sexo, b.Sexo);
        }

        // Cada tramo de la tabla da anos dentro de su rango, en los bordes y al medio.
        [TestMethod]
        public void CadaTramo_RespetaSuRangoDeAnios()
        {
            foreach (var t in PadronSimulado.Tramos)
            {
                foreach (var v in new[] { t.Desde, t.Desde + 1, (t.Desde + t.Hasta) / 2, t.Hasta - 1 })
                {
                    var anio = PadronSimulado.AnioNacimiento(v);
                    Assert.IsTrue(anio.HasValue, v.ToString());
                    Assert.IsTrue(anio >= t.AnioDesde && anio <= t.AnioHasta, $"{v} -> {anio}");
                }
            }
        }

        // Los anos crecen con el DNI (un DNI mas alto no puede ser de alguien mayor).
        [TestMethod]
        public void ElAnioNoDecreceConElDni()
        {
            int previo = 0;
            for (long v = 10000000; v < 60000000; v += 250000)
            {
                var anio = PadronSimulado.AnioNacimiento(v).Value;
                Assert.IsTrue(anio >= previo, $"{v} -> {anio} < {previo}");
                previo = anio;
            }
        }

        [TestMethod]
        public void SexoPorParidadYFallecidoSiTerminaEn00()
        {
            Assert.AreEqual("F", PadronSimulado.Buscar("33456788").Sexo);
            Assert.AreEqual("M", PadronSimulado.Buscar("33456789").Sexo);
            var fallecido = PadronSimulado.Buscar("33456700");
            Assert.IsTrue(fallecido.Encontrada);
            Assert.IsTrue(fallecido.Fallecido);
            Assert.AreEqual(ResultadoIdentidad.Fallecido, ServicioIdentidad.Consultar("33456700"));
        }

        [TestMethod]
        public void NingunaFechaGeneradaEnElFuturo()
        {
            foreach (var dni in new[] { "99999999", "70000000", "85432101", "9999999999", "100000001" })
            {
                var p = PadronSimulado.Buscar(dni);
                if (p.Encontrada) Assert.IsTrue(p.FechaNacimiento <= DateTime.Today, dni);
            }
        }

        // Los clientes de la semilla y de los datos de demo: 8 digitos y ano coherente
        // con su tramo (el DNI fijo devuelve la fecha real de la persona).
        [TestMethod]
        public void DnisFijos_SonDe8DigitosYCoherentes()
        {
            foreach (var dni in new[] { "31163703", "37843948", "20622679", "33704440", "13862498", "41319855" })
            {
                var p = PadronSimulado.Buscar(dni);
                Assert.IsTrue(p.Encontrada, dni);
                Assert.AreEqual(8, dni.Length);
                Assert.AreEqual(PadronSimulado.AnioNacimiento(long.Parse(dni)), p.FechaNacimiento.Year, dni);
            }
            var juan = PadronSimulado.Buscar("31163703");
            Assert.AreEqual("Juan", juan.Nombre);
            Assert.AreEqual(new DateTime(1991, 3, 15), juan.FechaNacimiento);
        }

        // Desacople: la BO consulta por la interfaz; si el servicio no responde es
        // "sin servicio", no "no encontrado".
        [TestMethod]
        public void ServicioQueFalla_EsSinServicio()
        {
            try
            {
                ServicioIdentidad.Configurar(new ServicioQueFalla());
                Assert.AreEqual(ResultadoIdentidad.SinServicio, ServicioIdentidad.Consultar("31163703", out var persona));
                Assert.IsNull(persona);

                ServicioIdentidad.Configurar(new ServicioFijo());
                Assert.AreEqual(ResultadoIdentidad.Verificada, ServicioIdentidad.Consultar("1", out persona));
                Assert.AreEqual("Prueba", persona.Nombre);
            }
            finally { ServicioIdentidad.Configurar(null); }
        }

        private sealed class ServicioQueFalla : IServicioIdentidad
        {
            public PersonaIdentidad ConsultarPersona(string dni) => throw new TimeoutException("sin respuesta");
        }

        private sealed class ServicioFijo : IServicioIdentidad
        {
            public PersonaIdentidad ConsultarPersona(string dni) =>
                new PersonaIdentidad { Encontrada = true, Dni = dni, Nombre = "Prueba" };
        }
    }
}
