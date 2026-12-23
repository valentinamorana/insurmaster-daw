using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Seguridad;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // M-02: doble factor TOTP para quien tiene WEBMASTER o ABM_USUARIO. El reloj del
    // TOTP se fija con BO_DobleFactor.AhoraUtc para generar los codigos de la "app".
    [TestClass]
    public class DobleFactorTests
    {
        private static readonly DateTime Base = new DateTime(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc);

        private static int IdDe(string usuario) => (int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'");

        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        // Descripciones de la bitacora (van cifradas: se leen por la BO).
        private static List<string> Bitacora(string modulo) =>
            BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = modulo, TamanioPagina = 200 }).Eventos.Select(e => e.Descripcion).ToList();

        private static void Reloj(DateTime utc) => BO_DobleFactor.AhoraUtc = () => utc;

        private static string CodigoEn(byte[] secreto, DateTime utc) => Totp.Codigo(secreto, Totp.Paso(utc));

        // Contrasena correcta + alta completa: devuelve el secreto (lo que "tiene la app")
        // y los codigos de recuperacion.
        // Desde el servidor: el alta del webmaster solo se acepta asi o con la clave de
        // emergencia (para admin no cambia nada).
        private static byte[] DarDeAlta(string usuario, string clave, out List<string> codigos)
        {
            DesdeElServidor();
            Reloj(Base);
            var login = new BO_Usuario().IniciarSesion(usuario, clave);
            Assert.AreEqual(PasoAcceso.AltaDobleFactor, login.PasoPendiente);
            var datos = new BO_DobleFactor().PrepararAlta(login.Usuario.Id);
            var secreto = Totp.DesdeBase32(datos.ClaveManual.Replace(" ", ""));
            Assert.AreEqual(Totp.Base32(secreto), datos.Secreto);
            // Preparar no escribe nada: el secreto lo guarda la sesion hasta confirmar.
            Assert.AreEqual(0, Contar($"UsuarioDobleFactor WHERE UsuarioId = {login.Usuario.Id}"));
            var r = new BO_Usuario().ConfirmarAltaDobleFactor(login.Usuario.Id, datos.Secreto, CodigoEn(secreto, Base), out codigos);
            Assert.IsTrue(r.Exito, r.MensajeError);
            return secreto;
        }

        // ---- RFC 6238 ----

        // Vectores del apendice B de la RFC 6238 (SHA-1), en 6 digitos (los ultimos 6 de
        // los de 8 de la RFC).
        [TestMethod]
        public void M02_Totp_VectoresDeLaRfc6238()
        {
            var secreto = Encoding.ASCII.GetBytes("12345678901234567890");
            var casos = new Dictionary<long, string>
            {
                { 59, "287082" }, { 1111111109, "081804" }, { 1111111111, "050471" },
                { 1234567890, "005924" }, { 2000000000, "279037" }, { 20000000000, "353130" }
            };
            foreach (var c in casos)
            {
                var utc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(c.Key);
                Assert.AreEqual(c.Value, CodigoEn(secreto, utc), "t=" + c.Key);
                Assert.IsTrue(Totp.Verificar(secreto, c.Value, utc, out _));
            }
            // Base32 ida y vuelta (RFC 4648) y la URI para la app.
            Assert.AreEqual("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", Totp.Base32(secreto));
            CollectionAssert.AreEqual(secreto, Totp.DesdeBase32("gezd gnbv gy3t qojq gezd gnbv gy3t qojq"));
            StringAssert.StartsWith(Totp.UriOtpAuth("InsurMaster", "web master", "ABC"), "otpauth://totp/InsurMaster:web%20master?secret=ABC&issuer=InsurMaster");
        }

        [TestMethod]
        public void M02_Totp_AceptaUnPeriodoDeTolerancia_YRechazaLosDemas()
        {
            var secreto = Totp.GenerarSecreto();
            Assert.AreEqual(20, secreto.Length);
            foreach (var s in new[] { -30, 0, 30 })
                Assert.IsTrue(Totp.Verificar(secreto, CodigoEn(secreto, Base.AddSeconds(s)), Base, out _), "desfase " + s);
            foreach (var s in new[] { -90, -60, 60, 90 })
                Assert.IsFalse(Totp.Verificar(secreto, CodigoEn(secreto, Base.AddSeconds(s)), Base, out _), "desfase " + s);
            Assert.IsFalse(Totp.Verificar(secreto, "", Base, out _));
            Assert.IsFalse(Totp.Verificar(secreto, "12345", Base, out _));
            Assert.IsFalse(Totp.Verificar(secreto, "abcdef", Base, out _));
        }

        [TestMethod]
        public void M02_CodigosDeRecuperacion_OchoDistintosSinCaracteresAmbiguos()
        {
            var codigos = BO_DobleFactor.GenerarCodigosRecuperacion();
            Assert.AreEqual(8, codigos.Distinct().Count());
            foreach (var c in codigos)
            {
                StringAssert.Matches(c, new System.Text.RegularExpressions.Regex("^[A-Z2-9]{4}-[A-Z2-9]{4}$"));
                Assert.IsFalse(c.IndexOfAny("01OIL".ToCharArray()) >= 0, c);
                Assert.IsTrue(BO_DobleFactor.EsFormatoRecuperacion(c.ToLowerInvariant()));
            }
            Assert.IsFalse(BO_DobleFactor.EsFormatoRecuperacion("123456"));
        }

        // ---- Login en dos pasos ----

        [TestMethod]
        public void M02_SinSegundoPasoNoHaySesion_YLaPrimeraVezPideElAlta() => Ejecutar(() =>
        {
            var clave = FijarClave("webmaster");
            var antes = Contar("IntentoLogin WHERE Motivo = 'Exitoso'");
            var r = new BO_Usuario().IniciarSesion("webmaster", clave);

            Assert.IsFalse(r.Exito);
            Assert.IsTrue(r.RequiereSegundoPaso);
            Assert.AreEqual(PasoAcceso.AltaDobleFactor, r.PasoPendiente);
            Assert.AreEqual(antes, Contar("IntentoLogin WHERE Motivo = 'Exitoso'"));
            Assert.AreEqual(0, (int)Sql("SELECT IntentosFallidos FROM Usuario WHERE NombreUsuario = 'webmaster'"));
            // Con la contrasena mal no se llega al segundo paso.
            Assert.IsFalse(new BO_Usuario().IniciarSesion("webmaster", "mal").RequiereSegundoPaso);
        });

        [TestMethod]
        public void M02_QuienNoTieneWebmasterNiAbmUsuario_NoLoNecesita() => Ejecutar(() =>
        {
            foreach (var u in new[] { "operador", "supervisor" })
            {
                var r = new BO_Usuario().IniciarSesion(u, FijarClave(u));
                Assert.IsTrue(r.Exito, u);
                Assert.IsFalse(r.RequiereSegundoPaso, u);
            }
            // Si se le da ABM_USUARIO, si.
            AsignarPatente("supervisor", "ABM_USUARIO");
            Assert.AreEqual(PasoAcceso.AltaDobleFactor, new BO_Usuario().IniciarSesion("supervisor", FijarClave("supervisor")).PasoPendiente);
        });

        [TestMethod]
        public void M02_AltaConfirmada_ElSecretoVaCifradoYLosCodigosHasheados() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            var secreto = DarDeAlta("admin", clave, out var codigos);
            var id = IdDe("admin");

            Assert.AreEqual(8, codigos.Count);
            Assert.AreEqual(1, Contar($"UsuarioDobleFactor WHERE UsuarioId = {id} AND Confirmado = 1"));
            Assert.AreEqual(8, Contar($"CodigoRecuperacion WHERE UsuarioId = {id} AND UsadoEn IS NULL"));
            var base32 = Totp.Base32(secreto);
            Assert.AreEqual(0, Contar($"UsuarioDobleFactor WHERE CONVERT(NVARCHAR(MAX), Secreto) LIKE '%{base32}%' OR CONVERT(VARCHAR(MAX), Secreto) LIKE '%{base32}%'"));
            foreach (var c in codigos)
                Assert.AreEqual(0, Contar($"CodigoRecuperacion WHERE CodigoHash LIKE '%{c}%' OR CodigoHash LIKE '%{c.Replace("-", "")}%'"));
            Assert.AreEqual(8, Contar("CodigoRecuperacion WHERE CodigoHash LIKE 'pbkdf2:%'"));
            // El alta deja el login completo y en la bitacora.
            Assert.AreEqual(1, Contar("IntentoLogin WHERE Motivo = 'Exitoso'"));
            OperarComo("webmaster");
            Assert.IsTrue(Bitacora("Seguridad").Any(d => d.StartsWith("admin dio de alta el doble factor y recibió 8")));
            SinDiferencias();

            // El proximo login pide el codigo, no el alta.
            Assert.AreEqual(PasoAcceso.CodigoDobleFactor, new BO_Usuario().IniciarSesion("admin", clave).PasoPendiente);
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().PrepararAlta(id));
        });

        [TestMethod]
        public void M02_CodigoValido_EntraUnaSolaVez_YDeOtroPeriodoNo() => Ejecutar(() =>
        {
            var clave = FijarClave("webmaster");
            var secreto = DarDeAlta("webmaster", clave, out _);
            var id = IdDe("webmaster");

            // Dos periodos despues: el codigo actual entra.
            var t = Base.AddSeconds(90);
            Reloj(t);
            Assert.AreEqual(PasoAcceso.CodigoDobleFactor, new BO_Usuario().IniciarSesion("webmaster", clave).PasoPendiente);
            var ok = new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, t));
            Assert.IsTrue(ok.Exito, ok.MensajeError);
            Assert.AreEqual(id, ok.Usuario.Id);

            // El mismo codigo otra vez (alguien que lo vio por encima del hombro): no.
            Assert.IsFalse(new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, t)).Exito);
            // Uno del periodo anterior (ya usado el siguiente) tampoco.
            Assert.IsFalse(new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, t.AddSeconds(-30))).Exito);
            // El del periodo siguiente si (y el correcto reinicia el contador de fallos).
            Reloj(t.AddSeconds(30));
            Assert.IsTrue(new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, t.AddSeconds(30))).Exito);
            // Uno de hace dos minutos o de dentro de dos minutos: no.
            Reloj(t.AddSeconds(300));
            Assert.IsFalse(new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, t.AddSeconds(180))).Exito);
            Assert.IsFalse(new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, t.AddSeconds(420))).Exito);
            Assert.AreEqual(4, Contar($"IntentoLogin WHERE UsuarioId = {id} AND Motivo = 'CodigoDobleFactorIncorrecto'"));
            Assert.IsFalse((bool)Sql($"SELECT Bloqueado FROM Usuario WHERE Id = {id}"));
            SinDiferencias();
        });

        [TestMethod]
        public void M02_CodigoDeRecuperacion_SirveUnaSolaVez() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            DarDeAlta("admin", clave, out var codigos);
            var id = IdDe("admin");
            Reloj(Base.AddMinutes(10));

            var r = new BO_Usuario().CompletarDobleFactor(id, codigos[3].ToLowerInvariant().Replace("-", " "));
            Assert.IsTrue(r.Exito, r.MensajeError);
            Assert.AreEqual(7, new BO_DobleFactor().CodigosRecuperacionRestantes(id));
            OperarComo("webmaster");
            Assert.IsTrue(Bitacora("Auth").Any(d => d == "admin entró con un código de recuperación (quedan 7)"));

            Assert.IsFalse(new BO_Usuario().CompletarDobleFactor(id, codigos[3]).Exito);
            Assert.IsFalse(new BO_Usuario().CompletarDobleFactor(id, "ABCD-EFGH").Exito);
            Assert.AreEqual(7, new BO_DobleFactor().CodigosRecuperacionRestantes(id));
            SinDiferencias();
        });

        [TestMethod]
        public void M02_LosCodigosIncorrectosCuentanComoIntentos_YBloquean() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            var secreto = DarDeAlta("admin", clave, out _);
            var id = IdDe("admin");
            Reloj(Base.AddMinutes(5));

            var r1 = new BO_Usuario().CompletarDobleFactor(id, "000000");
            Assert.IsFalse(r1.Exito);
            Assert.AreEqual(Textos.T("ERR_DOBLEFACTOR_CODIGO"), r1.MensajeError);
            Assert.AreEqual(1, (int)Sql($"SELECT IntentosFallidos FROM Usuario WHERE Id = {id}"));
            // Volver a poner la contrasena no reinicia el contador (si no, los codigos serian ilimitados).
            Assert.IsTrue(new BO_Usuario().IniciarSesion("admin", clave).RequiereSegundoPaso);
            Assert.AreEqual(1, (int)Sql($"SELECT IntentosFallidos FROM Usuario WHERE Id = {id}"));
            new BO_Usuario().CompletarDobleFactor(id, "111111");
            new BO_Usuario().CompletarDobleFactor(id, "222222");

            Assert.IsTrue((bool)Sql($"SELECT Bloqueado FROM Usuario WHERE Id = {id}"));
            Assert.AreEqual(3, Contar($"IntentoLogin WHERE UsuarioId = {id} AND Motivo = 'CodigoDobleFactorIncorrecto'"));
            // Bloqueado, ni el codigo correcto entra.
            Assert.IsFalse(new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, Base.AddMinutes(5))).Exito);
            SinDiferencias();
        });

        [TestMethod]
        public void M02_ElCodigoCorrecto_ReiniciaElContador() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            var secreto = DarDeAlta("admin", clave, out _);
            var id = IdDe("admin");
            var t = Base.AddMinutes(5);
            Reloj(t);
            new BO_Usuario().CompletarDobleFactor(id, "000000");
            new BO_Usuario().CompletarDobleFactor(id, "111111");
            Assert.IsTrue(new BO_Usuario().CompletarDobleFactor(id, CodigoEn(secreto, t)).Exito);
            Assert.AreEqual(0, (int)Sql($"SELECT IntentosFallidos FROM Usuario WHERE Id = {id}"));
        });

        // ---- Reinicio por el webmaster ----

        [TestMethod]
        public void M02_ElWebmasterLoReinicia_YElUsuarioVuelveADarloDeAlta() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            DarDeAlta("admin", clave, out _);
            var id = IdDe("admin");
            DesdeIp("10.0.0.7");
            var sesion = new BO_SesionActiva().Abrir(id, Guid.NewGuid().ToString("N"), "Firefox");

            OperarComo("webmaster");
            new BO_DobleFactor().Reiniciar(id, "Perdió el celular");

            Assert.AreEqual(0, Contar($"UsuarioDobleFactor WHERE UsuarioId = {id}"));
            Assert.AreEqual(0, Contar($"CodigoRecuperacion WHERE UsuarioId = {id}"));
            Assert.AreEqual("Forzado", (string)Sql($"SELECT MotivoCierre FROM SesionActiva WHERE Id = {sesion}"));
            var evento = BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Seguridad", TamanioPagina = 1 }).Eventos.First();
            StringAssert.Contains(evento.Descripcion, "admin reiniciado por webmaster. Motivo: Perdió el celular. Sesiones cerradas: 1");
            Assert.AreEqual(SeveridadBitacora.Warning, evento.Severidad);
            SinDiferencias();
            Assert.AreEqual(PasoAcceso.AltaDobleFactor, new BO_Usuario().IniciarSesion("admin", clave).PasoPendiente);
        });

        [TestMethod]
        public void M02_Reinicio_SinPatenteOElPropioOSinMotivo_NoSePuede() => Ejecutar(() =>
        {
            DarDeAlta("admin", FijarClave("admin"), out _);
            DarDeAlta("webmaster", FijarClave("webmaster"), out _);

            OperarComo("admin");   // ABM_USUARIO pero no WEBMASTER
            Assert.AreEqual(Textos.T("ERR_SIN_PERMISO"), Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().Reiniciar(IdDe("webmaster"), "x")).Message);
            OperarComo("webmaster");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().Reiniciar(IdDe("webmaster"), "Me lo reinicio yo"));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().Reiniciar(IdDe("admin"), "  "));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().Reiniciar(IdDe("operador"), "No tiene"));
            Assert.AreEqual(2, Contar("UsuarioDobleFactor"));
        });

        // ---- Integridad ----

        [TestMethod]
        public void M02_BorrarElDobleFactorPorSql_SeDetecta_YSoloElWebmasterPuedeVolverADarloDeAlta() => Ejecutar(() =>
        {
            var claveAdmin = FijarClave("admin");
            var claveWebmaster = FijarClave("webmaster");
            DarDeAlta("admin", claveAdmin, out _);
            DarDeAlta("webmaster", claveWebmaster, out _);
            // Quien tiene la contrasena y acceso a la base borra el factor para cargar su celular.
            Sql(@"DELETE c FROM CodigoRecuperacion c JOIN Usuario u ON u.Id = c.UsuarioId WHERE u.NombreUsuario IN ('admin', 'webmaster');
                  DELETE d FROM UsuarioDobleFactor d JOIN Usuario u ON u.Id = d.UsuarioId WHERE u.NombreUsuario IN ('admin', 'webmaster');");
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "UsuarioDobleFactor"));

            // Un administrador no entra (integridad comprometida) ni puede darlo de alta.
            var r = new BO_Usuario().IniciarSesion("admin", claveAdmin);
            Assert.IsFalse(r.Exito);
            Assert.IsFalse(r.RequiereSegundoPaso);
            Assert.AreEqual(0, Contar($"UsuarioDobleFactor WHERE UsuarioId = {IdDe("admin")}"));

            // El webmaster: desde otra IP no (ni siquiera ve el QR)...
            DesdeIp("203.0.113.9");
            BO_DobleFactor.LeerClaveEmergencia = () => null;
            var w = new BO_Usuario().IniciarSesion("webmaster", claveWebmaster);
            Assert.AreEqual(PasoAcceso.AltaDobleFactor, w.PasoPendiente);
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().PrepararAlta(w.Usuario.Id));
            // ...desde el servidor si: sin el nadie restaura. Queda como Critical y la
            // diferencia se sigue informando (el alta no sella lo que se borro).
            DarDeAlta("webmaster", claveWebmaster, out _);
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "UsuarioDobleFactor"));
            OperarComo("webmaster");
            var critico = BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Seguridad", Severidad = SeveridadBitacora.Critical, TamanioPagina = 50 }).Eventos;
            Assert.IsTrue(critico.Any(e => e.Descripcion.StartsWith("Alta de doble factor del webmaster webmaster desde el servidor (localhost)")
                                         && e.Descripcion.Contains("estaban alteradas")));
        });

        // ---- Alta del webmaster: solo desde el servidor o con la clave de emergencia ----

        private const string ClaveEmergencia = "Emergencia-de-prueba-0123456789";

        [TestMethod]
        public void M02_AltaDelWebmaster_DesdeOtraIpSinClave_SeRechazaYCuentaComoIntento() => Ejecutar(() =>
        {
            var clave = FijarClave("webmaster");
            BO_DobleFactor.LeerClaveEmergencia = () => null;
            DesdeIp("203.0.113.9");
            var login = new BO_Usuario().IniciarSesion("webmaster", clave);
            var id = login.Usuario.Id;
            Assert.AreEqual(PasoAcceso.AltaDobleFactor, login.PasoPendiente);
            Assert.IsTrue(new BO_DobleFactor().PideClaveEmergencia(id));

            Assert.AreEqual(Textos.T("ERR_DOBLEFACTOR_ALTA_WEBMASTER"),
                Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().PrepararAlta(id)).Message);
            var r = new BO_Usuario().ConfirmarAltaDobleFactor(id, Totp.Base32(Totp.GenerarSecreto()), "123456", out var codigos);
            Assert.IsFalse(r.Exito);
            Assert.IsNull(codigos);
            Assert.AreEqual(Textos.T("ERR_DOBLEFACTOR_ALTA_WEBMASTER"), r.MensajeError);
            Assert.IsFalse(new BO_Usuario().AutorizarAltaDobleFactor(id, "cualquier-cosa-larga-1234567").RequiereSegundoPaso);

            Assert.AreEqual(0, Contar("UsuarioDobleFactor"));
            Assert.AreEqual(2, (int)Sql($"SELECT IntentosFallidos FROM Usuario WHERE Id = {id}"));
            OperarComo("webmaster");
            Assert.AreEqual(2, BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Auth", Severidad = SeveridadBitacora.Critical, TamanioPagina = 50 })
                .Eventos.Count(e => e.Descripcion.StartsWith("Alta de doble factor del webmaster webmaster rechazada")));
        });

        [TestMethod]
        public void M02_AltaDelWebmaster_ConLaClaveDeEmergencia() => Ejecutar(() =>
        {
            var clave = FijarClave("webmaster");
            BO_DobleFactor.LeerClaveEmergencia = () => ClaveEmergencia;
            DesdeIp("203.0.113.9");
            Reloj(Base);
            var id = new BO_Usuario().IniciarSesion("webmaster", clave).Usuario.Id;

            // Una clave incorrecta no autoriza y cuenta como intento.
            Assert.IsFalse(new BO_Usuario().AutorizarAltaDobleFactor(id, ClaveEmergencia + "x").RequiereSegundoPaso);
            Assert.AreEqual(1, (int)Sql($"SELECT IntentosFallidos FROM Usuario WHERE Id = {id}"));
            // La correcta si (y ese intento no cuenta).
            Assert.IsTrue(new BO_Usuario().AutorizarAltaDobleFactor(id, ClaveEmergencia).RequiereSegundoPaso);
            Assert.AreEqual(1, (int)Sql($"SELECT IntentosFallidos FROM Usuario WHERE Id = {id}"));

            var datos = new BO_DobleFactor().PrepararAlta(id, ClaveEmergencia);
            var secreto = Totp.DesdeBase32(datos.ClaveManual.Replace(" ", ""));
            // Sin la clave, el codigo correcto no alcanza.
            Assert.IsFalse(new BO_Usuario().ConfirmarAltaDobleFactor(id, datos.Secreto, CodigoEn(secreto, Base), out _).Exito);
            var r = new BO_Usuario().ConfirmarAltaDobleFactor(id, datos.Secreto, CodigoEn(secreto, Base), out var codigos, ClaveEmergencia);
            Assert.IsTrue(r.Exito, r.MensajeError);
            Assert.AreEqual(8, codigos.Count);

            OperarComo("webmaster");
            Assert.IsTrue(BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Seguridad", Severidad = SeveridadBitacora.Critical, TamanioPagina = 50 })
                .Eventos.Any(e => e.Descripcion == "Alta de doble factor del webmaster webmaster con la clave de emergencia"));
        });

        [TestMethod]
        public void M02_AltaDelWebmaster_UnaClaveDeEmergenciaCortaNoHabilitaNada() => Ejecutar(() =>
        {
            var clave = FijarClave("webmaster");
            BO_DobleFactor.LeerClaveEmergencia = () => "corta-123";
            DesdeIp("203.0.113.9");
            var id = new BO_Usuario().IniciarSesion("webmaster", clave).Usuario.Id;
            Assert.IsFalse(BO_DobleFactor.ClaveEmergenciaConfigurada);
            Assert.IsFalse(new BO_Usuario().AutorizarAltaDobleFactor(id, "corta-123").RequiereSegundoPaso);
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_DobleFactor().PrepararAlta(id, "corta-123"));
        });

        [TestMethod]
        public void M02_AltaDelWebmaster_DesdeElServidor_QuedaComoCritico() => Ejecutar(() =>
        {
            var clave = FijarClave("webmaster");
            BO_DobleFactor.LeerClaveEmergencia = () => null;
            DarDeAlta("webmaster", clave, out var codigos);
            Assert.AreEqual(8, codigos.Count);
            OperarComo("webmaster");
            Assert.IsTrue(BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Seguridad", Severidad = SeveridadBitacora.Critical, TamanioPagina = 50 })
                .Eventos.Any(e => e.Descripcion == "Alta de doble factor del webmaster webmaster desde el servidor (localhost)"));
        });

        // Quien tiene ABM_USUARIO pero no WEBMASTER lo da de alta desde cualquier lado.
        [TestMethod]
        public void M02_AltaDeUnAdministrador_NoNecesitaElServidorNiLaClave() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            BO_DobleFactor.LeerClaveEmergencia = () => null;
            DesdeIp("203.0.113.9");
            Reloj(Base);
            var id = new BO_Usuario().IniciarSesion("admin", clave).Usuario.Id;
            Assert.IsFalse(new BO_DobleFactor().PideClaveEmergencia(id));
            var datos = new BO_DobleFactor().PrepararAlta(id);
            // Un secreto invalido no se acepta.
            Assert.IsFalse(new BO_Usuario().ConfirmarAltaDobleFactor(id, "ABC", "000000", out _).Exito);
            Assert.IsTrue(new BO_Usuario().ConfirmarAltaDobleFactor(id, datos.Secreto, CodigoEn(Totp.DesdeBase32(datos.Secreto), Base), out _).Exito);
        });

        // ---- Script 013 ----

        private static void VolverAntesDel013() =>
            Sql(@"DROP TABLE CodigoRecuperacion; DROP TABLE UsuarioDobleFactor;
                  DELETE FROM DigitoVerificador WHERE Tabla IN ('UsuarioDobleFactor', 'CodigoRecuperacion');
                  ALTER TABLE IntentoLogin DROP CONSTRAINT CK_IntentoLogin_Motivo;
                  ALTER TABLE IntentoLogin ADD CONSTRAINT CK_IntentoLogin_Motivo CHECK (Motivo IN ('CredencialesVacias', 'UsuarioInexistente', 'UsuarioInactivo',
                      'UsuarioBloqueado', 'ContrasenaIncorrecta', 'FilaAlterada', 'IntegridadComprometida', 'IpBloqueada', 'Exitoso'));");

        private const string Esquema = @"SELECT STRING_AGG(CONCAT(TABLE_NAME, '.', COLUMN_NAME, ':', DATA_TYPE, ':', CHARACTER_MAXIMUM_LENGTH, ':', IS_NULLABLE), ',')
                                             WITHIN GROUP (ORDER BY TABLE_NAME, ORDINAL_POSITION)
                                         FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME IN ('UsuarioDobleFactor', 'CodigoRecuperacion')";

        private const string Restricciones = @"SELECT COUNT(*) FROM sys.objects
                                               WHERE parent_object_id IN (OBJECT_ID('UsuarioDobleFactor'), OBJECT_ID('CodigoRecuperacion'))";

        private const string CheckMotivo = "SELECT definition FROM sys.check_constraints WHERE name = 'CK_IntentoLogin_Motivo'";

        [TestMethod]
        public void Script013_SobreUnaBaseAnterior_QuedaComoLaNuevaEsIdempotenteYSinDiferencias() => Ejecutar(() =>
        {
            var esquema = (string)Sql(Esquema);
            var restricciones = (int)Sql(Restricciones);
            var check = (string)Sql(CheckMotivo);
            VolverAntesDel013();
            Assert.IsFalse(((string)Sql(CheckMotivo)).Contains("CodigoDobleFactorIncorrecto"));

            Migracion010Tests.CorrerScript("013_doble_factor.sql");
            Migracion010Tests.CorrerScript("013_doble_factor.sql");

            Assert.AreEqual(esquema, (string)Sql(Esquema));
            Assert.AreEqual(restricciones, (int)Sql(Restricciones));
            Assert.AreEqual(check, (string)Sql(CheckMotivo));
            Assert.AreEqual(2, Contar("DigitoVerificador WHERE Tabla IN ('UsuarioDobleFactor', 'CodigoRecuperacion') AND DVV = 'v2:'"));
            SinDiferencias();

            // Y la app la usa.
            DarDeAlta("admin", FijarClave("admin"), out _);
            SinDiferencias();
        });

        [TestMethod]
        public void Script013_SiLaTablaFueBorradaPorFuera_NoLaRecrea() => Ejecutar(() =>
        {
            DarDeAlta("admin", FijarClave("admin"), out _);
            Sql("DROP TABLE CodigoRecuperacion;");   // el DVV queda: la borraron por fuera
            Assert.ThrowsException<System.Data.SqlClient.SqlException>(() => Migracion010Tests.CorrerScript("013_doble_factor.sql"));
            Assert.AreEqual(0, Contar("sys.tables WHERE name = 'CodigoRecuperacion'"));
        });
    }
}
