using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Hosting;
using CotizadorSeguros.BO.Seguridad;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests.Integracion
{
    // Corre una pagina de prueba (que hereda de una clase base de la GUI) con ASP.NET, dentro
    // de la prueba y sin IIS: GET y postback reales, con su ViewState. Para usar dentro de un
    // escenario de BaseDePrueba.
    public static class SitioDePrueba
    {
        public static void Con(string pagina, Action<Sitio> prueba)
        {
            var gui = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (gui != null && !File.Exists(Path.Combine(gui.FullName, "CotizadorSeguros.sln"))) gui = gui.Parent;
            var bin = Path.Combine(gui.FullName, "CotizadorSeguros.GUI", "bin");
            Assert.IsTrue(File.Exists(Path.Combine(bin, "CotizadorSeguros.GUI.dll")), "Falta compilar CotizadorSeguros.GUI (compilar la solucion)");

            var sitio = Path.Combine(Path.GetTempPath(), "InsurMasterSitio_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(sitio, "bin"));
            try
            {
                foreach (var dll in Directory.GetFiles(bin, "*.dll")) File.Copy(dll, Path.Combine(sitio, "bin", Path.GetFileName(dll)));
                var propio = typeof(SitioDePrueba).Assembly.Location;
                File.Copy(propio, Path.Combine(sitio, "bin", Path.GetFileName(propio)), true);
                // Sin el Global.asax: solo la pagina de prueba.
                File.Copy(Path.Combine(gui.FullName, "CotizadorSeguros.GUI", "Web.config"), Path.Combine(sitio, "Web.config"));
                File.WriteAllText(Path.Combine(sitio, "Prueba.aspx"), pagina, Encoding.UTF8);

                var host = (Sitio)ApplicationHost.CreateApplicationHost(typeof(Sitio), "/", sitio);
                try { prueba(host); }
                finally { host.Cerrar(); }
            }
            finally
            {
                for (var i = 0; Directory.Exists(sitio) && i < 20; i++)
                    try { Directory.Delete(sitio, true); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Threading.Thread.Sleep(250); }
            }
        }

        // Los campos ocultos de una respuesta (ViewState, token...), para armar el postback.
        public static Dictionary<string, string> CamposOcultos(string html) =>
            Regex.Matches(html, "<input type=\"hidden\" name=\"([^\"]+)\"[^>]*value=\"([^\"]*)\"").Cast<Match>()
                 .ToDictionary(m => m.Groups[1].Value, m => WebUtility.HtmlDecode(m.Groups[2].Value));

        public class Sitio : MarshalByRefObject
        {
            public override object InitializeLifetimeService() => null;
            public void Cerrar() => HostingEnvironment.InitiateShutdown();

            // Con campos es un POST. cookie: el valor de IM_Form que manda el navegador.
            public string Pedir(Dictionary<string, string> campos, string cookie, string consulta = "")
            {
                var cuerpo = campos == null ? null
                    : string.Join("&", campos.Select(c => c.Key + "=" + Uri.EscapeDataString(c.Value)));
                using (var salida = new StringWriter())
                {
                    HttpRuntime.ProcessRequest(new Pedido("Prueba.aspx", consulta, cuerpo, cookie, salida));
                    return salida.ToString();
                }
            }
        }

        private class Pedido : SimpleWorkerRequest
        {
            private readonly byte[] _cuerpo;
            private readonly string _cookie;

            public Pedido(string pagina, string consulta, string cuerpo, string cookie, TextWriter salida) : base(pagina, consulta, salida)
            {
                _cuerpo = cuerpo == null ? null : Encoding.ASCII.GetBytes(cuerpo);
                _cookie = cookie;
            }

            public override string GetHttpVerbName() => _cuerpo == null ? "GET" : "POST";
            public override byte[] GetPreloadedEntityBody() => _cuerpo;
            public override bool IsEntireEntityBodyIsPreloaded() => true;
            public override string GetKnownRequestHeader(int index)
            {
                if (_cookie != null && index == HeaderCookie) return TokenFormulario.Cookie + "=" + _cookie;
                if (_cuerpo != null && index == HeaderContentType) return "application/x-www-form-urlencoded";
                if (_cuerpo != null && index == HeaderContentLength) return _cuerpo.Length.ToString();
                return base.GetKnownRequestHeader(index);
            }
        }
    }
}
