using System.Net;
using CotizadorSeguros.BO.Seguridad;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Auditoria A-15, de punta a punta: una pagina sin sesion que hereda de PaginaTraducible
    // (como Login, RecuperarClave y RestablecerClave) solo procesa el envio con su token.
    [TestClass]
    public class FormularioSinSesionTests
    {
        private const string Pagina = @"<%@ Page Language=""C#"" Inherits=""CotizadorSeguros.GUI.PaginaTraducible"" EnableEventValidation=""false"" %>
<script runat=""server"">
    protected void Enviar(object sender, EventArgs e) { Resultado.Text = ""PROCESADO""; }
    protected override void AvisarFormularioRechazado(string texto) { Resultado.Text = texto; }
</script>
<html><head runat=""server""><title>Prueba</title></head><body><form id=""form1"" runat=""server""><div>
<asp:Literal ID=""Resultado"" runat=""server"" /><asp:Button ID=""Btn"" runat=""server"" OnClick=""Enviar"" />
</div></form></body></html>";

        [TestMethod]
        public void A15_SoloSeProcesaElEnvioConElTokenCorrecto() => Ejecutar(() => SitioDePrueba.Con(Pagina, host =>
        {
            var campos = SitioDePrueba.CamposOcultos(host.Pedir(null, null));
            var token = campos[TokenFormulario.Campo];
            Assert.IsTrue(TokenFormulario.EsValido(token));
            campos["Btn"] = "Enviar";
            StringAssert.Contains(host.Pedir(campos, token), "PROCESADO", "con el token correcto");

            void Rechaza(string cookie, string que)
            {
                var respuesta = host.Pedir(campos, cookie, "t=abc");
                Assert.IsFalse(respuesta.Contains("PROCESADO"), que);
                StringAssert.Contains(WebUtility.HtmlDecode(respuesta), "/Prueba.aspx?t=abc&aviso=formulario", que);
            }
            Rechaza(null, "sin la cookie");
            Rechaza(TokenFormulario.Nuevo(), "con otra cookie");
            campos[TokenFormulario.Campo] = TokenFormulario.Nuevo();
            Rechaza(token, "con otro campo");
            campos.Remove(TokenFormulario.Campo);
            Rechaza(token, "sin el campo");
        }));

        [TestMethod]
        public void A15_ElRechazoSeAvisaEnLosDosIdiomas() => Ejecutar(() => SitioDePrueba.Con(Pagina, host =>
        {
            StringAssert.Contains(WebUtility.HtmlDecode(host.Pedir(null, null, "aviso=formulario")), "Completalo de nuevo");
            var ingles = (int)Sql("SELECT Id FROM Idioma WHERE Codigo = 'en'");
            StringAssert.Contains(host.Pedir(null, null, "aviso=formulario&idioma=" + ingles), "The form expired");
        }));
    }
}
