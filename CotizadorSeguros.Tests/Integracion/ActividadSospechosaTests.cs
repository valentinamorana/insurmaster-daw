using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-03: deteccion de actividad sospechosa en el login.
    [TestClass]
    public class ActividadSospechosaTests
    {
        private const string IpAtacante = "203.0.113.50";
        private const string OtraIp = "198.51.100.7";

        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        private static ResultadoAcceso Login(string ip, string usuario, string clave)
        {
            DesdeIp(ip);
            return new BO_Usuario().IniciarSesion(usuario, clave);
        }

        // 10 fallos repartidos entre 3 nombres (que no existen: no bloquean cuentas).
        private static void Ataque(string ip, int fallos = 10, int usuarios = 3)
        {
            for (var i = 0; i < fallos; i++) Login(ip, "intruso" + (i % usuarios), "x" + i);
        }

        private static EventoBitacora[] Eventos(SeveridadBitacora severidad) =>
            BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { TipoEvento = TipoEventoBitacora.ActividadSospechosa, Severidad = severidad, TamanioPagina = 100 })
                       .Eventos.ToArray();

        private static string MensajeGenerico() => Login("192.0.2.1", "no-existe-nadie", "x").MensajeError;

        [TestMethod]
        public void RF03_DiezFallosContraTresUsuarios_BloqueaLaIpConEventoCritico() => Ejecutar(() =>
        {
            var clave = FijarClave("supervisor");
            Ataque(IpAtacante);

            Assert.AreEqual(1, Contar("BloqueoIp"));
            var critico = Eventos(SeveridadBitacora.Critical).Single();
            StringAssert.Contains(critico.Descripcion, IpAtacante);
            StringAssert.Contains(critico.Descripcion, "10 intentos fallidos contra 3 usuarios");

            // Con la IP bloqueada, ni la clave correcta entra: mismo mensaje generico,
            // y el intento queda como IpBloqueada sin llegar a buscar al usuario.
            var r = Login(IpAtacante, "supervisor", clave);
            Assert.IsFalse(r.Exito);
            Assert.AreEqual(MensajeGenerico(), r.MensajeError);
            Assert.AreEqual(1, Contar("IntentoLogin WHERE Motivo = 'IpBloqueada' AND UsuarioId IS NULL"));
            Assert.AreEqual(0, Contar("IntentoLogin WHERE Exitoso = 1"));

            // Seguir intentando desde la IP bloqueada no abre otro bloqueo.
            Ataque(IpAtacante);
            Assert.AreEqual(1, Contar("BloqueoIp"));
            Assert.AreEqual(1, Eventos(SeveridadBitacora.Critical).Length);
            SinDiferencias();
        });

        [TestMethod]
        public void RF03_ConLaIpBloqueada_OtraIpSigueEntrando() => Ejecutar(() =>
        {
            var clave = FijarClave("supervisor");
            Ataque(IpAtacante);

            Assert.IsTrue(Login(OtraIp, "supervisor", clave).Exito);
            Assert.IsFalse(Login(IpAtacante, "supervisor", clave).Exito);
            SinDiferencias();
        });

        [TestMethod]
        public void RF03_ElBloqueoVence() => Ejecutar(() =>
        {
            var clave = FijarClave("supervisor");
            Ataque(IpAtacante);
            Assert.IsFalse(Login(IpAtacante, "supervisor", clave).Exito);

            // 14 minutos despues sigue bloqueada; a los 16 (bloqueo de 15) ya no.
            var inicio = DateTime.Now;
            DetectorActividadSospechosa.Ahora = () => inicio.AddMinutes(14);
            Assert.IsFalse(Login(IpAtacante, "supervisor", clave).Exito);
            DetectorActividadSospechosa.Ahora = () => inicio.AddMinutes(16);
            Assert.IsTrue(Login(IpAtacante, "supervisor", clave).Exito);
            SinDiferencias();
        });

        [TestMethod]
        public void RF03_PocosUsuariosOPocosFallos_NoBloquea() => Ejecutar(() =>
        {
            Ataque(IpAtacante, fallos: 12, usuarios: 2);   // muchos fallos, pero solo 2 usuarios
            Ataque(OtraIp, fallos: 9, usuarios: 3);        // 3 usuarios, pero 9 fallos
            Assert.AreEqual(0, Contar("BloqueoIp"));
            Assert.AreEqual(0, Eventos(SeveridadBitacora.Critical).Length);
        });

        // Los fallos fuera de la ventana de 5 minutos no suman.
        [TestMethod]
        public void RF03_FallosFueraDeLaVentana_NoSuman() => Ejecutar(() =>
        {
            var inicio = DateTime.Now;
            DetectorActividadSospechosa.Ahora = () => inicio;
            Ataque(IpAtacante, fallos: 6);
            DetectorActividadSospechosa.Ahora = () => inicio.AddMinutes(6);
            Ataque(IpAtacante, fallos: 6);
            Assert.AreEqual(0, Contar("BloqueoIp"));
        });

        [TestMethod]
        public void RF03_LosUmbralesSeLeenDeConfiguracion() => Ejecutar(() =>
        {
            FijarConfiguracion("SEGURIDAD_IP_FALLOS", "4");
            FijarConfiguracion("SEGURIDAD_IP_USUARIOS", "2");
            FijarConfiguracion("SEGURIDAD_IP_BLOQUEO_MINUTOS", "60");
            Ataque(IpAtacante, fallos: 4, usuarios: 2);
            Assert.AreEqual(1, Contar("BloqueoIp WHERE DATEDIFF(MINUTE, Desde, Hasta) = 60"));

            // Un valor invalido usa el de por defecto.
            FijarConfiguracion("SEGURIDAD_IP_FALLOS", "abc");
            Assert.AreEqual(DetectorActividadSospechosa.FallosIpPorDefecto, DetectorActividadSospechosa.FallosIp);
        });

        [TestMethod]
        public void RF03_ExitoDespuesDeTresFallos_Warning() => Ejecutar(() =>
        {
            var clave = FijarClave("supervisor");
            for (var i = 0; i < 2; i++) Login(OtraIp, "supervisor", "mal" + i);
            Assert.IsTrue(Login(OtraIp, "supervisor", clave).Exito);
            Assert.AreEqual(0, Eventos(SeveridadBitacora.Warning).Length, "2 fallos no alcanzan");

            for (var i = 0; i < 3; i++) Login(OtraIp, "supervisor", "mal" + i);   // queda bloqueado
            OperarComo("webmaster");
            new BO_Usuario().DesbloquearManual((int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'supervisor'"));
            Assert.IsTrue(Login(OtraIp, "supervisor", clave).Exito);

            var aviso = Eventos(SeveridadBitacora.Warning).Single();
            StringAssert.Contains(aviso.Descripcion, "Login exitoso de supervisor después de 3 intentos fallidos");
            SinDiferencias();
        });

        [TestMethod]
        public void RF03_NombreConPatronDeInyeccion_Warning() => Ejecutar(() =>
        {
            var r = Login(OtraIp, "admin' OR 1=1 --", "x");
            Assert.IsFalse(r.Exito);
            Assert.AreEqual(MensajeGenerico(), r.MensajeError);
            var aviso = Eventos(SeveridadBitacora.Warning).Single();
            StringAssert.Contains(aviso.Descripcion, "Posible intento de inyección");
            Assert.AreEqual(TipoEventoBitacora.ActividadSospechosa, aviso.TipoEvento);
            SinDiferencias();
        });

        [TestMethod]
        public void RF03_PatronesDeInyeccion()
        {
            foreach (var s in new[] { "a'b", "admin--", "x; DROP TABLE Usuario", "/* c */", "x OR 1=1", "x or '1'='1", "1 UNION SELECT NombreUsuario", "1 union all select 2" })
                Assert.IsTrue(DetectorActividadSospechosa.PareceInyeccion(s), s);
            foreach (var s in new[] { "operador", "juan.perez", "maria-gonzalez", "user_01", "ORLANDO", "union", "", null })
                Assert.IsFalse(DetectorActividadSospechosa.PareceInyeccion(s), s ?? "null");
        }

        [TestMethod]
        public void RF03_ElWebmasterVeYLevantaElBloqueo() => Ejecutar(() =>
        {
            var clave = FijarClave("supervisor");
            Ataque(IpAtacante);

            OperarComo("admin");
            Assert.ThrowsException<ExcepcionNegocio>(() => DetectorActividadSospechosa.ListarBloqueos());

            OperarComo("webmaster");
            var bloqueo = DetectorActividadSospechosa.ListarBloqueos().Single();
            Assert.AreEqual(IpAtacante, bloqueo.Ip);
            DetectorActividadSospechosa.Indicadores(out var sospechosos, out var ips);
            Assert.AreEqual(1, ips);
            Assert.IsTrue(sospechosos >= 1);

            DetectorActividadSospechosa.LevantarBloqueo(bloqueo.Id);
            Assert.AreEqual("webmaster", DetectorActividadSospechosa.ListarBloqueos().Single().NombreLevantadoPor);
            Assert.ThrowsException<ExcepcionNegocio>(() => DetectorActividadSospechosa.LevantarBloqueo(bloqueo.Id));
            StringAssert.Contains(BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Seguridad", TamanioPagina = 100 })
                .Eventos.First().Descripcion, "Bloqueo de IP #" + bloqueo.Id + " levantado por webmaster");

            Assert.IsTrue(Login(IpAtacante, "supervisor", clave).Exito);
            SinDiferencias();
        });

        // Una fila de BloqueoIp adulterada (por ejemplo, adelantar Hasta para liberar la
        // IP) la detecta la verificacion de integridad.
        [TestMethod]
        public void RF03_BloqueoIpAdulterado_LoDetectaLaIntegridad() => Ejecutar(() =>
        {
            Ataque(IpAtacante);
            Sql("UPDATE BloqueoIp SET Hasta = Desde");
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "BloqueoIp"));
        });
    }
}
