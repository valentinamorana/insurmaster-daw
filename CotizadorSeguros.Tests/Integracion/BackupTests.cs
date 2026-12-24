using System;
using System.IO;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Auditoria A-10: reglas de BO_Backup. Los backups son reales, pero siempre de la base
    // descartable y en una carpeta propia (constructor interno de BO_Backup).
    [TestClass]
    public class BackupTests
    {
        private static string BaseActual() => (string)Sql("SELECT DB_NAME()");

        private static void ConCarpeta(Action<BO_Backup, string> prueba)
        {
            var carpeta = Path.Combine(Path.GetTempPath(), BaseActual(), "backups_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(carpeta);
            SinHistorial();
            try { prueba(new BO_Backup(BaseActual(), carpeta), carpeta); }
            finally { Directory.Delete(carpeta, true); }
        }

        // El historial vive en msdb: no vuelve atras con el snapshot de cada escenario.
        private static void SinHistorial() =>
            Sql("DECLARE @b SYSNAME = DB_NAME(); EXEC msdb.dbo.sp_delete_database_backuphistory @database_name = @b");

        private static string[] Archivos(string carpeta) =>
            Directory.GetFiles(carpeta).Select(Path.GetFileName).OrderBy(a => a, StringComparer.Ordinal).ToArray();

        private static void Rechaza(string clave, Action accion, params object[] datos) =>
            Assert.AreEqual(Textos.T(clave, datos), Assert.ThrowsException<ExcepcionNegocio>(accion, clave).Message);

        // Un cambio hecho por SQL, sin pasar por la aplicacion: el DVH no coincide.
        private static void ComprometerIntegridad()
        {
            Sql("UPDATE Componente SET Nombre = 'Adulterado' WHERE Codigo = 'COTIZAR'");
            VerificadorIntegridad.Verificar();
            Assert.IsTrue(VerificadorIntegridad.Comprometido);
        }

        // ---- Backup manual ----

        [TestMethod]
        public void A10_ElBackupManualExigeWebmaster() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            foreach (var usuario in new[] { "admin", "supervisor", "operador" })
            {
                OperarComo(usuario);
                Rechaza("ERR_SOLO_WEBMASTER", () => bo.HacerBackupFull(carpeta));
                Rechaza("ERR_SOLO_WEBMASTER", () => bo.GuardarIntervaloLogin(5));
            }
            DesdeIp("10.0.0.1");
            Rechaza("ERR_SOLO_WEBMASTER", () => bo.HacerBackupFull(carpeta));
            Assert.AreEqual(0, Archivos(carpeta).Length);
            Assert.IsNull(bo.UltimoBackup());

            OperarComo("webmaster");
            var ruta = bo.HacerBackupFull(carpeta);
            Assert.IsTrue(new FileInfo(ruta).Length > 0);
            Assert.AreEqual(ruta, bo.Listar().Single().Ruta);
            Assert.AreEqual(1, Contar("EventoBitacora WHERE Modulo = 'Backup'"));
        }));

        // WEBMASTER agregado por SQL, sin un DVH valido: no habilita el backup.
        [TestMethod]
        public void A10_UnWebmasterPuestoPorSqlNoHaceBackups() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            Sql(@"INSERT INTO UsuarioComponente (UsuarioId, ComponenteId, DVH)
                  SELECT u.Id, c.Id, 'x' FROM Usuario u, Componente c WHERE u.NombreUsuario = 'operador' AND c.Codigo = 'WEBMASTER'");
            VersionSeguridad.Marcar();
            OperarComo("operador");
            Rechaza("ERR_SOLO_WEBMASTER", () => bo.HacerBackupFull(carpeta));
            Assert.AreEqual(0, Archivos(carpeta).Length);
        }));

        [TestMethod]
        public void A10_ElBackupManualValidaLaCarpeta() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            OperarComo("webmaster");
            Rechaza("ERR_BACKUP_DIRECTORIO", () => bo.HacerBackupFull("  "));
            Rechaza("ERR_BACKUP_RUTA_RELATIVA", () => bo.HacerBackupFull(carpeta + @"\..\otra"));
            Rechaza("ERR_BACKUP_SOLO_LOCAL", () => bo.HacerBackupFull(@"\\equipo\carpeta"));
            Rechaza("ERR_BACKUP_SOLO_LOCAL", () => bo.HacerBackupFull("//equipo/carpeta"));
            Rechaza("ERR_BACKUP_RUTA_LARGA", () => bo.HacerBackupFull(carpeta + @"\" + new string('a', 250)));
            Rechaza("ERR_BACKUP_FALLO", () => bo.HacerBackupFull(carpeta + @"\no_existe"), Textos.T("ERR_BACKUP_CARPETA"));
            Assert.AreEqual(0, Archivos(carpeta).Length);
        }));

        // ---- Integridad comprometida ----

        [TestMethod]
        public void A10_ConLaIntegridadComprometidaNoHayBackupAutomatico() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            ComprometerIntegridad();
            Assert.AreSame(ResultadoBackupLogin.SinAviso, bo.BackupAlIniciarSesion(esWebmaster: true));
            Assert.AreSame(ResultadoBackupLogin.SinAviso, bo.BackupAlIniciarSesion(esWebmaster: false));
            Assert.IsNull(BackupProgramado.Revisar(bo));
            Assert.AreEqual(0, Archivos(carpeta).Length);
            Assert.IsNull(bo.UltimoBackup());
        }));

        // El mismo caso con la base sana: los dos caminos si hacen el backup.
        [TestMethod]
        public void A10_ConLaBaseSana_ElProgramadoHaceElBackupYNoLoRepite() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            var ruta = BackupProgramado.Revisar(bo);
            Assert.IsNotNull(ruta);
            CollectionAssert.AreEqual(new[] { Path.GetFileName(ruta) }, Archivos(carpeta));
            Assert.IsNull(BackupProgramado.Revisar(bo), "todavia no pasaron 24 h");

            var ultimo = new DateTime(2026, 12, 1, 10, 0, 0);
            Assert.AreEqual(ultimo.AddHours(24), BO_Backup.ProximoBackupAutomatico(ultimo));
        }));

        // Otro proceso ya esta haciendo el backup automatico: este se saltea.
        [TestMethod]
        public void A10_SiOtroProcesoHaceElBackup_NoSeRepite() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            new DAL.DAL_Backup().ConLockExclusivo(BO_Backup.RecursoBackupAutomatico, () =>
            {
                Assert.AreEqual(Textos.T("BACKUP_MSG_AUTO_EN_CURSO"), bo.BackupAlIniciarSesion(esWebmaster: true).Texto);
                Assert.AreSame(ResultadoBackupLogin.SinAviso, bo.BackupAlIniciarSesion(esWebmaster: false));
                Assert.IsNull(BackupProgramado.Revisar(bo));
            });
            Assert.AreEqual(0, Archivos(carpeta).Length);
        }));

        [TestMethod]
        public void A10_HaceCuantoSeHizoElBackup() => Ejecutar(() =>
        {
            Assert.AreEqual(Textos.T("BACKUP_HACE_MENOS_MINUTO"), BO_Backup.HaceCuanto(DateTime.Now));
            Assert.AreEqual(Textos.T("BACKUP_HACE_MINUTOS", 5), BO_Backup.HaceCuanto(DateTime.Now.AddMinutes(-5.5)));
            Assert.AreEqual(Textos.T("BACKUP_HACE_HORAS", 3), BO_Backup.HaceCuanto(DateTime.Now.AddHours(-3.5)));
            Assert.AreEqual(Textos.T("BACKUP_HACE_DIAS", 2), BO_Backup.HaceCuanto(DateTime.Now.AddDays(-2.5)));
        });

        // ---- Rotacion ----

        [TestMethod]
        public void A10_LosAutomaticosRotanEnSieteArchivos()
        {
            var lunes = new DateTime(2026, 12, 21);
            CollectionAssert.AreEqual(
                new[] { "auto_lunes.bak", "auto_martes.bak", "auto_miercoles.bak", "auto_jueves.bak",
                        "auto_viernes.bak", "auto_sabado.bak", "auto_domingo.bak" },
                Enumerable.Range(0, 7).Select(d => BO_Backup.NombreArchivoAutomatico(lunes.AddDays(d))).ToArray());
            Assert.AreEqual(7, Enumerable.Range(0, 365)
                .Select(d => BO_Backup.NombreArchivoAutomatico(lunes.AddDays(d))).Distinct().Count());
        }

        // El segundo automatico del dia pisa el archivo del primero; los manuales no rotan.
        [TestMethod]
        public void A10_ElAutomaticoPisaElArchivoDelDia_YLosManualesSeAcumulan() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            // Cerca de medianoche el archivo cambia en el medio: espera a que empiece el dia.
            if (DateTime.Now.TimeOfDay > new TimeSpan(23, 58, 0)) System.Threading.Thread.Sleep(125000);
            Assert.AreEqual(TipoAvisoBackup.Realizado, bo.BackupAlIniciarSesion(esWebmaster: true).Tipo);
            var primero = bo.UltimoBackup();

            // Como si hubieran pasado dos horas (solo el historial de esta base descartable).
            Sql("UPDATE msdb.dbo.backupset SET backup_finish_date = DATEADD(HOUR, -2, backup_finish_date) WHERE database_name = DB_NAME()");
            Assert.AreEqual(TipoAvisoBackup.Realizado, bo.BackupAlIniciarSesion(esWebmaster: false).Tipo);
            CollectionAssert.AreEqual(new[] { BO_Backup.NombreArchivoAutomatico(DateTime.Now) }, Archivos(carpeta));
            Assert.AreEqual(1, bo.Listar().Count, "un archivo pisado figura una sola vez");
            Assert.IsTrue(bo.UltimoBackup() >= primero);

            OperarComo("webmaster");
            bo.HacerBackupFull(carpeta);
            bo.HacerBackupFull(carpeta);
            Assert.AreEqual(3, Archivos(carpeta).Length);
            Assert.AreEqual(2, Archivos(carpeta).Count(a => a.StartsWith("manual_")));
        }));

        // ---- Intervalo del backup al iniciar sesion ----

        [TestMethod]
        public void A10_ConElIntervaloEnCero_ComoMuchoUnBackupPorMinuto() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            OperarComo("webmaster");
            bo.GuardarIntervaloLogin(0);
            Assert.AreEqual(0, bo.IntervaloLoginMinutos());
            Assert.IsTrue(bo.TocaBackupDeLogin(null), "sin backups");
            Assert.IsFalse(bo.TocaBackupDeLogin(DateTime.Now.AddSeconds(-30)), "menos de un minuto");
            Assert.IsTrue(bo.TocaBackupDeLogin(DateTime.Now.AddSeconds(-61)), "mas de un minuto");

            // De punta a punta: el segundo login seguido no hace otro backup.
            var primero = bo.BackupAlIniciarSesion(esWebmaster: true);
            Assert.AreEqual(TipoAvisoBackup.Realizado, primero.Tipo);
            StringAssert.Contains(primero.Texto, carpeta);
            Sql("UPDATE msdb.dbo.backupset SET backup_finish_date = GETDATE() WHERE database_name = DB_NAME()");
            var segundo = bo.BackupAlIniciarSesion(esWebmaster: true);
            Assert.AreEqual(TipoAvisoBackup.Salteado, segundo.Tipo, segundo.Texto);
            Assert.AreSame(ResultadoBackupLogin.SinAviso, bo.BackupAlIniciarSesion(esWebmaster: false));
        }));

        [TestMethod]
        public void A10_ElIntervaloSeValidaYSinDatoEsDeUnaHora() => Ejecutar(() => ConCarpeta((bo, carpeta) =>
        {
            OperarComo("webmaster");
            foreach (var minutos in new[] { -1, BO_Backup.IntervaloLoginMaximo + 1 })
                Rechaza("ERR_BACKUP_INTERVALO", () => bo.GuardarIntervaloLogin(minutos), BO_Backup.IntervaloLoginMaximo);

            bo.GuardarIntervaloLogin(5);
            Assert.IsFalse(bo.TocaBackupDeLogin(DateTime.Now.AddMinutes(-4)));
            Assert.IsTrue(bo.TocaBackupDeLogin(DateTime.Now.AddMinutes(-6)));

            FijarConfiguracion(BO_Backup.ClaveIntervaloLogin, "nada");
            Assert.AreEqual(BO_Backup.IntervaloLoginPorDefecto, bo.IntervaloLoginMinutos());
        }));

        // Un backup que falla no corta el ingreso, y solo el webmaster ve el motivo.
        [TestMethod]
        public void A10_SiElBackupDelLoginFalla_SoloElWebmasterVeElMotivo() => Ejecutar(() =>
        {
            SinHistorial();
            var bo = new BO_Backup(BaseActual(), Path.Combine(Path.GetTempPath(), BaseActual(), "no_existe"));
            var webmaster = bo.BackupAlIniciarSesion(esWebmaster: true);
            Assert.AreEqual(TipoAvisoBackup.Error, webmaster.Tipo);
            StringAssert.Contains(webmaster.Texto, Textos.T("ERR_BACKUP_CARPETA"));
            var usuario = bo.BackupAlIniciarSesion(esWebmaster: false);
            Assert.AreEqual(TipoAvisoBackup.Error, usuario.Tipo);
            Assert.AreEqual(Textos.T("BACKUP_MSG_AUTO_ERROR_USUARIO"), usuario.Texto);
        });
    }
}
