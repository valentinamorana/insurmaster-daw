using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Mail;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Correo;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // M-03: alerta por correo ante una incidencia automatica critica.
    [TestClass]
    public class AlertaIncidenciaTests
    {
        private const string Url = "https://insurmaster.example";
        private const string Ip = "203.0.113.77";

        private class Buzon : IServicioCorreo
        {
            public readonly List<MensajeCorreo> Mensajes = new List<MensajeCorreo>();
            public Exception Falla;
            public void Enviar(MensajeCorreo m) { if (Falla != null) throw Falla; Mensajes.Add(m); }
        }

        private static Buzon Preparar()
        {
            var buzon = new Buzon();
            ServicioCorreo.Reemplazo = buzon;
            ServicioCorreo.UrlPublicaReemplazo = Url + "/";
            return buzon;
        }

        private static int? Abrir(string fuente = "Prueba", SeveridadBitacora severidad = SeveridadBitacora.Critical) =>
            BO_Incidencia.RegistrarAutomatica(TipoIncidencia.Seguridad, fuente, severidad, "INCIDENCIA_TIT_BLOQUEO_IP",
                $"IP {Ip} bloqueada: 12 intentos contra operador@cotizador.com");

        private static List<string> Bitacora() =>
            BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Incidencias", TamanioPagina = 200 }).Eventos.Select(e => e.Descripcion).ToList();

        [TestMethod]
        public void M03_UnaCriticaMandaUnSoloCorreo_YLosEventosQueSeSumanNoMandanOtro() => Ejecutar(() =>
        {
            var buzon = Preparar();
            var id = Abrir();
            Assert.AreEqual(id, Abrir());
            Assert.AreEqual(1, buzon.Mensajes.Count);
            Assert.AreEqual(2, (int)Sql("SELECT Ocurrencias FROM Incidencia"));

            var m = buzon.Mensajes[0];
            var numero = (string)Sql("SELECT Numero FROM Incidencia");
            Assert.AreEqual("webmaster@cotizador.com", m.Para);
            StringAssert.Contains(m.Asunto, numero);
            foreach (var parte in new[] { numero, "Seguridad", DateTime.Now.ToString("yyyy/MM/dd ", System.Globalization.CultureInfo.InvariantCulture), Url + "/Incidencias.aspx?id=" + id }) StringAssert.Contains(m.Cuerpo, parte);
            // Ni IP, ni datos personales, ni el detalle.
            foreach (var parte in new[] { Ip, "operador", "@", "intentos" })
                Assert.IsFalse((m.Asunto + m.Cuerpo).Contains(parte), parte);

            Abrir("OtraFuente");   // otra incidencia, otro correo
            Assert.AreEqual(2, buzon.Mensajes.Count);
        });

        [TestMethod]
        public void M03_LasQueNoSonCriticasOConLasAlertasApagadasNoMandanNada() => Ejecutar(() =>
        {
            var buzon = Preparar();
            Assert.IsNotNull(Abrir("A", SeveridadBitacora.Warning));
            Assert.IsNotNull(Abrir("B", SeveridadBitacora.Error));
            FijarConfiguracion("ALERTAS_CORREO", "0");
            Assert.IsNotNull(Abrir("C"));
            Assert.AreEqual(0, buzon.Mensajes.Count);
            FijarConfiguracion("ALERTAS_CORREO", "1");
            Abrir("D");
            Assert.AreEqual(1, buzon.Mensajes.Count);
        });

        [TestMethod]
        public void M03_SiElEnvioFalla_LaIncidenciaSeCreaYElFalloQuedaEnLaBitacora() => Ejecutar(() =>
        {
            Preparar().Falla = new SmtpException("smtp.interno.example rechazo a usuario-secreto");
            Assert.IsNotNull(Abrir());
            Assert.AreEqual(1, Contar("Incidencia"));
            Assert.IsTrue(Bitacora().Any(d => d.StartsWith("No se pudo enviar la alerta de INC-")));
            Assert.IsFalse(Bitacora().Any(d => d.Contains("smtp.interno") || d.Contains("secreto")));
        });

        [TestMethod]
        public void M03_SinUrlPublicaVaSinLink_YSinDestinatariosQuedaEnLaBitacora() => Ejecutar(() =>
        {
            var buzon = Preparar();
            ServicioCorreo.UrlPublicaReemplazo = null;
            Abrir("A");
            Assert.IsFalse(buzon.Mensajes.Single().Cuerpo.Contains("http"));
            Sql("UPDATE Usuario SET Activo = 0 WHERE NombreUsuario = 'webmaster'");
            Assert.IsNotNull(Abrir("B"));
            Assert.AreEqual(1, buzon.Mensajes.Count);
            Assert.IsTrue(Bitacora().Any(d => d.Contains("sin enviar: ningún webmaster")));
        });

        // De punta a punta en modo Carpeta: una fila adulterada deja un .eml de alerta.
        [TestMethod]
        public void M03_LaIntegridadComprometidaDejaElEmlDeAlerta() => Ejecutar(() =>
        {
            Preparar();
            var carpeta = Path.Combine(Path.GetTempPath(), "im-alertas-" + Guid.NewGuid().ToString("N"));
            ServicioCorreo.Reemplazo = new ServicioCorreoCarpeta(carpeta);
            try
            {
                Sql("UPDATE Producto SET Nombre = 'Adulterado' WHERE Id = (SELECT MIN(Id) FROM Producto)");
                VerificadorIntegridad.Verificar();
                VerificadorIntegridad.Verificar();
                var eml = File.ReadAllText(Directory.GetFiles(carpeta, "*.eml").Single());
                StringAssert.Contains(eml, "webmaster@cotizador.com");
                Assert.IsFalse(eml.Contains("Adulterado"));
            }
            finally { if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true); }
        });
    }
}
