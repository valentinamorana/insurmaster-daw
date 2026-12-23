using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Correo;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-07: recuperacion de contrasena por correo.
    [TestClass]
    public class RecuperacionClaveTests
    {
        private const string Url = "https://insurmaster.example/RestablecerClave.aspx";

        private static string SinDiferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        // Correos a una carpeta temporal propia de la prueba; sin espera minima.
        private static string Preparar()
        {
            var carpeta = Path.Combine(Path.GetTempPath(), "im-correos-" + Guid.NewGuid().ToString("N"));
            ServicioCorreo.Reemplazo = new ServicioCorreoCarpeta(carpeta);
            BO_RecuperacionClave.DuracionMinima = TimeSpan.Zero;
            DesdeIp("192.0.2.10");
            return carpeta;
        }

        private static string[] Correos(string carpeta) =>
            Directory.Exists(carpeta) ? Directory.GetFiles(carpeta, "*.eml") : new string[0];

        // El link del ultimo .eml (el cuerpo va en quoted-printable o base64: se decodifica).
        private static string Token(string carpeta)
        {
            var eml = Correos(carpeta).OrderBy(File.GetCreationTimeUtc).Last();
            var texto = LeerCuerpo(File.ReadAllText(eml));
            var m = Regex.Match(texto, @"RestablecerClave\.aspx\?t=([A-Za-z0-9_\-]{43})");
            Assert.IsTrue(m.Success, "El correo no tiene el link: " + texto);
            return m.Groups[1].Value;
        }

        private static string LeerCuerpo(string eml)
        {
            var partes = eml.Split(new[] { "\r\n\r\n" }, 2, StringSplitOptions.None);
            var cabecera = partes[0];
            var cuerpo = partes.Length > 1 ? partes[1] : "";
            if (cabecera.IndexOf("Content-Transfer-Encoding: base64", StringComparison.OrdinalIgnoreCase) >= 0)
                return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(Regex.Replace(cuerpo, @"\s", "")));
            if (cabecera.IndexOf("quoted-printable", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                cuerpo = Regex.Replace(cuerpo, "=\r\n", "");
                var bytes = new System.Collections.Generic.List<byte>();
                for (var i = 0; i < cuerpo.Length; i++)
                {
                    if (cuerpo[i] == '=' && i + 2 < cuerpo.Length && Uri.IsHexDigit(cuerpo[i + 1]) && Uri.IsHexDigit(cuerpo[i + 2]))
                    { bytes.Add(Convert.ToByte(cuerpo.Substring(i + 1, 2), 16)); i += 2; }
                    else bytes.Add((byte)cuerpo[i]);
                }
                return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
            }
            return cuerpo;
        }

        private static ResultadoAcceso Login(string usuario, string clave)
        {
            DesdeIp("192.0.2.10");
            return new BO_Usuario().IniciarSesion(usuario, clave);
        }

        [TestMethod]
        public void RF07_ConLaCarpeta_SeGeneraUnEmlConElLink_QueSirveUnaSolaVez() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var anterior = FijarClave("operador");

            var mensaje = new BO_RecuperacionClave().Solicitar("operador", Url);
            Assert.AreEqual(1, Correos(carpeta).Length);
            var eml = File.ReadAllText(Correos(carpeta)[0]);
            StringAssert.Contains(eml, "operador@cotizador.com");
            var token = Token(carpeta);

            // En la base solo el hash, nunca el token; y la bitacora tampoco lo tiene.
            Assert.AreEqual(0, Contar($"RecuperacionClave WHERE TokenHash = '{token}'"));
            Assert.AreEqual(1, Contar($"RecuperacionClave WHERE TokenHash = '{BO_RecuperacionClave.Hash(token)}'"));
            Assert.IsFalse(BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { TamanioPagina = 500 }).Eventos.Any(e => (e.Descripcion ?? "").Contains(token)));

            var bo = new BO_RecuperacionClave();
            Assert.IsTrue(bo.TokenVigente(token));
            bo.Restablecer(token, "Nueva.Clave1");
            Assert.IsFalse(bo.TokenVigente(token));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Restablecer(token, "Otra.Clave2"));

            // La vieja ya no entra y la nueva si.
            Assert.IsFalse(Login("operador", anterior).Exito);
            Assert.IsTrue(Login("operador", "Nueva.Clave1").Exito);
            Assert.AreEqual("", SinDiferencias());
            Assert.AreEqual(new BO_RecuperacionClave().Solicitar("no-existe", Url), mensaje);
        });

        [TestMethod]
        public void RF07_ElLinkVenceALos30Minutos() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var reloj = DateTime.Now;
            BO_RecuperacionClave.Ahora = () => reloj;
            new BO_RecuperacionClave().Solicitar("operador", Url);
            var token = Token(carpeta);

            reloj = reloj.AddMinutes(29);
            Assert.IsTrue(new BO_RecuperacionClave().TokenVigente(token));
            reloj = reloj.AddMinutes(1);
            Assert.IsFalse(new BO_RecuperacionClave().TokenVigente(token));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_RecuperacionClave().Restablecer(token, "Nueva.Clave1"));
            Assert.AreEqual(0, Contar("RecuperacionClave WHERE Usado = 1"));
        });

        [TestMethod]
        public void RF07_ElVencimientoSeConfigura() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            FijarConfiguracion("RECUPERACION_MINUTOS", "10");
            var reloj = DateTime.Now;
            BO_RecuperacionClave.Ahora = () => reloj;
            new BO_RecuperacionClave().Solicitar("operador", Url);
            var token = Token(carpeta);
            StringAssert.Contains(LeerCuerpo(File.ReadAllText(Correos(carpeta)[0])), "10");

            reloj = reloj.AddMinutes(11);
            Assert.IsFalse(new BO_RecuperacionClave().TokenVigente(token));

            // Un valor fuera de rango vuelve al de fabrica.
            FijarConfiguracion("RECUPERACION_MINUTOS", "1");
            Assert.AreEqual(30, BO_RecuperacionClave.MinutosVencimiento());
        });

        [TestMethod]
        public void RF07_UnUsuarioInexistenteRecibeLaMismaRespuesta_YNoSeEnviaNada() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var bo = new BO_RecuperacionClave();
            var existe = bo.Solicitar("operador", Url);
            var noExiste = bo.Solicitar("fulano", Url);
            var correoInexistente = bo.Solicitar("nadie@ejemplo.com", Url);
            var vacio = bo.Solicitar("   ", Url);

            Assert.AreEqual(existe, noExiste);
            Assert.AreEqual(existe, correoInexistente);
            Assert.AreEqual(existe, vacio);
            Assert.AreEqual(1, Correos(carpeta).Length);
            Assert.AreEqual(1, Contar("RecuperacionClave"));
        });

        [TestMethod]
        public void RF07_SeBuscaTambienPorCorreo() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            new BO_RecuperacionClave().Solicitar("SUPERVISOR@cotizador.com", Url);
            Assert.AreEqual(1, Correos(carpeta).Length);
            StringAssert.Contains(File.ReadAllText(Correos(carpeta)[0]), "supervisor@cotizador.com");
        });

        [TestMethod]
        public void RF07_LaRespuestaTardaLoMismoExistaONoElUsuario() => Ejecutar(() =>
        {
            Preparar();
            BO_RecuperacionClave.DuracionMinima = TimeSpan.FromMilliseconds(600);
            var bo = new BO_RecuperacionClave();
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            bo.Solicitar("no-existe", Url);
            var inexistente = reloj.ElapsedMilliseconds;
            reloj.Restart();
            bo.Solicitar("operador", Url);
            var existente = reloj.ElapsedMilliseconds;
            Assert.IsTrue(inexistente >= 600 && existente >= 600, $"{inexistente} ms / {existente} ms");
        });

        [TestMethod]
        public void RF07_ElCuartoPedidoEnUnaHoraSeRechaza() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var reloj = DateTime.Now;
            BO_RecuperacionClave.Ahora = () => reloj;
            var bo = new BO_RecuperacionClave();
            for (var i = 0; i < 4; i++) bo.Solicitar("operador", Url);
            Assert.AreEqual(3, Correos(carpeta).Length);
            Assert.AreEqual(3, Contar("RecuperacionClave"));

            // Pasada la hora se puede pedir otra vez.
            reloj = reloj.AddMinutes(61);
            bo.Solicitar("operador", Url);
            Assert.AreEqual(4, Correos(carpeta).Length);
        });

        [TestMethod]
        public void RF07_DesdeUnaIpBloqueadaNoSeEnviaNada() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            for (var i = 0; i < 10; i++)
            {
                DesdeIp("203.0.113.50");
                new BO_Usuario().IniciarSesion("intruso" + (i % 3), "x" + i);
            }
            DesdeIp("203.0.113.50");
            new BO_RecuperacionClave().Solicitar("operador", Url);
            // El unico correo es la alerta de M-03 por el bloqueo de la IP, a los webmasters.
            var eml = File.ReadAllText(Correos(carpeta).Single());
            StringAssert.Contains(eml, "webmaster@cotizador.com");
            Assert.IsFalse(LeerCuerpo(eml).Contains("RestablecerClave"));
            Assert.AreEqual(0, Contar("RecuperacionClave"));
        });

        [TestMethod]
        public void RF07_ElRestablecimientoExigeLaPolitica_SinGastarElLink() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var bo = new BO_RecuperacionClave();
            bo.Solicitar("operador", Url);
            var token = Token(carpeta);
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Restablecer(token, "corta"));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Restablecer(token, "sinmayusculas1!"));
            Assert.IsTrue(bo.TokenVigente(token));
            bo.Restablecer(token, "Valida.Clave9");
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Restablecer("x", "Valida.Clave9"));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Restablecer(BO_RecuperacionClave.NuevoToken(), "Valida.Clave9"));
        });

        [TestMethod]
        public void RF07_ElRestablecimientoLevantaElBloqueoAutomatico_YNoElManual() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var clave = FijarClave("operador");
            for (var i = 0; i < 3; i++) Login("operador", "mala" + i);
            Assert.IsFalse(Login("operador", clave).Exito);
            Assert.AreEqual(1, Contar("Usuario WHERE NombreUsuario = 'operador' AND Bloqueado = 1 AND BloqueoManual = 0"));

            var bo = new BO_RecuperacionClave();
            bo.Solicitar("operador", Url);
            bo.Restablecer(Token(carpeta), "Nueva.Clave1");
            Assert.AreEqual(1, Contar("Usuario WHERE NombreUsuario = 'operador' AND Bloqueado = 0 AND IntentosFallidos = 0"));
            Assert.IsTrue(Login("operador", "Nueva.Clave1").Exito);

            // Bloqueo manual del webmaster: la contrasena cambia pero sigue bloqueado.
            OperarComo("webmaster");
            new BO_Usuario().BloquearManual((int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'operador2'"), "Prueba");
            DesdeIp("192.0.2.10");
            bo.Solicitar("operador2", Url);
            bo.Restablecer(Token(carpeta), "Nueva.Clave2");
            Assert.AreEqual(1, Contar("Usuario WHERE NombreUsuario = 'operador2' AND Bloqueado = 1 AND BloqueoManual = 1"));
            Assert.IsFalse(Login("operador2", "Nueva.Clave2").Exito);
            Assert.AreEqual("", SinDiferencias());
        });

        [TestMethod]
        public void RF07_AlRestablecer_LosOtrosLinksPendientesDejanDeServir() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var bo = new BO_RecuperacionClave();
            bo.Solicitar("operador", Url);
            var primero = Token(carpeta);
            System.Threading.Thread.Sleep(20);
            bo.Solicitar("operador", Url);
            var segundo = Token(carpeta);
            Assert.AreNotEqual(primero, segundo);

            bo.Restablecer(segundo, "Nueva.Clave1");
            Assert.IsFalse(bo.TokenVigente(primero));
            Assert.AreEqual("", SinDiferencias());
        });

        [TestMethod]
        public void RF07_LaBitacoraRegistraElPedidoElEnvioYElCambio() => Ejecutar(() =>
        {
            var carpeta = Preparar();
            var bo = new BO_RecuperacionClave();
            bo.Solicitar("operador", Url);
            bo.Restablecer(Token(carpeta), "Nueva.Clave1");
            var textos = BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { TamanioPagina = 500 }).Eventos.Select(e => e.Descripcion).ToList();
            Assert.IsTrue(textos.Any(t => t.StartsWith("Recuperación de contraseña pedida para operador")));
            Assert.IsTrue(textos.Any(t => t.StartsWith("Correo de recuperación de contraseña enviado a operador")));
            Assert.IsTrue(textos.Any(t => t.StartsWith("Contraseña de operador restablecida por recuperación")));
        });

        [TestMethod]
        public void RF07_ElToken_EsAleatorioYDe43Caracteres() => Ejecutar(() =>
        {
            var tokens = Enumerable.Range(0, 50).Select(_ => BO_RecuperacionClave.NuevoToken()).ToList();
            Assert.AreEqual(50, tokens.Distinct().Count());
            Assert.IsTrue(tokens.All(BO_RecuperacionClave.FormatoValido));
        });
    }
}
