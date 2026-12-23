using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // M-06: sesiones activas. Cada login deja una fila en SesionActiva y cada pedido
    // controla que siga abierta (BO_SesionActiva.Validar, que es lo que llama
    // SesionSeguridad.HaySesion en la GUI).
    [TestClass]
    public class SesionesActivasTests
    {
        private static int IdDe(string usuario) => (int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'");

        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        // Un login de ese usuario desde esa IP: devuelve el Id de la sesion y deja el token.
        private static int Abrir(string usuario, string token, string ip = "10.0.0.5")
        {
            DesdeIp(ip);
            return new BO_SesionActiva().Abrir(IdDe(usuario), token,
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
        }

        private static string Motivo(int id) => Sql($"SELECT MotivoCierre FROM SesionActiva WHERE Id = {id}") as string;

        private static string Token() => Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

        [TestMethod]
        public void M06_ElTokenNoSeGuardaEnClaroYLaIpYElNavegadorVanCifrados() => Ejecutar(() =>
        {
            var token = Token();
            var id = Abrir("operador", token, "10.0.0.5");

            Assert.AreEqual(0, Contar($"SesionActiva WHERE TokenHash = '{token}'"));
            Assert.AreEqual(BO_SesionActiva.HashToken(token), (string)Sql($"SELECT TokenHash FROM SesionActiva WHERE Id = {id}"));
            Assert.AreNotEqual(token, BO_SesionActiva.HashToken(token));
            // Ninguna columna de texto guarda el token ni la IP.
            Assert.AreEqual(0, Contar($@"SesionActiva WHERE Id = {id} AND (CONVERT(NVARCHAR(MAX), Ip) LIKE '%10.0.0.5%'
                                         OR CONVERT(NVARCHAR(MAX), Navegador) LIKE '%Chrome%' OR TokenHash LIKE '%{token.Substring(0, 16)}%')"));
            Assert.AreEqual("varbinary", (string)Sql("SELECT DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SesionActiva' AND COLUMN_NAME = 'Ip'"));
            // Se descifran para el webmaster.
            OperarComo("webmaster");
            var s = new BO_SesionActiva().ListarAbiertas().Single(x => x.Id == id);
            Assert.AreEqual("10.0.0.5", s.Ip);
            StringAssert.Contains(BO_SesionActiva.DescribirNavegador(s.Navegador), "Chrome");
            StringAssert.Contains(BO_SesionActiva.DescribirNavegador(s.Navegador), "Windows");
            Assert.AreEqual("operador", s.NombreUsuario);
            SinDiferencias();
        });

        [TestMethod]
        public void M06_CerradaPorElWebmaster_QuedaAfueraEnElProximoPedidoYQuedaEnLaBitacora() => Ejecutar(() =>
        {
            var token = Token();
            var id = Abrir("operador", token);
            Assert.IsTrue(new BO_SesionActiva().Validar(id, token));
            // El token de otra sesion no sirve para esta.
            Assert.IsFalse(new BO_SesionActiva().Validar(id, Token()));

            OperarComo("webmaster");
            new BO_SesionActiva().CerrarForzado(id);

            Assert.IsFalse(new BO_SesionActiva().Validar(id, token));
            Assert.AreEqual("Forzado", Motivo(id));
            Assert.AreEqual(IdDe("webmaster"), (int)Sql($"SELECT CerradaPor FROM SesionActiva WHERE Id = {id}"));
            Assert.IsFalse(new BO_SesionActiva().ListarAbiertas().Any(x => x.Id == id));
            var evento = BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Seguridad", TamanioPagina = 1 }).Eventos.First();
            StringAssert.Contains(evento.Descripcion, "operador");
            StringAssert.Contains(evento.Descripcion, "webmaster");
            // Una sesion ya cerrada no se vuelve a cerrar.
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_SesionActiva().CerrarForzado(id));
            SinDiferencias();
        });

        [TestMethod]
        public void M06_ElBloqueoCierraTodasLasSesionesDelUsuarioYNoLasDeOtros() => Ejecutar(() =>
        {
            var t1 = Token();
            var t2 = Token();
            var t3 = Token();
            var a = Abrir("operador", t1);
            var b = Abrir("operador", t2, "10.0.0.6");
            var otra = Abrir("supervisor", t3);

            OperarComo("webmaster");
            new BO_Usuario().BloquearManual(IdDe("operador"), "Prueba de cierre de sesiones");

            Assert.AreEqual(0, new DAL_SesionActiva().ContarAbiertas(IdDe("operador")));
            Assert.IsFalse(new BO_SesionActiva().Validar(a, t1));
            Assert.IsFalse(new BO_SesionActiva().Validar(b, t2));
            Assert.AreEqual("Bloqueo", Motivo(a));
            Assert.AreEqual("Bloqueo", Motivo(b));
            Assert.IsTrue(new BO_SesionActiva().Validar(otra, t3));
            SinDiferencias();
        });

        [TestMethod]
        public void M06_CerrarTodasLasDeUnUsuario_LoHaceElWebmaster() => Ejecutar(() =>
        {
            var t1 = Token();
            var a = Abrir("operador", t1);
            Abrir("operador", Token());
            OperarComo("webmaster");
            Assert.AreEqual(2, new BO_SesionActiva().CerrarTodasDeUsuario(IdDe("operador")));
            Assert.IsFalse(new BO_SesionActiva().Validar(a, t1));
            Assert.AreEqual(0, new BO_SesionActiva().CerrarTodasDeUsuario(IdDe("operador")));
            SinDiferencias();
        });

        [TestMethod]
        public void M06_SinLaPatente_NoSeVenNiSeCierranSesionesAjenas() => Ejecutar(() =>
        {
            var t = Token();
            var ajena = Abrir("supervisor", t);
            OperarComo("operador");
            var bo = new BO_SesionActiva();
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.ListarAbiertas());
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.CerrarForzado(ajena));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.CerrarTodasDeUsuario(IdDe("supervisor")));
            // Desde "Mis sesiones" tampoco: se contesta como si no existiera.
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.CerrarPropiaOtra(ajena, 0));
            Assert.IsFalse(bo.ListarPropias().Any(x => x.Id == ajena));
            Assert.IsTrue(bo.Validar(ajena, t));
        });

        [TestMethod]
        public void M06_MisSesiones_CierraLasOtrasPeroNoLaActual() => Ejecutar(() =>
        {
            var ta = Token();
            var tb = Token();
            var tc = Token();
            var actual = Abrir("operador", ta);
            var otra = Abrir("operador", tb, "10.0.0.7");
            var tercera = Abrir("operador", tc, "10.0.0.8");
            OperarComo("operador");
            var bo = new BO_SesionActiva();

            Assert.AreEqual(3, bo.ListarPropias().Count);
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.CerrarPropiaOtra(actual, actual));
            bo.CerrarPropiaOtra(otra, actual);
            Assert.IsFalse(bo.Validar(otra, tb));
            Assert.IsTrue(bo.Validar(actual, ta));
            Assert.AreEqual(IdDe("operador"), (int)Sql($"SELECT CerradaPor FROM SesionActiva WHERE Id = {otra}"));

            Assert.AreEqual(1, bo.CerrarPropiasOtras(actual));
            Assert.IsFalse(bo.Validar(tercera, tc));
            Assert.IsTrue(bo.Validar(actual, ta));
            Assert.AreEqual(1, bo.ListarPropias().Count);
            SinDiferencias();
        });

        [TestMethod]
        public void M06_UltimoAccesoComoMuchoUnaVezPorMinutoYVencimientoPorInactividad() => Ejecutar(() =>
        {
            var inicio = new DateTime(2026, 12, 22, 10, 0, 0);
            BO_SesionActiva.Ahora = () => inicio;
            var token = Token();
            var id = Abrir("operador", token);
            var bo = new BO_SesionActiva();
            Func<DateTime> ultimo = () => (DateTime)Sql($"SELECT UltimoAcceso FROM SesionActiva WHERE Id = {id}");

            BO_SesionActiva.Ahora = () => inicio.AddSeconds(30);
            Assert.IsTrue(bo.Validar(id, token));
            Assert.AreEqual(inicio, ultimo());               // menos de un minuto: no se graba

            BO_SesionActiva.Ahora = () => inicio.AddSeconds(61);
            Assert.IsTrue(bo.Validar(id, token));
            Assert.AreEqual(inicio.AddSeconds(61), ultimo());

            // 20 minutos de sesion (por defecto) + el minuto de tolerancia: vencida.
            BO_SesionActiva.Ahora = () => inicio.AddSeconds(61).AddMinutes(BO_Configuracion.SesionMinutos + 2);
            Assert.IsFalse(bo.Validar(id, token));
            Assert.AreEqual("Vencimiento", Motivo(id));
            Assert.IsTrue(Sql($"SELECT CerradaPor FROM SesionActiva WHERE Id = {id}") is DBNull);
            SinDiferencias();
        });

        [TestMethod]
        public void M06_LasInactivasSeCierranAlListar() => Ejecutar(() =>
        {
            var inicio = new DateTime(2026, 12, 22, 10, 0, 0);
            BO_SesionActiva.Ahora = () => inicio;
            var id = Abrir("operador", Token());
            BO_SesionActiva.Ahora = () => inicio.AddHours(3);
            OperarComo("webmaster");
            Assert.IsFalse(new BO_SesionActiva().ListarAbiertas().Any(x => x.Id == id));
            Assert.AreEqual("Vencimiento", Motivo(id));
            SinDiferencias();
        });

        [TestMethod]
        public void M06_CambiarLaClave_CierraLasDemasSesionesYLaActualSigue() => Ejecutar(() =>
        {
            var clave = FijarClave("operador");
            var ta = Token();
            var tb = Token();
            var actual = Abrir("operador", ta);
            var otra = Abrir("operador", tb);
            OperarComo("operador");

            new BO_Usuario().CambiarPasswordPropia(IdDe("operador"), clave, "Nueva" + Guid.NewGuid().ToString("N").Substring(0, 8) + "!Z9", actual);

            Assert.IsTrue(new BO_SesionActiva().Validar(actual, ta));
            Assert.IsFalse(new BO_SesionActiva().Validar(otra, tb));
            Assert.AreEqual("CambioClave", Motivo(otra));
            SinDiferencias();
        });

        [TestMethod]
        public void M06_Logout_CierraLaSesionConQuienLaCerro() => Ejecutar(() =>
        {
            var token = Token();
            var id = Abrir("operador", token);
            OperarComo("operador");
            new BO_SesionActiva().CerrarPropia(id, MotivoCierreSesion.Logout);
            Assert.IsFalse(new BO_SesionActiva().Validar(id, token));
            Assert.AreEqual("Logout", Motivo(id));
            Assert.AreEqual(IdDe("operador"), (int)Sql($"SELECT CerradaPor FROM SesionActiva WHERE Id = {id}"));
            // Cerrarla de nuevo (Session_End despues del logout) no hace nada.
            new BO_SesionActiva().CerrarPropia(id, MotivoCierreSesion.Vencimiento);
            Assert.AreEqual("Logout", Motivo(id));
            SinDiferencias();
        });

        [TestMethod]
        public void M06_UnaSesionAlteradaPorSqlLaDetectaLaVerificacion() => Ejecutar(() =>
        {
            var id = Abrir("operador", Token());
            // Reabrir por fuera una sesion cerrada (por ejemplo, para volver a usarla).
            OperarComo("webmaster");
            new BO_SesionActiva().CerrarForzado(id);
            Sql($"UPDATE SesionActiva SET CerradaEn = NULL, CerradaPor = NULL, MotivoCierre = NULL WHERE Id = {id}");
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "SesionActiva"));
        });

        // ---- Script 012 ----

        private static void VolverAntesDel012() =>
            Sql("DROP TABLE SesionActiva; DELETE FROM DigitoVerificador WHERE Tabla = 'SesionActiva';");

        private const string Columnas = @"SELECT STRING_AGG(CONCAT(COLUMN_NAME, ':', DATA_TYPE, ':', CHARACTER_MAXIMUM_LENGTH, ':', IS_NULLABLE), ',')
                                              WITHIN GROUP (ORDER BY ORDINAL_POSITION)
                                          FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SesionActiva'";

        [TestMethod]
        public void Script012_SobreUnaBaseAnterior_QuedaComoLaNuevaEsIdempotenteYSinDiferencias() => Ejecutar(() =>
        {
            var ddl = (string)Sql(Columnas);
            var restricciones = (int)Sql("SELECT COUNT(*) FROM sys.objects WHERE parent_object_id = OBJECT_ID('SesionActiva')");
            VolverAntesDel012();

            Migracion010Tests.CorrerScript("012_sesiones_activas.sql");
            Migracion010Tests.CorrerScript("012_sesiones_activas.sql");

            Assert.AreEqual(ddl, (string)Sql(Columnas));
            Assert.AreEqual(restricciones, (int)Sql("SELECT COUNT(*) FROM sys.objects WHERE parent_object_id = OBJECT_ID('SesionActiva')"));
            Assert.AreEqual(2, Contar("sys.indexes WHERE object_id = OBJECT_ID('SesionActiva') AND name LIKE 'IX_SesionActiva_%'"));
            Assert.AreEqual(1, Contar("DigitoVerificador WHERE Tabla = 'SesionActiva' AND DVV = 'v2:'"));
            SinDiferencias();

            // Y la app la usa.
            var token = Token();
            var id = Abrir("operador", token);
            Assert.IsTrue(new BO_SesionActiva().Validar(id, token));
            SinDiferencias();
        });

        [TestMethod]
        public void Script012_SiLaTablaFueBorradaPorFuera_NoLaRecrea() => Ejecutar(() =>
        {
            Abrir("operador", Token());
            Sql("DROP TABLE SesionActiva;");   // el DVV queda: la borraron por fuera
            Assert.ThrowsException<System.Data.SqlClient.SqlException>(() => Migracion010Tests.CorrerScript("012_sesiones_activas.sql"));
            Assert.AreEqual(0, Contar("sys.tables WHERE name = 'SesionActiva'"));
        });
    }
}
