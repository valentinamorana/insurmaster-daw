using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-01: bloqueo y desbloqueo manual de cuentas por el webmaster.
    [TestClass]
    public class SeguridadUsuariosTests
    {
        private static int IdDe(string usuario) => (int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'");

        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        private static EventoBitacora UltimoEventoSeguridad()
        {
            OperarComo("webmaster");
            return BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Seguridad", TamanioPagina = 1 }).Eventos.FirstOrDefault();
        }

        [TestMethod]
        public void RF01_WebmasterBloqueaAlOperador_NoEntraConElMensajeGenericoYQuedaEnBitacora() => Ejecutar(() =>
        {
            var clave = FijarClave("operador");
            OperarComo("webmaster");

            new BO_Usuario().BloquearManual(IdDe("operador"), "Sospecha de cuenta comprometida");

            Assert.IsTrue((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador'"));
            Assert.IsTrue((bool)Sql("SELECT BloqueoManual FROM Usuario WHERE NombreUsuario = 'operador'"));

            var evento = UltimoEventoSeguridad();
            Assert.IsNotNull(evento);
            Assert.AreEqual(TipoEventoBitacora.Modificacion, evento.TipoEvento);
            Assert.AreEqual(SeveridadBitacora.Warning, evento.Severidad);
            StringAssert.Contains(evento.Descripcion, "operador");
            StringAssert.Contains(evento.Descripcion, "webmaster");
            StringAssert.Contains(evento.Descripcion, "Sospecha de cuenta comprometida");

            // Con la contrasena correcta: el mismo mensaje que con una incorrecta.
            var login = new BO_Usuario().IniciarSesion("operador", clave);
            Assert.IsFalse(login.Exito);
            Assert.AreEqual(new BO_Usuario().IniciarSesion("no-existe", "x").MensajeError, login.MensajeError);
            Assert.AreEqual(new BO_Usuario().IniciarSesion("operador", "otra-cosa").MensajeError, login.MensajeError);

            SinDiferencias();
        });

        [TestMethod]
        public void RF01_Desbloquear_ReiniciaIntentosQuedaEnBitacoraYVuelveAEntrar() => Ejecutar(() =>
        {
            var clave = FijarClave("operador");
            new BO_Usuario().IniciarSesion("operador", "mal-1");
            OperarComo("webmaster");
            new BO_Usuario().BloquearManual(IdDe("operador"), "Prueba");

            new BO_Usuario().DesbloquearManual(IdDe("operador"));

            Assert.IsFalse((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador'"));
            Assert.IsFalse((bool)Sql("SELECT BloqueoManual FROM Usuario WHERE NombreUsuario = 'operador'"));
            Assert.AreEqual(0, (int)Sql("SELECT IntentosFallidos FROM Usuario WHERE NombreUsuario = 'operador'"));
            var evento = UltimoEventoSeguridad();
            StringAssert.Contains(evento.Descripcion, "Desbloqueo");
            StringAssert.Contains(evento.Descripcion, "webmaster");
            SinDiferencias();

            Assert.IsTrue(new BO_Usuario().IniciarSesion("operador", clave).Exito);
        });

        [TestMethod]
        public void RF01_DesbloquearUnBloqueoPorIntentos_LoHaceElWebmaster() => Ejecutar(() =>
        {
            FijarClave("operador");
            for (var i = 0; i < 3; i++) new BO_Usuario().IniciarSesion("operador", "mal");
            Assert.IsTrue((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador'"));

            OperarComo("webmaster");
            new BO_Usuario().DesbloquearManual(IdDe("operador"));

            Assert.AreEqual(0, (int)Sql("SELECT IntentosFallidos FROM Usuario WHERE NombreUsuario = 'operador'"));
            SinDiferencias();
        });

        [TestMethod]
        public void RF01_MotivoObligatorioYConLargoMaximo() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            var bo = new BO_Usuario();
            var id = IdDe("operador");
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.BloquearManual(id, null));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.BloquearManual(id, "   "));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.BloquearManual(id, new string('x', BO_Usuario.MaxLargoMotivoBloqueo + 1)));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.BloquearManual(id, "con\0control"));
            Assert.IsFalse((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador'"));

            bo.BloquearManual(id, new string('x', BO_Usuario.MaxLargoMotivoBloqueo));
            Assert.IsTrue((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador'"));
        });

        // Permisos en la BO: el administrador (ABM_USUARIO, sin BLOQUEAR_USUARIO) no
        // puede bloquear, y su Desbloquear no levanta un bloqueo manual.
        [TestMethod]
        public void RF01_ElAdministradorNoBloqueaNiLevantaUnBloqueoManual() => Ejecutar(() =>
        {
            OperarComo("admin");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Usuario().BloquearManual(IdDe("operador"), "x"));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Usuario().DesbloquearManual(IdDe("operador")));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Usuario().ListarParaSeguridad());

            OperarComo("webmaster");
            new BO_Usuario().BloquearManual(IdDe("operador"), "Prueba");

            OperarComo("admin");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Usuario().Desbloquear(IdDe("operador")));
            Assert.IsTrue((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador'"));
        });

        // La patente es del Webmaster y no del Administrador (separacion de funciones),
        // y el webmaster sigue sin ABM_USUARIO.
        [TestMethod]
        public void RF01_PatenteSembradaSoloEnLaFamiliaWebmaster() => Ejecutar(() =>
        {
            Assert.AreEqual("Webmaster", (string)Sql(@"
                SELECT STRING_AGG(f.Nombre, ',') FROM FamiliaHijo fh
                JOIN Componente f ON f.Id = fh.FamiliaId
                JOIN Componente p ON p.Id = fh.HijoId
                WHERE p.Codigo = 'BLOQUEAR_USUARIO'"));
            Assert.AreEqual(0, (int)Sql(@"
                SELECT COUNT(*) FROM FamiliaHijo fh
                JOIN Componente f ON f.Id = fh.FamiliaId
                JOIN Componente p ON p.Id = fh.HijoId
                WHERE f.Nombre = 'Webmaster' AND p.Codigo = 'ABM_USUARIO'"));
        });

        [TestMethod]
        public void RF01_NadiePuedeBloquearse() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Usuario().BloquearManual(IdDe("webmaster"), "x"));
            Assert.IsFalse((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'webmaster'"));
        });

        // Quien tiene BLOQUEAR_USUARIO sin ser webmaster no puede dejar al sistema sin
        // ningun webmaster activo.
        [TestMethod]
        public void RF01_NoSeBloqueaAlUltimoWebmasterActivo() => Ejecutar(() =>
        {
            AsignarPatente("supervisor", "BLOQUEAR_USUARIO");
            OperarComo("supervisor");

            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Usuario().BloquearManual(IdDe("webmaster"), "x"));
            Assert.IsFalse((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'webmaster'"));

            // Con otro webmaster activo, si.
            AsignarPatente("admin", "WEBMASTER");
            new BO_Usuario().BloquearManual(IdDe("webmaster"), "Prueba");
            Assert.IsTrue((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'webmaster'"));
            SinDiferencias();
        });

        // A diferencia del bloqueo por intentos de una cuenta de administracion, el
        // manual no se levanta solo a los 2 minutos.
        [TestMethod]
        public void RF01_ElBloqueoManualNoVence() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            OperarComo("webmaster");
            new BO_Usuario().BloquearManual(IdDe("admin"), "Prueba");
            // FechaModificacion no integra el DVH.
            Sql("UPDATE Usuario SET FechaModificacion = DATEADD(HOUR, -5, GETDATE()) WHERE NombreUsuario = 'admin'");

            Assert.IsFalse(new BO_Usuario().IniciarSesion("admin", clave).Exito);
            Assert.IsTrue((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'admin'"));
        });

        // Control del caso que si vence, para que la prueba anterior no pase por otro motivo.
        [TestMethod]
        public void RF01_ElBloqueoPorIntentosDeUnAdministradorSiVence() => Ejecutar(() =>
        {
            var clave = FijarClave("admin");
            for (var i = 0; i < 3; i++) new BO_Usuario().IniciarSesion("admin", "mal");
            Sql("UPDATE Usuario SET FechaModificacion = DATEADD(HOUR, -5, GETDATE()) WHERE NombreUsuario = 'admin'");

            // M-02: la contrasena correcta lo lleva al segundo paso (ya no esta bloqueado).
            var r = new BO_Usuario().IniciarSesion("admin", clave);
            Assert.IsTrue(r.RequiereSegundoPaso, r.MensajeError);
            Assert.IsFalse((bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'admin'"));
        });

        // Un bloqueo manual que se "borra" por SQL (BloqueoManual = 0 para que venza
        // solo) lo detecta la verificacion de integridad.
        [TestMethod]
        public void RF01_SacarElBloqueoManualPorSql_SeDetecta() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            new BO_Usuario().BloquearManual(IdDe("operador"), "Prueba");
            Sql("UPDATE Usuario SET BloqueoManual = 0 WHERE NombreUsuario = 'operador'");

            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla.StartsWith("Usuario")));
        });

        [TestMethod]
        public void RF01_BloquearCambiaLaVersionDeSeguridad() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            var antes = VersionSeguridad.Actual;
            new BO_Usuario().BloquearManual(IdDe("operador"), "Prueba");
            Assert.AreNotEqual(antes, VersionSeguridad.Actual);
        });
    }
}
