using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    [TestClass]
    public class IntegridadTests
    {
        [TestMethod]
        public void BaseRecienSembrada_NoTieneDiferencias() => Ejecutar(() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar())));

        // H3: un TipoEndoso que no existe hacia fallar la lectura con ArgumentException:
        // la verificacion se cortaba, nadie podia entrar y el sitio no arrancaba.
        [TestMethod]
        public void H3_DatoQueNoSePuedeLeer_SeInformaComoNoVerificada() => Ejecutar(() =>
        {
            Sql("UPDATE PolizaVersion SET TipoEndoso = 'INEXISTENTE' WHERE Id = 1");

            var diferencias = VerificadorIntegridad.Verificar();

            Assert.IsTrue(diferencias.Any(d => d.Tabla.StartsWith("PolizaVersion") && d.Clase == ClaseDiferencia.NoVerificada));
            Assert.IsTrue(VerificadorIntegridad.Comprometido);
        });

        // El webmaster tiene que poder entrar para restaurar, y Recalcular no puede dar
        // por bueno lo que no se pudo leer.
        [TestMethod]
        public void H3_ConUnaTablaIlegible_SoloEntraElWebmasterYNoSeRecalcula() => Ejecutar(() =>
        {
            Sql("UPDATE PolizaVersion SET TipoEndoso = 'INEXISTENTE' WHERE Id = 1");
            VerificadorIntegridad.Verificar();

            OperarComo("supervisor");
            Assert.AreEqual(ResultadoRecalculo.SinPermiso, VerificadorIntegridad.RecalcularTodo());
            OperarComo("webmaster");
            Assert.AreEqual(ResultadoRecalculo.Error, VerificadorIntegridad.RecalcularTodo());
        });

        // Script 008: la base rechaza un TipoEndoso desconocido, y la lista del CHECK
        // es la del enum (si se agrega un tipo de endoso, este test avisa).
        [TestMethod]
        public void H3_Script008_RechazaTipoEndosoDesconocido() => Ejecutar(() =>
        {
            var script = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "008_check_tipo_endoso.sql"));
            for (var i = 0; i < 2; i++)   // idempotente
                foreach (var lote in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline))
                    if (!string.IsNullOrWhiteSpace(lote) && !lote.Contains("USE CotizadorSeguros")) Sql(lote);

            foreach (var tabla in new[] { "EndosoPoliza", "PolizaVersion" })
            {
                foreach (var tipo in Enum.GetNames(typeof(TipoEndoso)))
                    Sql($"UPDATE {tabla} SET TipoEndoso = '{tipo}' WHERE Id = 1");
                var ex = Assert.ThrowsException<System.Data.SqlClient.SqlException>(() =>
                    Sql($"UPDATE {tabla} SET TipoEndoso = 'INEXISTENTE' WHERE Id = 1"));
                Assert.AreEqual(547, ex.Number);
            }
        });
    }
}
