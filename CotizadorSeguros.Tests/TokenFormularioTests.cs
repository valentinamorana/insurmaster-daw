using CotizadorSeguros.BO.Seguridad;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Auditoria A-15: la regla que acepta o rechaza los formularios sin sesion. Que las
    // paginas la usen se revisa en SeguridadWebTests.
    [TestClass]
    public class TokenFormularioTests
    {
        [TestMethod]
        public void A15_ConElTokenCorrecto_SeAcepta()
        {
            var token = TokenFormulario.Nuevo();
            Assert.IsTrue(TokenFormulario.EsValido(token));
            Assert.IsTrue(TokenFormulario.Coincide(token, token));
        }

        [TestMethod]
        public void A15_SinToken_SeRechaza()
        {
            var token = TokenFormulario.Nuevo();
            Assert.IsFalse(TokenFormulario.Coincide(token, null), "sin el campo");
            Assert.IsFalse(TokenFormulario.Coincide(token, ""), "campo vacio");
            Assert.IsFalse(TokenFormulario.Coincide(null, token), "sin la cookie (otro sitio, SameSite=Lax)");
            Assert.IsFalse(TokenFormulario.Coincide(null, null), "sin ninguno");
            Assert.IsFalse(TokenFormulario.Coincide("", ""), "los dos vacios");
        }

        [TestMethod]
        public void A15_ConUnTokenDistinto_SeRechaza()
        {
            var token = TokenFormulario.Nuevo();
            Assert.IsFalse(TokenFormulario.Coincide(token, TokenFormulario.Nuevo()));
            Assert.IsFalse(TokenFormulario.Coincide(token, token + "A"));
            Assert.IsFalse(TokenFormulario.Coincide("corto", "corto"), "iguales, pero no los genero la app");
            var conBasura = new string('<', token.Length);
            Assert.IsFalse(TokenFormulario.Coincide(conBasura, conBasura));
        }

        [TestMethod]
        public void A15_CadaTokenEsDistinto() => Assert.AreNotEqual(TokenFormulario.Nuevo(), TokenFormulario.Nuevo());
    }
}
