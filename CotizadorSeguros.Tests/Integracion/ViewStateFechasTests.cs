using System.Text.RegularExpressions;
using CotizadorSeguros.BO.Seguridad;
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
        public void LaListaQueSigueALaFechaConservaSusOpcionesEnElPostback() => Ejecutar(() => SitioDePrueba.Con(Pagina, host =>
        {
            var primera = host.Pedir(null, null);
            Assert.AreEqual(3, Regex.Matches(primera, "<option").Count, primera);
            StringAssert.Contains(primera, "TxtFecha_formato");
            StringAssert.Matches(primera, new Regex("aria-describedby=\"[^\"]*TxtFecha_formato"));

            var campos = SitioDePrueba.CamposOcultos(primera);
            var token = campos[TokenFormulario.Campo];   // sin sesion, la pagina lo exige (A-15)
            campos["TxtFecha"] = "1990-01-01";
            campos["DdlZona"] = "2000";
            var segunda = host.Pedir(campos, token);

            Assert.AreEqual(3, Regex.Matches(segunda, "<option").Count, "La lista perdio sus opciones en el postback: " + segunda);
            StringAssert.Matches(segunda, new Regex("<option selected=\"selected\" value=\"2000\""));
            Assert.AreEqual(1, Regex.Matches(segunda, "id=\"TxtFecha_formato\"").Count, "La ayuda va una sola vez");
        }));
    }
}
