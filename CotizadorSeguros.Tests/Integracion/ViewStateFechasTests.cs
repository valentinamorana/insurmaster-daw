using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // La ayuda de los campos de fecha se agrega al arbol de controles y el ViewState se
    // guarda por posicion: si se agrega antes de guardarlo, lo que sigue al campo pierde su
    // estado en el postback. En Clientes la lista de zonas volvia vacia y no se podia guardar.
    // Se prueba con una pagina real (GET y postback con su ViewState) que hereda de
    // PaginaTraducible, corrida por ASP.NET dentro de la prueba.
    [TestClass]
    public class ViewStateFechasTests
    {
        private const string Pagina = @"<%@ Page Language=""C#"" Inherits=""CotizadorSeguros.GUI.PaginaTraducible"" EnableEventValidation=""false"" %>
<script runat=""server"">
    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;
        DdlZona.Items.Add(""1000""); DdlZona.Items.Add(""2000""); DdlZona.Items.Add(""3000"");
    }
</script>
<html><head runat=""server""><title>Prueba</title></head><body><form id=""form1"" runat=""server""><div>
<asp:TextBox ID=""TxtFecha"" runat=""server"" data-fecha=""true"" />
<asp:DropDownList ID=""DdlZona"" runat=""server"" />
</div></form></body></html>";

        [TestMethod]
        public void LaListaQueSigueALaFechaConservaSusOpcionesEnElPostback() => Ejecutar(() =>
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
                var propio = typeof(ViewStateFechasTests).Assembly.Location;
                File.Copy(propio, Path.Combine(sitio, "bin", Path.GetFileName(propio)), true);
                // Sin el Global.asax: solo la pagina de prueba.
                File.Copy(Path.Combine(gui.FullName, "CotizadorSeguros.GUI", "Web.config"), Path.Combine(sitio, "Web.config"));
                File.WriteAllText(Path.Combine(sitio, "Prueba.aspx"), Pagina, Encoding.UTF8);

                var host = (Sitio)ApplicationHost.CreateApplicationHost(typeof(Sitio), "/", sitio);
                try
                {
                    var primera = host.Pedir("Prueba.aspx", null);
                    Assert.AreEqual(3, Regex.Matches(primera, "<option").Count, primera);
                    StringAssert.Contains(primera, "TxtFecha_formato");
                    StringAssert.Matches(primera, new Regex("aria-describedby=\"[^\"]*TxtFecha_formato"));

                    var campos = Regex.Matches(primera, "<input type=\"hidden\" name=\"([^\"]+)\"[^>]*value=\"([^\"]*)\"").Cast<Match>()
                        .Select(m => m.Groups[1].Value + "=" + Uri.EscapeDataString(WebUtility.HtmlDecode(m.Groups[2].Value)));
                    var segunda = host.Pedir("Prueba.aspx", string.Join("&", campos.Concat(new[] { "TxtFecha=1990-01-01", "DdlZona=2000" })));

                    Assert.AreEqual(3, Regex.Matches(segunda, "<option").Count, "La lista perdio sus opciones en el postback: " + segunda);
                    StringAssert.Matches(segunda, new Regex("<option selected=\"selected\" value=\"2000\""));
                    Assert.AreEqual(1, Regex.Matches(segunda, "id=\"TxtFecha_formato\"").Count, "La ayuda va una sola vez");
                }
                finally { host.Cerrar(); }
            }
            finally
            {
                for (var i = 0; Directory.Exists(sitio) && i < 20; i++)
                    try { Directory.Delete(sitio, true); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Threading.Thread.Sleep(250); }
            }
        });

        public class Sitio : MarshalByRefObject
        {
            public override object InitializeLifetimeService() => null;
            public void Cerrar() => HostingEnvironment.InitiateShutdown();

            public string Pedir(string pagina, string cuerpo)
            {
                using (var salida = new StringWriter())
                {
                    HttpRuntime.ProcessRequest(new Pedido(pagina, cuerpo, salida));
                    return salida.ToString();
                }
            }
        }

        private class Pedido : SimpleWorkerRequest
        {
            private readonly byte[] _cuerpo;
            public Pedido(string pagina, string cuerpo, TextWriter salida) : base(pagina, "", salida) =>
                _cuerpo = cuerpo == null ? null : Encoding.ASCII.GetBytes(cuerpo);

            public override string GetHttpVerbName() => _cuerpo == null ? "GET" : "POST";
            public override byte[] GetPreloadedEntityBody() => _cuerpo;
            public override bool IsEntireEntityBodyIsPreloaded() => true;
            public override string GetKnownRequestHeader(int index)
            {
                if (_cuerpo != null && index == HeaderContentType) return "application/x-www-form-urlencoded";
                if (_cuerpo != null && index == HeaderContentLength) return _cuerpo.Length.ToString();
                return base.GetKnownRequestHeader(index);
            }
        }
    }
}
