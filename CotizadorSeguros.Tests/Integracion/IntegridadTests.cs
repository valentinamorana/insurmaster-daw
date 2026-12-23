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

        // Desde la auditoria A-18 el DDL trae el CHECK de TipoEndoso. Las pruebas de H3 lo
        // quitan, como en una base existente sin el 008 o con el CHECK borrado por SQL: la
        // verificacion tiene que aguantar igual un valor que no se puede leer.
        private static void SinCheckDeTipoEndoso() =>
            Sql("ALTER TABLE PolizaVersion DROP CONSTRAINT CK_PolizaVersion_TipoEndoso");

        // H3: un TipoEndoso que no existe hacia fallar la lectura con ArgumentException:
        // la verificacion se cortaba, nadie podia entrar y el sitio no arrancaba.
        [TestMethod]
        public void H3_DatoQueNoSePuedeLeer_SeInformaComoNoVerificada() => Ejecutar(() =>
        {
            SinCheckDeTipoEndoso();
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
            SinCheckDeTipoEndoso();
            Sql("UPDATE PolizaVersion SET TipoEndoso = 'INEXISTENTE' WHERE Id = 1");
            VerificadorIntegridad.Verificar();

            OperarComo("supervisor");
            Assert.AreEqual(ResultadoRecalculo.SinPermiso, VerificadorIntegridad.RecalcularTodo());
            OperarComo("webmaster");
            Assert.AreEqual(ResultadoRecalculo.Error, VerificadorIntegridad.RecalcularTodo());
        });

        // Script 008: la base rechaza un TipoEndoso desconocido, y la lista del CHECK
        // es la del enum (si se agrega un tipo de endoso, este test avisa). El DDL ya
        // trae el CHECK (auditoria A-18): correr el 008 encima no cambia nada.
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

        // ---- H5: DVV faltante ----

        // Las 21 tablas originales, las 3 del script 009 (IntentoLogin, BloqueoIp, ChatbotRespuesta),
        // las 3 del 010 (Incidencia, IncidenciaHistorial, RecuperacionClave), Configuracion (011)
        // SesionActiva (012), UsuarioDobleFactor y CodigoRecuperacion (013), Siniestro y
        // SiniestroHistorial (014) y Cuota (015).
        private const int TablasProtegidas = 35;

        [TestMethod]
        public void TablasProtegidas_SonLasSelladasMasLasDeDvhPropio() =>
            Assert.AreEqual(TablasProtegidas,
                CotizadorSeguros.DAL.DigitoVerificadorFila.TablasSelladas.Count + CotizadorSeguros.DAL.DigitoVerificadorFila.TablasDvhPropio.Count);

        private static bool FaltaDvv(string tabla) =>
            VerificadorIntegridad.Verificar().Any(d => d.Tabla == tabla && d.Clase == ClaseDiferencia.DvvFaltante);

        [TestMethod]
        public void H5_BaseNueva_TieneDvvEnTodasLasTablasProtegidas() => Ejecutar(() =>
        {
            Assert.AreEqual(0, Contar("CotizacionDescuento"), "El caso que se prueba es una tabla sin filas");
            Assert.AreEqual(TablasProtegidas, Contar("DigitoVerificador"));
        });

        // Vaciar la bitacora y borrar su DVV no se detectaba, y el evento siguiente
        // creaba un DVV nuevo. Tampoco lo tapa reiniciar la aplicacion.
        [TestMethod]
        public void H5_BitacoraVaciadaConSuDvv_SeDetectaYNoSeTapa() => Ejecutar(() =>
        {
            Sql("DELETE EventoBitacora; DELETE DigitoVerificador WHERE Tabla = 'EventoBitacora'");
            Assert.IsTrue(FaltaDvv("EventoBitacora"), "Tabla vacia sin DVV");

            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Sistema", "Evento posterior");
            // (RF-06: la verificacion que detecta la tabla vaciada tambien registra la
            // incidencia que abre; lo que importa es que hay eventos nuevos y ningun DVV.)
            Assert.IsTrue(Contar("EventoBitacora") >= 1);
            Assert.IsTrue(FaltaDvv("EventoBitacora"), "El evento siguiente no puede crear el DVV");

            DatosSemilla.Inicializar();
            Assert.IsTrue(FaltaDvv("EventoBitacora"), "El arranque no puede crear el DVV");
        });

        // TRUNCATE ademas reinicia el identity: la tabla parece no haberse usado nunca.
        [TestMethod]
        public void H5_BitacoraTruncadaConSuDvv_SeDetectaDespuesDeReiniciar() => Ejecutar(() =>
        {
            Sql("TRUNCATE TABLE EventoBitacora; DELETE DigitoVerificador WHERE Tabla = 'EventoBitacora'");

            DatosSemilla.Inicializar();
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Sistema", "Evento posterior");

            Assert.IsTrue(FaltaDvv("EventoBitacora"));
        });

        // Lo mismo en una tabla con DVH propio: el endoso siguiente no crea el DVV.
        [TestMethod]
        public void H5_HistorialDePolizasVaciadoConSuDvv_SeDetectaDespuesDeOtroEndoso() => Ejecutar(() =>
        {
            Sql("DELETE PolizaVersion; DELETE DigitoVerificador WHERE Tabla = 'PolizaVersion'");
            Assert.IsTrue(FaltaDvv("PolizaVersion"));

            OperarComo("supervisor");
            new BO_Poliza().Renovar(1, 3);

            Assert.IsTrue(FaltaDvv("PolizaVersion"));
        });

        // Una base anterior a este cambio: CotizacionDescuento nunca tuvo filas y no tiene
        // DVV. Al arrancar lo recibe y no queda en mantenimiento.
        [TestMethod]
        public void H5_BaseExistenteConTablaNuncaUsada_ArrancaSinDiferencias() => Ejecutar(() =>
        {
            Sql("DELETE DigitoVerificador WHERE Tabla = 'CotizacionDescuento'");
            BorrarConfiguracion("DvvTablasVacias");

            DatosSemilla.Inicializar();

            Assert.AreEqual(TablasProtegidas, Contar("DigitoVerificador"));
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar()));
        });

        // En esa misma base anterior, una tabla que SI tuvo filas no se da por buena.
        [TestMethod]
        public void H5_BaseExistenteConTablaVaciada_NoSeSiembra() => Ejecutar(() =>
        {
            Sql("DELETE EventoBitacora; DELETE DigitoVerificador WHERE Tabla = 'EventoBitacora'");
            BorrarConfiguracion("DvvTablasVacias");

            DatosSemilla.Inicializar();

            Assert.IsTrue(FaltaDvv("EventoBitacora"));
        });

        // La salida sigue siendo la de siempre: el webmaster revisa y recalcula.
        [TestMethod]
        public void H5_DvvFaltante_ElWebmasterPuedeRecalcular() => Ejecutar(() =>
        {
            Sql("DELETE DigitoVerificador WHERE Tabla IN ('CotizacionDescuento', 'PolizaVersion', 'Cliente')");
            Assert.AreEqual(3, VerificadorIntegridad.Verificar().Count(d => d.Clase == ClaseDiferencia.DvvFaltante));

            OperarComo("webmaster");
            Assert.AreEqual(ResultadoRecalculo.Realizado, VerificadorIntegridad.RecalcularTodo());

            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar()));
        });
    }
}
