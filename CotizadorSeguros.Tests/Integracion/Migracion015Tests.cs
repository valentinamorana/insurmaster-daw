using System.Linq;
using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Script 015 (M-04) sobre una base con el 014.
    [TestClass]
    public class Migracion015Tests
    {
        private const string Script = "015_cuotas.sql";
        private const string Esquema = @"SELECT CONCAT(
            (SELECT STRING_AGG(CONCAT(CAST(COLUMN_NAME AS NVARCHAR(MAX)), ':', DATA_TYPE, ':', CHARACTER_MAXIMUM_LENGTH, ':', NUMERIC_PRECISION, ':', IS_NULLABLE), ',')
                WITHIN GROUP (ORDER BY ORDINAL_POSITION) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Cuota'), '|',
            (SELECT STRING_AGG(CONCAT(CAST(name AS NVARCHAR(MAX)), '=', definition), ',') WITHIN GROUP (ORDER BY name)
                FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID('Cuota')), '|',
            (SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY name) FROM sys.indexes WHERE object_id = OBJECT_ID('Cuota')))";

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        [TestMethod]
        public void Script015_QuedaComoElDdl_YNoTocaLasPolizasQueExisten() => Ejecutar(() =>
        {
            var esquema = (string)Sql(Esquema);
            Sql(@"DROP TABLE Cuota; DELETE FROM DigitoVerificador WHERE Tabla = 'Cuota';
                  DELETE fh FROM FamiliaHijo fh JOIN Componente c ON c.Id = fh.HijoId WHERE c.Codigo = 'REGISTRAR_PAGO';
                  DELETE FROM Componente WHERE Codigo = 'REGISTRAR_PAGO';");
            VerificadorIntegridad.RecalcularDVVSeguridad();

            Migracion010Tests.CorrerScript(Script);
            Migracion010Tests.CorrerScript(Script);   // idempotente
            Assert.AreEqual(esquema, (string)Sql(Esquema));
            Assert.AreEqual(0, Contar("Cuota"));
            Assert.AreEqual(3, Contar("FamiliaHijo fh JOIN Componente c ON c.Id = fh.HijoId WHERE c.Codigo = 'REGISTRAR_PAGO'"));
            Assert.AreEqual(0, Contar("sys.objects WHERE name LIKE 'tmp015%'"));
            Assert.AreEqual(0, new BO_Cuota().ControlarMora());
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void Script015_SiCuotaSeBorroPorFuera_NoLaRecrea() => Ejecutar(() =>
        {
            Sql("DROP TABLE Cuota");
            Assert.ThrowsException<System.Data.SqlClient.SqlException>(() => Migracion010Tests.CorrerScript(Script));
            Assert.AreEqual(0, Contar("sys.tables WHERE name = 'Cuota'"));
        });
    }
}
