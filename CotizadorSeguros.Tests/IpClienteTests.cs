using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // RF-03: IP real del cliente. CF-Connecting-IP solo cuenta detras de loopback.
    [TestClass]
    public class IpClienteTests
    {
        [TestMethod]
        public void DesdeLoopback_UsaElEncabezadoDeCloudflare()
        {
            Assert.AreEqual("203.0.113.7", IpCliente.Resolver("127.0.0.1", "203.0.113.7"));
            Assert.AreEqual("203.0.113.7", IpCliente.Resolver("::1", "203.0.113.7"));
        }

        [TestMethod]
        public void DesdeOtraIp_IgnoraElEncabezado() =>
            Assert.AreEqual("198.51.100.4", IpCliente.Resolver("198.51.100.4", "203.0.113.7"));

        [TestMethod]
        public void EncabezadoQueNoEsUnaIp_SeIgnora()
        {
            Assert.AreEqual("127.0.0.1", IpCliente.Resolver("127.0.0.1", "1.2.3.4, 5.6.7.8"));
            Assert.AreEqual("127.0.0.1", IpCliente.Resolver("127.0.0.1", "<script>"));
            Assert.IsNull(IpCliente.Resolver(null, "203.0.113.7"));
        }

        [TestMethod]
        public void Normaliza()
        {
            Assert.AreEqual("10.1.1.1", IpCliente.Normalizar(" 10.1.1.1 "));
            Assert.AreEqual("10.1.1.1", IpCliente.Normalizar("::ffff:10.1.1.1"));
            Assert.AreEqual("2001:db8::1", IpCliente.Normalizar("2001:DB8::1"));
            Assert.IsNull(IpCliente.Normalizar("no-es-ip"));
        }
    }
}
