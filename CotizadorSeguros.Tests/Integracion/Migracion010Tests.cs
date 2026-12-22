using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Script 010 sobre una base con el 009: deja la base como la crea el DDL, es
    // idempotente y la verificacion de integridad no da diferencias.
    [TestClass]
    public class Migracion010Tests
    {
        private static void CorrerScript010() => CorrerScript("010_incidencias_recuperacion.sql");

        internal static void CorrerScript(string archivo)
        {
            var script = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, archivo));
            foreach (var lote in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline))
                if (!string.IsNullOrWhiteSpace(lote) && !lote.Contains("USE CotizadorSeguros")) Sql(lote);
        }

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        // Deshace en la base de prueba lo que agregan el 011 y el 010, sellando como lo haria la app.
        private static void VolverAntesDel010()
        {
            VolverAntesDel011();
            Sql(@"DROP TABLE RecuperacionClave;
                  DELETE FROM Configuracion WHERE Clave = 'RECUPERACION_MINUTOS';
                  DROP TABLE IncidenciaHistorial;
                  DROP TABLE Incidencia;
                  DELETE FROM DigitoVerificador WHERE Tabla IN ('Incidencia', 'IncidenciaHistorial', 'RecuperacionClave');");
            Sql(@"DELETE fh FROM FamiliaHijo fh JOIN Componente c ON c.Id = fh.HijoId WHERE c.Codigo IN ('GESTIONAR_INCIDENCIAS', 'VER_REPORTES');
                  DELETE FROM Componente WHERE Codigo IN ('GESTIONAR_INCIDENCIAS', 'VER_REPORTES');");
            VerificadorIntegridad.RecalcularDVVSeguridad();
        }

        private static string FamiliasDe(string codigo) => (string)Sql($@"
            SELECT STRING_AGG(f.Nombre, ',') WITHIN GROUP (ORDER BY f.Nombre) FROM FamiliaHijo fh
            JOIN Componente f ON f.Id = fh.FamiliaId
            JOIN Componente p ON p.Id = fh.HijoId
            WHERE p.Codigo = '{codigo}'");

        [TestMethod]
        public void Script010_SobreUnaBaseAnterior_QuedaComoLaNuevaYSinDiferencias() => Ejecutar(() =>
        {
            VolverAntesDel010();

            CorrerScript010();
            CorrerScript010();   // idempotente
            CorrerScript("011_configuracion_dvh.sql");

            Assert.AreEqual(1, Contar("sys.tables WHERE name = 'Incidencia'"));
            Assert.AreEqual(1, Contar("sys.tables WHERE name = 'IncidenciaHistorial'"));
            Assert.AreEqual(1, Contar("DigitoVerificador WHERE Tabla = 'Incidencia' AND DVV = 'v2:'"));
            Assert.AreEqual(1, Contar("DigitoVerificador WHERE Tabla = 'RecuperacionClave' AND DVV = 'v2:'"));
            Assert.AreEqual("30", (string)Sql("SELECT Valor FROM Configuracion WHERE Clave = 'RECUPERACION_MINUTOS'"));
            Assert.AreEqual("Webmaster", FamiliasDe("GESTIONAR_INCIDENCIAS"));
            Assert.AreEqual("Administrador,Supervisor", FamiliasDe("VER_REPORTES"));
            Assert.AreEqual(0, Contar("sys.objects WHERE name LIKE 'tmp010%'"));
            Assert.AreEqual("", Diferencias());

            // Y la app la sigue usando: un reporte y su gestion con la patente del script.
            OperarComo("operador");
            new BO_Incidencia().Reportar("No anda", "Que ande", "-", null);
            OperarComo("webmaster");
            new BO_Incidencia().CambiarEstado((int)Sql("SELECT Id FROM Incidencia"), CotizadorSeguros.Entity.EstadoIncidencia.EnAnalisis, "Lo miro");
            Assert.AreEqual("", Diferencias());
        });

        // Las columnas de las tablas que crea el script son las del DDL (mismo DVH).
        [TestMethod]
        public void Script010_CreaLasMismasColumnasQueElDdl() => Ejecutar(() =>
        {
            const string columnas = @"SELECT STRING_AGG(CONCAT(TABLE_NAME, '.', COLUMN_NAME, ':', DATA_TYPE, ':', CHARACTER_MAXIMUM_LENGTH, ':', IS_NULLABLE), ',')
                                          WITHIN GROUP (ORDER BY TABLE_NAME, ORDINAL_POSITION)
                                      FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME IN ('Incidencia', 'IncidenciaHistorial', 'RecuperacionClave')";
            var ddl = (string)Sql(columnas);
            VolverAntesDel010();
            CorrerScript010();
            Assert.AreEqual(ddl, (string)Sql(columnas));
        });
    }
}
