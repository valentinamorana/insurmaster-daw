using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Configuracion guarda parametros de seguridad: tiene DVH y DVV (script 011) y se
    // sella sola en una base o un backup anterior, sin tapar una adulteracion.
    [TestClass]
    public class ConfiguracionIntegridadTests
    {
        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        private static bool DiferenciaEnConfiguracion() =>
            VerificadorIntegridad.Verificar().Any(d => d.Tabla == DAL_Configuracion.Tabla);

        private static string Columnas() => (string)Sql(@"
            SELECT STRING_AGG(CONCAT(COLUMN_NAME, ':', DATA_TYPE, ':', IS_NULLABLE), ',') WITHIN GROUP (ORDER BY ORDINAL_POSITION)
            FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Configuracion'");

        // Una base anterior con valores cargados por el webmaster (fecha, usuario y tilde).
        private static void BaseAnteriorConValores()
        {
            VolverAntesDel011();
            Sql(@"UPDATE Configuracion SET Valor = N'15', FechaModificacion = SYSDATETIME(), ModificadoPor = 1
                  WHERE Clave = 'SESION_MINUTOS';
                  INSERT INTO Configuracion (Clave, Valor, FechaModificacion) VALUES (N'PRUEBA_TILDE', N'contraseña', SYSDATETIME());");
        }

        [TestMethod]
        public void Configuracion_EstaProtegidaYSinDiferenciasEnUnaBaseNueva() => Ejecutar(() =>
        {
            Assert.IsTrue(DigitoVerificadorFila.TablasSelladas.Contains("Configuracion"));
            Assert.AreEqual(0, Contar("Configuracion WHERE DVH IS NULL"));
            StringAssert.StartsWith((string)Sql("SELECT DVV FROM DigitoVerificador WHERE Tabla = 'Configuracion'"), "v2:");
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void Guardar_SellaLaFilaYElDvv_EnAltaYEnModificacion() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            BO_Configuracion.Guardar(new System.Collections.Generic.Dictionary<string, string>
            {
                { BO_Configuracion.ClaveSesionMinutos, "45" }
            });
            FijarConfiguracion("CLAVE_NUEVA_DE_PRUEBA", "1");
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void UnCambioPorSql_SeDetecta() => Ejecutar(() =>
        {
            FijarConfiguracion("LOGIN_INTENTOS_BLOQUEO", "3");
            Assert.AreEqual("", Diferencias());
            Sql("UPDATE Configuracion SET Valor = '10' WHERE Clave = 'LOGIN_INTENTOS_BLOQUEO'");
            Assert.IsTrue(DiferenciaEnConfiguracion());
        });

        [TestMethod]
        public void UnaFilaBorradaPorSql_SeDetecta() => Ejecutar(() =>
        {
            FijarConfiguracion("SESION_MINUTOS", "20");
            FijarConfiguracion("LOGIN_INTENTOS_BLOQUEO", "3");
            Sql("DELETE FROM Configuracion WHERE Clave = 'SESION_MINUTOS'");
            Assert.IsTrue(DiferenciaEnConfiguracion());
        });

        [TestMethod]
        public void Script011_SobreUnaBaseAnterior_SellaSinDiferencias_YEsIdempotente() => Ejecutar(() =>
        {
            var columnasDdl = Columnas();
            BaseAnteriorConValores();

            Migracion010Tests.CorrerScript("011_configuracion_dvh.sql");
            var dvv = (string)Sql("SELECT DVV FROM DigitoVerificador WHERE Tabla = 'Configuracion'");
            Migracion010Tests.CorrerScript("011_configuracion_dvh.sql");

            Assert.AreEqual(columnasDdl, Columnas(), "mismas columnas que el DDL");
            Assert.AreEqual(dvv, (string)Sql("SELECT DVV FROM DigitoVerificador WHERE Tabla = 'Configuracion'"));
            Assert.AreEqual(0, Contar("sys.objects WHERE name LIKE 'tmp011%'"));
            // El DVH que calculo el SQL es el mismo que calcula la app.
            Assert.AreEqual("", Diferencias());
            FijarConfiguracion("SESION_MINUTOS", "30");
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void Script011_SinDvhPeroConDvv_NoSellaNada() => Ejecutar(() =>
        {
            VolverAntesDel011();
            Sql("INSERT INTO DigitoVerificador (Tabla, DVV) VALUES ('Configuracion', 'v2:abc')");
            try { Migracion010Tests.CorrerScript("011_configuracion_dvh.sql"); }
            catch (System.Data.SqlClient.SqlException) { }   // el script se detiene con error
            Assert.IsNull(Sql("SELECT COL_LENGTH('Configuracion', 'DVH')") as short?);
        });

        // Restore de un backup anterior al 011: la app la sella al arrancar (o al
        // terminar el restore) y lo deja en la bitacora.
        [TestMethod]
        public void AsegurarTabla_BackupSinDvh_LaSellaYLoRegistra() => Ejecutar(() =>
        {
            BaseAnteriorConValores();

            var resultado = new DAL_Configuracion().AsegurarTabla();
            DatosSemilla.RegistrarConfiguracionAsegurada(resultado, "Restore");

            Assert.AreEqual(DAL_Configuracion.ResultadoAsegurar.Sellada, resultado);
            Assert.AreEqual("", Diferencias());
            OperarComo("webmaster");
            Assert.IsTrue(BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Integridad" }).Eventos
                .Any(e => e.Descripcion.Contains("Configuracion sin DVH")));
            Assert.AreEqual(DAL_Configuracion.ResultadoAsegurar.SinCambios, new DAL_Configuracion().AsegurarTabla());
        });

        // Backup anterior a la tabla: se crea sellada, vacia, y las escrituras siguientes
        // quedan selladas.
        [TestMethod]
        public void AsegurarTabla_BackupSinLaTabla_LaCreaSellada() => Ejecutar(() =>
        {
            var columnasDdl = Columnas();
            Sql("DROP TABLE Configuracion; DELETE FROM DigitoVerificador WHERE Tabla = 'Configuracion'");

            Assert.AreEqual(DAL_Configuracion.ResultadoAsegurar.Creada, new DAL_Configuracion().AsegurarTabla());

            Assert.AreEqual(columnasDdl, Columnas());
            Assert.AreEqual("v2:", (string)Sql("SELECT DVV FROM DigitoVerificador WHERE Tabla = 'Configuracion'"));
            FijarConfiguracion("SESION_MINUTOS", "20");
            FijarConfiguracion("DvvTablasVacias", "1");
            Assert.AreEqual("", Diferencias());
        });

        // Si le sacaron las columnas a una tabla ya sellada, no se re-sella: taparia el cambio.
        [TestMethod]
        public void AsegurarTabla_SinColumnasPeroConDvv_NoLaSella() => Ejecutar(() =>
        {
            var dvv = (string)Sql("SELECT DVV FROM DigitoVerificador WHERE Tabla = 'Configuracion'");
            Sql("ALTER TABLE Configuracion DROP CONSTRAINT UQ_Configuracion_Id; ALTER TABLE Configuracion DROP COLUMN Id, DVH;");

            Assert.AreEqual(DAL_Configuracion.ResultadoAsegurar.Inconsistente, new DAL_Configuracion().AsegurarTabla());
            Assert.AreEqual(dvv, (string)Sql("SELECT DVV FROM DigitoVerificador WHERE Tabla = 'Configuracion'"));
            Assert.IsTrue(DiferenciaEnConfiguracion());
        });

        // Un texto de fabrica corregido llega a una base existente, sellado; uno editado
        // desde el ABM no se toca.
        [TestMethod]
        public void TextoDeFabricaAnterior_SeActualizaAlArrancar_YNoPisaUnoEditado() => Ejecutar(() =>
        {
            var anterior = TraduccionesSemilla.TextosAnteriores.First(a => a.Clave == "ERR_LOGIN_FALLIDO" && a.CodigoIdioma == "es");
            var dal = new DAL_Traduccion();
            var es = (int)Sql("SELECT Id FROM Idioma WHERE Codigo = 'es'");
            var en = (int)Sql("SELECT Id FROM Idioma WHERE Codigo = 'en'");
            var filaEs = dal.Obtener(es, "ERR_LOGIN_FALLIDO");
            filaEs.Texto = anterior.Texto;
            dal.Modificar(filaEs);
            var filaEn = dal.Obtener(en, "ERR_LOGIN_FALLIDO");
            filaEn.Texto = "Texto editado por el administrador";
            dal.Modificar(filaEn);

            DatosSemilla.Inicializar();

            Assert.AreEqual(TraduccionesSemilla.TextoDeFabrica("ERR_LOGIN_FALLIDO", "es"), dal.Obtener(es, "ERR_LOGIN_FALLIDO").Texto);
            Assert.AreEqual("Texto editado por el administrador", dal.Obtener(en, "ERR_LOGIN_FALLIDO").Texto);
            Assert.AreEqual("", Diferencias());
        });
    }
}
