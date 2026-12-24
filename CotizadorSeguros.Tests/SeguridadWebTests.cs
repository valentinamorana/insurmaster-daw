using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Auditoria A-13, A-15 y A-16: el sitio publicado se usa solo por https, a traves del
    // tunel de Cloudflare. Las pruebas no referencian la GUI:
    // revisan la configuracion y el codigo (la regla de pedido local se prueba en
    // IpClienteTests).
    [TestClass]
    public class SeguridadWebTests
    {
        private static string Raiz()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CotizadorSeguros.sln"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "No se encontro la carpeta de la solucion");
            return dir.FullName;
        }

        private static string Gui(string archivo) => File.ReadAllText(Path.Combine(Raiz(), "CotizadorSeguros.GUI", archivo));

        private static string SinComentariosXml(string texto) => Regex.Replace(texto, @"<!--.*?-->", "", RegexOptions.Singleline);

        [TestMethod]
        public void A13_EnReleaseTodasLasCookiesSalenSecure_EnDesarrolloNo()
        {
            StringAssert.Contains(SinComentariosXml(Gui("Web.Release.config")), @"<httpCookies requireSSL=""true"" xdt:Transform=""Insert"" />");
            Assert.IsFalse(SinComentariosXml(Gui("Web.config")).Contains("requireSSL"), "En desarrollo se entra por http://localhost");
        }

        // Detras del tunel la app recibe http: IsSecureConnection solo no alcanza.
        [TestMethod]
        public void A13_LasCookiesPropiasUsanCookiesSeguras()
        {
            var archivos = Directory.GetFiles(Path.Combine(Raiz(), "CotizadorSeguros.GUI"), "*.cs", SearchOption.TopDirectoryOnly);
            var cookies = archivos.SelectMany(f => File.ReadAllLines(f).Select(l => new { Archivo = Path.GetFileName(f), Linea = l.Trim() }))
                .Where(x => x.Linea.StartsWith("Secure =")).ToList();
            Assert.IsTrue(cookies.Count >= 3, "IM_Auth, IM_Form y el tema");
            foreach (var c in cookies)
                StringAssert.StartsWith(c.Linea, "Secure = CookiesSeguras.Secure(", c.Archivo);
        }

        // El control va en el Init de la pagina base, antes del ViewState y de los eventos.
        [TestMethod]
        public void A15_SinSesionLaPaginaBaseExigeElToken()
        {
            var pagina = Gui("PaginaTraducible.cs");
            StringAssert.Contains(pagina, "else if (!ProtegerFormularioSinSesion()) return;");
            StringAssert.Contains(pagina, "if (IsPostBack && !TokenFormulario.Coincide(cookie, Request.Form[TokenFormulario.Campo]))");
            StringAssert.Contains(pagina, "ClientScript.RegisterHiddenField(TokenFormulario.Campo, _tokenFormulario)");
            StringAssert.Contains(pagina, @"AvisarFormularioRechazado(T(""ERR_FORMULARIO_VENCIDO""))");

            var cookie = Gui("CookiesSeguras.cs");
            StringAssert.Contains(cookie, "HttpOnly = true");
            StringAssert.Contains(cookie, "SameSite = SameSiteMode.Lax");
        }

        [TestMethod]
        public void A15_LosFormulariosSinSesionUsanElControlYMuestranElRechazo()
        {
            foreach (var pagina in new[] { "Login", "DobleFactor", "RecuperarClave", "RestablecerClave" })
            {
                var codigo = Gui(pagina + ".aspx.cs");
                StringAssert.Matches(codigo, new Regex(@"class " + pagina + @"\s*:\s*PaginaTraducible\b"), pagina);
                Assert.IsFalse(Regex.IsMatch(codigo, @"override\s+void\s+OnInit\b"), pagina + " no puede saltear el OnInit");
                Assert.IsFalse(codigo.Contains("ViewStateUserKey"), pagina);
                StringAssert.Contains(codigo, "override void AvisarFormularioRechazado(string texto)", pagina);
            }
        }

        [TestMethod]
        public void A16_ElRenaperSimuladoSoloAtiendePedidosLocales()
        {
            var global = Gui("Global.asax.cs");
            var inicio = global.IndexOf("protected void Application_BeginRequest()", StringComparison.Ordinal);
            Assert.IsTrue(inicio >= 0);
            var cuerpo = global.Substring(inicio, global.IndexOf("protected void Application_AuthenticateRequest", inicio, StringComparison.Ordinal) - inicio);
            StringAssert.Contains(cuerpo, @"""~/RenaperService.asmx""");
            StringAssert.Contains(cuerpo, "!ContextoUsuarioWeb.EsLocal(Request)");
            StringAssert.Contains(cuerpo, "Response.StatusCode = 403;");
            StringAssert.Contains(cuerpo, "CompleteRequest();");

            // La app lo consulta por localhost (endpoint del Web.config).
            StringAssert.Contains(Gui("Web.config"), @"address=""http://localhost:54680/RenaperService.asmx""");
        }
    }
}
