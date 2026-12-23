using System;
using System.IO;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // El restore rechaza un backup de un esquema anterior al que necesita la aplicacion.
    [TestClass]
    public class RestoreEsquemaTests
    {
        [TestMethod]
        public void Restore_RechazaUnEsquemaAnteriorODesconocido()
        {
            var actual = int.Parse(DAL_Backup.EsquemaActual);
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_Restore.ExigirEsquemaCompatible("013"));
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_Restore.ExigirEsquemaCompatible((actual - 1).ToString("000")));
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_Restore.ExigirEsquemaCompatible(null));
            BO_Restore.ExigirEsquemaCompatible(DAL_Backup.EsquemaActual);
            BO_Restore.ExigirEsquemaCompatible((actual + 1).ToString("000"));
        }

        // Si un script nuevo agrega una tabla y no se cambia EsquemaActual, el restore
        // aceptaria backups que no la tienen. Los scripts que no crean tablas no cambian
        // el esquema que el restore exige: el 017 (CHECKs de Poliza y Cotizacion) y el
        // 018 (Usuario.DebeCambiarClave) los repite la app despues de cada restore
        // (DAL_Poliza.AsegurarChecks, DAL_Usuario.AsegurarColumnaCambioClave).
        private static readonly string[] ScriptsSinTablas = { "017_checks_poliza.sql", "018_cambio_clave_obligatorio.sql" };

        [TestMethod]
        public void Restore_ElEsquemaActualEsElUltimoScript()
        {
            var scripts = Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "0??_*.sql");
            Array.Sort(scripts, StringComparer.Ordinal);
            foreach (var sinTablas in ScriptsSinTablas)
                Assert.IsFalse(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, sinTablas))
                    .IndexOf("CREATE TABLE", StringComparison.OrdinalIgnoreCase) >= 0, sinTablas);
            var conTablas = scripts.Where(s => !ScriptsSinTablas.Contains(Path.GetFileName(s))).ToArray();
            StringAssert.StartsWith(Path.GetFileName(conTablas[conTablas.Length - 1]), DAL_Backup.EsquemaActual);
        }

        [TestMethod]
        public void Restore_LeeLaVersionDelEsquemaDelArchivo() => Ejecutar(() =>
        {
            var baseDatos = (string)Sql("SELECT DB_NAME()");
            var archivo = Path.Combine(Path.GetTempPath(), baseDatos, "esquema.bak");
            string Leer() => new DAL_Restore().EsquemaDelBackup(archivo);
            void Full() => new DAL_Backup().EjecutarBackupFull(archivo, baseDatos);
            // Sin la descripcion (job que no se volvio a crear): decide la fecha.
            void SinDescripcion() => Sql($"BACKUP DATABASE [{baseDatos}] TO DISK = N'{archivo}' WITH COPY_ONLY, INIT");
            try
            {
                Full();
                Assert.AreEqual(DAL_Backup.EsquemaActual, Leer());
                SinDescripcion();
                Assert.AreEqual(DAL_Backup.EsquemaActual, Leer());

                Sql("DROP TABLE " + DAL_Backup.TablaEsquemaActual);
                Full();
                Assert.ThrowsException<ExcepcionNegocio>(() => BO_Restore.ExigirEsquemaCompatible(Leer()));
                SinDescripcion();
                Assert.IsNull(Leer());
                System.Threading.Thread.Sleep(1100);   // la fecha del backup no tiene fracciones
                Sql($"CREATE TABLE {DAL_Backup.TablaEsquemaActual} (Id INT)");
                Assert.ThrowsException<ExcepcionNegocio>(() => BO_Restore.ExigirEsquemaCompatible(Leer()));
            }
            finally { File.Delete(archivo); }
        });
    }
}
