using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Correo;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // M-07: envio por SMTP contra un servidor falso en 127.0.0.1 (nada sale de la maquina).
    [TestClass]
    public class CorreoTests
    {
        private const string Clave = "clave-ficticia-123";

        // Lo minimo de SMTP para que SmtpClient entregue un mensaje. "rechazo": respuesta al
        // comando indicado, para simular fallas.
        private sealed class SmtpFalso : IDisposable
        {
            private readonly TcpListener _escucha = new TcpListener(IPAddress.Loopback, 0);
            public readonly List<string> Mensajes = new List<string>();
            public readonly List<string> Comandos = new List<string>();
            private readonly string _comando, _respuesta;
            public int Puerto => ((IPEndPoint)_escucha.LocalEndpoint).Port;

            public SmtpFalso(string comando = null, string respuesta = null)
            {
                _comando = comando; _respuesta = respuesta;
                _escucha.Start();
                new Thread(Atender) { IsBackground = true }.Start();
            }

            private void Atender()
            {
                try
                {
                    while (true)
                        using (var c = _escucha.AcceptTcpClient())
                        using (var r = new StreamReader(c.GetStream(), Encoding.ASCII))
                        using (var w = new StreamWriter(c.GetStream(), Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true })
                            Conversar(r, w);
                }
                catch (Exception ex) when (ex is SocketException || ex is IOException || ex is ObjectDisposedException) { }
            }

            private void Conversar(StreamReader r, StreamWriter w)
            {
                w.WriteLine("220 falso");
                string linea;
                while ((linea = r.ReadLine()) != null)
                {
                    Comandos.Add(linea);
                    var verbo = linea.Split(' ')[0].ToUpperInvariant();
                    if (verbo == _comando) { w.WriteLine(_respuesta); continue; }
                    // SmtpClient no corta si le rechazan la clave: sigue, y el servidor le contesta
                    // 530 al primer comando (como Gmail).
                    if (verbo == "MAIL" && _comando == "AUTH") { w.WriteLine("530 5.7.0 dato-interno"); continue; }
                    switch (verbo)
                    {
                        case "EHLO": w.WriteLine("250-falso"); w.WriteLine("250 AUTH LOGIN"); break;
                        case "AUTH":
                            // AUTH LOGIN <usuario>: falta la clave.
                            w.WriteLine("334 UGFzc3dvcmQ6");
                            Comandos.Add("CLAVE " + Encoding.UTF8.GetString(Convert.FromBase64String(r.ReadLine() ?? "")));
                            w.WriteLine("235 ok");
                            break;
                        case "DATA":
                            w.WriteLine("354 dale");
                            var datos = new StringBuilder();
                            while ((linea = r.ReadLine()) != null && linea != ".") datos.Append(linea).Append("\r\n");
                            Mensajes.Add(datos.ToString());
                            w.WriteLine("250 ok");
                            break;
                        case "QUIT": w.WriteLine("221 chau"); return;
                        default: w.WriteLine("250 ok"); break;
                    }
                }
            }

            public void Dispose() => _escucha.Stop();
        }

        // El servicio SMTP real, configurado por variables de entorno; las repone al terminar.
        private static void ConSmtp(int puerto, Action accion, string host = "127.0.0.1", string clave = Clave)
        {
            var variables = new Dictionary<string, string>
            {
                [ServicioCorreo.VarModo] = "Smtp", [ServicioCorreo.VarHost] = host, [ServicioCorreo.VarPuerto] = puerto.ToString(),
                [ServicioCorreo.VarSsl] = "false", [ServicioCorreo.VarUsuario] = "usuario-ficticio", [ServicioCorreo.VarClave] = clave,
                [ServicioCorreo.VarRemitente] = "remitente@insurmaster.example"
            };
            var antes = variables.Keys.ToDictionary(k => k, Environment.GetEnvironmentVariable);
            ServicioCorreo.Reemplazo = null;
            ServicioCorreo.UrlPublicaReemplazo = "https://insurmaster.example";
            try
            {
                foreach (var v in variables) Environment.SetEnvironmentVariable(v.Key, v.Value);
                accion();
            }
            finally { foreach (var v in antes) Environment.SetEnvironmentVariable(v.Key, v.Value); }
        }

        private static string Cuerpo(string mensaje)
        {
            var partes = mensaje.Split(new[] { "\r\n\r\n" }, 2, StringSplitOptions.None);
            if (partes[0].IndexOf("base64", StringComparison.OrdinalIgnoreCase) >= 0 && partes[0].Contains("Content-Transfer-Encoding: base64"))
                return Encoding.UTF8.GetString(Convert.FromBase64String(Regex.Replace(partes[1], @"\s", "")));
            var t = Regex.Replace(partes[1], "=\r\n", "");
            return Encoding.UTF8.GetString(Encoding.GetEncoding("iso-8859-1").GetBytes(
                Regex.Replace(t, "=([0-9A-F]{2})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString())));
        }

        private static List<string> Bitacora(string modulo) =>
            BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = modulo, TamanioPagina = 200 }).Eventos.Select(e => e.Descripcion).ToList();

        [TestMethod]
        public void M07_ElCorreoDePruebaSalePorSmtpConLasVariablesDeEntorno() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            using (var smtp = new SmtpFalso())
                ConSmtp(smtp.Puerto, () =>
                {
                    StringAssert.Contains(BO_CorreoPrueba.Enviar(), "webmaster@cotizador.com");
                    StringAssert.Contains(smtp.Mensajes.Single(), "From: remitente@insurmaster.example");
                    StringAssert.Contains(smtp.Mensajes.Single(), "To: webmaster@cotizador.com");
                    StringAssert.Contains(Cuerpo(smtp.Mensajes.Single()), "correo de prueba");
                    CollectionAssert.Contains(smtp.Comandos, "CLAVE " + Clave);
                });
            CollectionAssert.Contains(Bitacora("Configuracion"), "Correo de prueba enviado");
        });

        [TestMethod]
        public void M07_ElDeRecuperacionYElDeAlertaSeArmanBien() => Ejecutar(() =>
        {
            BO_RecuperacionClave.DuracionMinima = TimeSpan.Zero;
            DesdeIp("192.0.2.10");
            using (var smtp = new SmtpFalso())
                ConSmtp(smtp.Puerto, () =>
                {
                    new BO_RecuperacionClave().Solicitar("operador", "https://insurmaster.example/RestablecerClave.aspx");
                    var recuperacion = smtp.Mensajes.Single();
                    StringAssert.Contains(recuperacion, "To: operador@cotizador.com");
                    StringAssert.Matches(Cuerpo(recuperacion), new Regex(@"https://insurmaster\.example/RestablecerClave\.aspx\?t=[\w-]{43}\r\n"));

                    var id = BO_Incidencia.RegistrarAutomatica(TipoIncidencia.Integridad, "Prueba", SeveridadBitacora.Critical, "INCIDENCIA_TIT_INTEGRIDAD", "detalle interno");
                    var alerta = smtp.Mensajes.Last();
                    Assert.AreEqual(2, smtp.Mensajes.Count);
                    StringAssert.Contains(alerta, "To: webmaster@cotizador.com");
                    StringAssert.Contains(Cuerpo(alerta), "https://insurmaster.example/Incidencias.aspx?id=" + id);
                    Assert.IsFalse(Cuerpo(alerta).Contains("detalle interno"));
                });
        });

        [TestMethod]
        public void M07_SiElServidorNoResponde_LosFlujosSiguen() => Ejecutar(() =>
        {
            BO_RecuperacionClave.DuracionMinima = TimeSpan.Zero;
            DesdeIp("192.0.2.10");
            int puertoCerrado;
            using (var smtp = new SmtpFalso()) puertoCerrado = smtp.Puerto;
            ConSmtp(puertoCerrado, () =>
            {
                var mensaje = new BO_RecuperacionClave().Solicitar("operador", "https://insurmaster.example/RestablecerClave.aspx");
                Assert.AreEqual(new BO_RecuperacionClave().Solicitar("no-existe", "https://x.example"), mensaje);
                Assert.IsNotNull(BO_Incidencia.RegistrarAutomatica(TipoIncidencia.Integridad, "Prueba", SeveridadBitacora.Critical, "INCIDENCIA_TIT_INTEGRIDAD", "detalle"));
                Assert.IsTrue(Bitacora("Incidencias").Any(d => d.StartsWith("No se pudo enviar la alerta")));

                OperarComo("webmaster");
                var ex = Assert.ThrowsException<ExcepcionNegocio>(() => BO_CorreoPrueba.Enviar());
                Assert.AreEqual(TraduccionesSemilla.TextoDeFabrica("CORREOPRUEBA_ERR_CONEXION", "es"), ex.Message);
            });
        });

        // El motivo es claro y no trae la clave, el usuario, el servidor ni lo que contesto.
        [TestMethod]
        public void M07_CadaFallaTieneSuMensaje_SinDatosInternos() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            void Falla(string motivo, string comando, string respuesta, string host = "127.0.0.1", string clave = Clave)
            {
                using (var smtp = new SmtpFalso(comando, respuesta))
                    ConSmtp(smtp.Puerto, () =>
                    {
                        var ex = Assert.ThrowsException<ExcepcionNegocio>(() => BO_CorreoPrueba.Enviar(), motivo);
                        Assert.AreEqual(TraduccionesSemilla.TextoDeFabrica("CORREOPRUEBA_ERR_" + motivo, "es"), ex.Message);
                    }, host, clave);
            }
            Falla("CREDENCIALES", "MAIL", "530 5.7.0 dato-interno");
            Falla("CREDENCIALES", "AUTH", "535 5.7.8 dato-interno");
            Falla("DESTINATARIO", "RCPT", "550 dato-interno");
            Falla("ENVIO", "DATA", "554 dato-interno");
            Falla("CONFIGURACION", null, null, host: "");
            Falla("CONFIGURACION", null, null, clave: "");

            var eventos = Bitacora("Configuracion").Where(d => d.StartsWith("Correo de prueba")).ToList();
            Assert.AreEqual(6, eventos.Count);
            foreach (var secreto in new[] { Clave, "usuario-ficticio", "127.0.0.1", "dato-interno" })
                Assert.IsFalse(eventos.Any(d => d.Contains(secreto)), secreto);
        });

        [TestMethod]
        public void M07_SoloElWebmaster_YASuPropioEmail() => Ejecutar(() =>
        {
            foreach (var usuario in new[] { "admin", "supervisor", "operador" })
            {
                OperarComo(usuario);
                Assert.ThrowsException<ExcepcionNegocio>(() => BO_CorreoPrueba.Enviar(), usuario);
            }
        });

        // Repo publico: nada del servidor de correo en el Web.config.
        [TestMethod]
        public void M07_ElWebConfigNoTieneNadaDelServidorDeCorreo()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "CotizadorSeguros.GUI"))) dir = dir.Parent;
            foreach (var archivo in Directory.GetFiles(Path.Combine(dir.FullName, "CotizadorSeguros.GUI"), "Web*.config"))
            {
                var xml = System.Xml.Linq.XDocument.Load(archivo);
                Assert.IsFalse(xml.Descendants().Any(e => e.Name.LocalName == "mailSettings"), archivo);
                foreach (var add in xml.Descendants("add").Where(e => ((string)e.Attribute("key") ?? "").IndexOf("smtp", StringComparison.OrdinalIgnoreCase) >= 0
                                                                     || ((string)e.Attribute("key") ?? "").StartsWith("Correo")))
                    Assert.AreEqual("", (string)add.Attribute("value"), (string)add.Attribute("key"));
            }
        }
    }
}
