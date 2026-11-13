using System.Collections.Generic;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace CotizadorSeguros.Tests
{
    [TestClass]
    public class MapaZonasTests
    {
        [TestMethod]
        public void ConstruirCarga_UneMultiplicadoresYConteos()
        {
            var factores = new[] { new FactorRiesgo { Clave = "CABA", Multiplicador = 1.3m } };
            var conteos = new Dictionary<string, int> { { "caba", 5 }, { "GBA", 2 }, { "(sin asignar)", 9 } };

            var json = JObject.Parse(MapaZonas.ConstruirCarga(factores, conteos));
            var zonas = (JObject)json["zonas"];

            Assert.AreEqual(1.3m, (decimal)zonas["CABA"]["multiplicador"]);
            Assert.AreEqual(5, (int)zonas["CABA"]["clientes"]);
            Assert.IsTrue((bool)zonas["CABA"]["tienePoligono"]);
            Assert.AreEqual(JTokenType.Null, zonas["GBA"]["multiplicador"].Type);
            Assert.IsNull(zonas["(sin asignar)"], "Los clientes sin zona no van al mapa");
            Assert.IsNotNull(json["geojson"]);
        }

        [TestMethod]
        public void ConstruirCarga_EscapaHtmlParaNoCerrarElScript()
        {
            var factores = new[] { new FactorRiesgo { Clave = "</script><script>alert(1)</script>", Multiplicador = 1m } };

            var json = MapaZonas.ConstruirCarga(factores, null);

            // Las claves se pasan a mayusculas: se busca sin distinguir mayusculas.
            Assert.IsTrue(json.IndexOf("</script", System.StringComparison.OrdinalIgnoreCase) < 0, json);
            Assert.IsFalse(json.Contains("<"), json);
        }
    }
}
