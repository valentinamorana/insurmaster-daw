using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Script 014 (M-01) sobre una base con el 013, y el restore de backups anteriores.
    [TestClass]
    public class Migracion014Tests
    {
        private const string Script = "014_siniestros.sql";

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        // Deja la base como antes del 014: la columna en Cliente (con el valor que hoy se
        // calcula), sellada con la formula anterior, y sin tablas ni patentes de siniestros.
        private static void VolverAntesDel014()
        {
            // Las funciones de hash son las del propio script.
            var script = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Script));
            foreach (var lote in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline).Where(l => l.Contains("CREATE OR ALTER FUNCTION dbo.tmp014_"))) Sql(lote);

            Sql("ALTER TABLE Cliente ADD CantidadSiniestros INT NOT NULL CONSTRAINT DF_Cliente_CantidadSiniestros DEFAULT 0 CONSTRAINT CK_Cliente_CantidadSiniestros CHECK (CantidadSiniestros >= 0)");
            Sql("UPDATE c SET CantidadSiniestros = (SELECT COUNT(*) FROM Siniestro s WHERE s.ClienteId = c.Id AND s.Estado = 'Aprobado') FROM Cliente c");
            SellarClienteViejo();
            Sql(@"DROP TABLE SiniestroHistorial; DROP TABLE Siniestro;
                  DELETE FROM DigitoVerificador WHERE Tabla IN ('Siniestro', 'SiniestroHistorial');
                  DELETE fh FROM FamiliaHijo fh JOIN Componente c ON c.Id = fh.HijoId WHERE c.Codigo IN ('DENUNCIAR_SINIESTRO', 'RESOLVER_SINIESTRO');
                  DELETE FROM Componente WHERE Codigo IN ('DENUNCIAR_SINIESTRO', 'RESOLVER_SINIESTRO');");
            VerificadorIntegridad.RecalcularDVVSeguridad();
        }

        private static void SellarClienteViejo() => Sql(@"
            UPDATE Cliente SET DVH = dbo.tmp014_Sha(CONCAT(Id, N'|', dbo.tmp014_Desc(Dni), N'|', dbo.tmp014_Desc(Nombre), N'|', dbo.tmp014_Desc(Apellido), N'|',
                CONVERT(CHAR(8), FechaNacimiento, 112), N'|', dbo.tmp014_Bit(AntecedentesNegativos), N'|', CantidadSiniestros, N'|', dbo.tmp014_Bit(Activo), N'|',
                dbo.tmp014_Desc(Email), N'|', dbo.tmp014_Desc(Telefono), N'|', dbo.tmp014_Desc(Direccion), N'|', dbo.tmp014_Desc(CodigoPostal), N'|',
                dbo.tmp014_Bit(Validado), N'|', dbo.tmp014_Bit(RequiereAprobacionEspecial), N'|'));
            UPDATE DigitoVerificador SET DVV = dbo.tmp014_Sha((SELECT STRING_AGG(CAST(DVH AS NVARCHAR(MAX)), N'') WITHIN GROUP (ORDER BY Id) FROM Cliente)) WHERE Tabla = 'Cliente';");

        private const string Columnas = @"SELECT STRING_AGG(CONCAT(CAST(TABLE_NAME AS NVARCHAR(MAX)), '.', COLUMN_NAME, ':', DATA_TYPE, ':', CHARACTER_MAXIMUM_LENGTH, ':', NUMERIC_PRECISION, ':', IS_NULLABLE), ',')
                WITHIN GROUP (ORDER BY TABLE_NAME, ORDINAL_POSITION)
            FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME IN ('Siniestro', 'SiniestroHistorial', 'Cliente', 'VW_ClienteCompleto')";
        private const string Restricciones = @"SELECT STRING_AGG(CONCAT(name, '=', definition), ',') WITHIN GROUP (ORDER BY name)
            FROM sys.check_constraints WHERE parent_object_id IN (OBJECT_ID('Siniestro'), OBJECT_ID('SiniestroHistorial'), OBJECT_ID('Cliente'))";

        [TestMethod]
        public void Script014_MigraLaCantidadAHistoricos_YQuedaComoElDdl() => Ejecutar(() =>
        {
            var columnas = (string)Sql(Columnas);
            var restricciones = (string)Sql(Restricciones);
            VolverAntesDel014();
            Sql("UPDATE Cliente SET CantidadSiniestros = 3 WHERE DniHash = dbo.fn_HashDni(N'31163703')");
            SellarClienteViejo();

            Migracion010Tests.CorrerScript(Script);
            Assert.AreEqual(4, Contar("Siniestro WHERE EsHistorico = 1 AND Estado = 'Aprobado' AND PolizaId IS NULL"));
            Migracion010Tests.CorrerScript(Script);   // idempotente
            Assert.AreEqual(4, Contar("Siniestro"));
            Assert.AreEqual(4, Contar("SiniestroHistorial"));

            Assert.AreEqual(columnas, (string)Sql(Columnas));
            Assert.AreEqual(restricciones, (string)Sql(Restricciones));
            Assert.AreEqual(0, Contar("sys.objects WHERE name LIKE 'tmp014%'"));
            Assert.AreEqual("", Diferencias());
            Assert.AreEqual(3, new BO_Cliente().ObtenerPorDni("31163703").CantidadSiniestros);
            Assert.AreEqual(1, new BO_Cliente().ObtenerPorDni("37843948").CantidadSiniestros);

            // La demo agrega el rechazado y la app sigue con las patentes del script.
            DatosDemoHistoricos.AsegurarSiniestroRechazado();
            OperarComo("supervisor");
            Assert.AreEqual(1, new BO_Siniestro().Listar(new FiltroSiniestro { Estado = EstadoSiniestro.Rechazado }).Count);
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void Script014_ConClienteAdulterado_NoCambiaNada() => Ejecutar(() =>
        {
            VolverAntesDel014();
            Sql("UPDATE Cliente SET CantidadSiniestros = 9 WHERE DniHash = dbo.fn_HashDni(N'31163703')");   // sin sellar

            Assert.ThrowsException<System.Data.SqlClient.SqlException>(() => Migracion010Tests.CorrerScript(Script));
            Assert.AreEqual(1, Contar("sys.columns WHERE object_id = OBJECT_ID('Cliente') AND name = 'CantidadSiniestros'"));
            Assert.AreEqual(0, Contar("sys.tables WHERE name = 'Siniestro'"));
            Assert.AreEqual(9, (int)Sql("SELECT MAX(CantidadSiniestros) FROM Cliente"));
        });

        // ---- Restore ----

        [TestMethod]
        public void Restore_RechazaUnEsquemaAnteriorODesconocido()
        {
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_Restore.ExigirEsquemaCompatible("013"));
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_Restore.ExigirEsquemaCompatible(null));
            BO_Restore.ExigirEsquemaCompatible("014");
            BO_Restore.ExigirEsquemaCompatible("015");
        }

        [TestMethod]
        public void Restore_LeeLaVersionDelEsquemaDelArchivo() => Ejecutar(() =>
        {
            var baseDatos = (string)Sql("SELECT DB_NAME()");
            var archivo = Path.Combine(Path.GetTempPath(), baseDatos, "esquema.bak");
            try
            {
                new DAL_Backup().EjecutarBackupFull(archivo, baseDatos);
                Assert.AreEqual("014", new DAL_Restore().EsquemaDelBackup(archivo));

                // Sin la descripcion (job que no se volvio a crear): decide la fecha.
                Sql($"BACKUP DATABASE [{baseDatos}] TO DISK = N'{archivo}' WITH COPY_ONLY, INIT");
                Assert.AreEqual("014", new DAL_Restore().EsquemaDelBackup(archivo));

                VolverAntesDel014();
                new DAL_Backup().EjecutarBackupFull(archivo, baseDatos);
                Assert.AreEqual("013", new DAL_Restore().EsquemaDelBackup(archivo));

                Sql($"BACKUP DATABASE [{baseDatos}] TO DISK = N'{archivo}' WITH COPY_ONLY, INIT");
                Assert.IsNull(new DAL_Restore().EsquemaDelBackup(archivo));
                System.Threading.Thread.Sleep(1100);   // la fecha del backup no tiene fracciones
                Migracion010Tests.CorrerScript(Script);
                Assert.AreEqual("013", new DAL_Restore().EsquemaDelBackup(archivo));
            }
            finally { File.Delete(archivo); }
        });
    }
}
