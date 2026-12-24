using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Auditoria A-13: el sitio publicado se usa solo por https, a traves del
    // tunel de Cloudflare. Las pruebas no referencian la GUI:
    // revisan la configuracion y el codigo.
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
            Assert.IsTrue(cookies.Count >= 2, "IM_Auth y el tema");
            foreach (var c in cookies)
                StringAssert.StartsWith(c.Linea, "Secure = CookiesSeguras.Secure(", c.Archivo);
        }
    }
}
