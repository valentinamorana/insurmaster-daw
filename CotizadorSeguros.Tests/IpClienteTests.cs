using System;
using System.Collections.Generic;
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

        // A-16 (y el alta del doble factor del webmaster): local es loopback sin proxy.
        // Por el tunel de Cloudflare la conexion tambien llega desde loopback.
        private static Func<string, string> Encabezados(params string[] pares)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i + 1 < pares.Length; i += 2) d[pares[i]] = pares[i + 1];
            return h => d.TryGetValue(h, out var v) ? v : null;
        }

        [TestMethod]
        public void PedidoLocal_SoloLoopbackSinEncabezadosDeProxy()
        {
            Assert.IsTrue(IpCliente.EsPedidoLocal("127.0.0.1", Encabezados()));
            Assert.IsTrue(IpCliente.EsPedidoLocal("::1", Encabezados()));
            Assert.IsFalse(IpCliente.EsPedidoLocal("127.0.0.1", Encabezados("CF-Connecting-IP", "203.0.113.7")), "Tunel");
            Assert.IsFalse(IpCliente.EsPedidoLocal("::1", Encabezados("X-Forwarded-For", "basura")), "Otro proxy");
            foreach (var h in IpCliente.EncabezadosDeProxy)
                Assert.IsFalse(IpCliente.EsPedidoLocal("127.0.0.1", Encabezados(h, "")), h);
            Assert.IsFalse(IpCliente.EsPedidoLocal("198.51.100.4", Encabezados()), "Otra maquina");
            Assert.IsFalse(IpCliente.EsPedidoLocal(null, Encabezados()));
            Assert.IsFalse(IpCliente.EsPedidoLocal("no-es-ip", Encabezados()));
        }
    }
}
