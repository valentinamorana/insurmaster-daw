using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Endosos;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // H4: repetir el mismo envio (F5, doble clic) no puede aplicar dos veces el endoso.
    // Los dos pedidos llevan la version de la poliza que se mostro en la pantalla.
    [TestClass]
    public class EndososTests
    {
        private const int PolizaId = 1;

        private static void AssertRechazaRepetido(Action<BO_Poliza, string> endoso)
        {
            OperarComo("supervisor");
            var bo = new BO_Poliza();
            var version = bo.VersionDe(PolizaId);

            endoso(bo, version);
            var endosos = Contar("EndosoPoliza");
            var revisiones = Contar("PolizaVersion");
            var fechaFin = bo.ObtenerPorId(PolizaId).FechaFin;

            Assert.ThrowsException<ExcepcionConcurrencia>(() => endoso(bo, version));
            Assert.AreEqual(endosos, Contar("EndosoPoliza"), "Se grabo un segundo endoso");
            Assert.AreEqual(revisiones, Contar("PolizaVersion"), "Se grabo una segunda revision");
            Assert.AreEqual(fechaFin, bo.ObtenerPorId(PolizaId).FechaFin);
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar()));
        }

        [TestMethod]
        public void H4_RenovarRepetido_SeAplicaUnaVez() => Ejecutar(() =>
            AssertRechazaRepetido((bo, v) => bo.Renovar(PolizaId, 6, null, v)));

        [TestMethod]
        public void H4_SuspenderRepetido_SeAplicaUnaVez() => Ejecutar(() =>
            AssertRechazaRepetido((bo, v) => bo.Suspender(PolizaId, "Falta de pago", null, v)));

        [TestMethod]
        public void H4_CancelarRepetido_SeAplicaUnaVez() => Ejecutar(() =>
            AssertRechazaRepetido((bo, v) => bo.Cancelar(PolizaId, "Pedido del cliente", null, v)));

        [TestMethod]
        public void H4_CambiarCoberturaRepetido_SeAplicaUnaVez() => Ejecutar(() =>
            AssertRechazaRepetido((bo, v) =>
            {
                var otra = new BO_TipoCobertura().Listar().First(t => t.Id != bo.ObtenerPorId(PolizaId).TipoCoberturaId);
                bo.CambiarCobertura(PolizaId, otra.Id, null, v);
            }));

        // Deshacer repetido: sin el control, el segundo envio deshacia tambien el endoso anterior.
        [TestMethod]
        public void H4_DeshacerRepetido_DeshaceUnSoloEndoso() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var bo = new BO_Poliza();
            var invoker = new PolizaCommandInvoker(PolizaId);
            bo.Renovar(PolizaId, 3, invoker);
            bo.Renovar(PolizaId, 3, invoker);
            var version = bo.VersionDe(PolizaId);

            bo.DeshacerUltimoEndoso(PolizaId, invoker, version);

            Assert.ThrowsException<ExcepcionConcurrencia>(() => bo.DeshacerUltimoEndoso(PolizaId, invoker, version));
            Assert.AreEqual(1, Contar("EndosoPoliza WHERE Revertido = 1"));
        });

        // Dos operaciones distintas sobre la version vigente siguen funcionando, y otro
        // usuario que tenia abierta la version anterior recibe el aviso.
        [TestMethod]
        public void H4_ConLaVersionVigente_SeAplicaElSiguienteEndoso() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var bo = new BO_Poliza();
            var versionDelOtro = bo.VersionDe(PolizaId);
            bo.Suspender(PolizaId, "Falta de pago", null, bo.VersionDe(PolizaId));
            bo.Reactivar(PolizaId, null, bo.VersionDe(PolizaId));

            Assert.AreEqual(EstadoPoliza.Vigente, bo.ObtenerPorId(PolizaId).Estado);
            OperarComo("admin");
            Assert.ThrowsException<ExcepcionConcurrencia>(() => bo.Cancelar(PolizaId, "Pedido del cliente", null, versionDelOtro));
        });

        // ---- H11: la flota de una poliza suspendida no se toca ----
        // Mismo criterio y mismo mensaje que el cambio de cobertura.

        private static void AssertRechazaPorSuspendida(Action<BO_Poliza> endoso)
        {
            OperarComo("supervisor");
            var bo = new BO_Poliza();
            bo.Suspender(PolizaId, "Falta de pago");
            var endosos = Contar("EndosoPoliza");
            var prima = bo.ObtenerPorId(PolizaId).Prima;

            var esperado = Assert.ThrowsException<ExcepcionEstadoPoliza>(() => bo.CambiarCobertura(PolizaId, 1)).Message;
            var ex = Assert.ThrowsException<ExcepcionEstadoPoliza>(() => endoso(bo));

            Assert.AreEqual(esperado, ex.Message);
            Assert.AreEqual(endosos, Contar("EndosoPoliza"));
            Assert.AreEqual(prima, bo.ObtenerPorId(PolizaId).Prima);
        }

        [TestMethod]
        public void H11_AltaDeVehiculoEnPolizaSuspendida_Rechaza() => Ejecutar(() =>
        {
            var boVehiculo = new BO_Vehiculo();
            var modelo = boVehiculo.ListarPorCliente(new BO_Poliza().ObtenerPorId(PolizaId).ClienteId).First();
            OperarComo("supervisor");
            var nuevo = new Vehiculo
            {
                ClienteId = modelo.ClienteId, Patente = "AE321RT", Marca = "Ford", Modelo = "Ka", AnioFabricacion = 2020,
                TipoVehiculo = modelo.TipoVehiculo, NumeroMotor = "MOTAE321RT", NumeroChasis = "8AFZZZAE321RT0000",
                ValorMercado = 10000000m, ValorAsegurado = 10000000m
            };
            boVehiculo.Alta(nuevo);
            AppDomain.CurrentDomain.SetData("vehiculo", nuevo.Id);

            AssertRechazaPorSuspendida(bo => bo.AltaVehiculoFlota(PolizaId, (int)AppDomain.CurrentDomain.GetData("vehiculo")));

            // Reactivada, el mismo endoso se acepta.
            new BO_Poliza().Reactivar(PolizaId);
            new BO_Poliza().AltaVehiculoFlota(PolizaId, nuevo.Id);
        });

        [TestMethod]
        public void H11_BajaDeVehiculoEnPolizaSuspendida_Rechaza() => Ejecutar(() =>
        {
            AssertRechazaPorSuspendida(bo =>
                bo.BajaVehiculoFlota(PolizaId, bo.ObtenerPorId(PolizaId).Vehiculos.First().Id, "Venta"));

            var boPoliza = new BO_Poliza();
            boPoliza.Reactivar(PolizaId);
            boPoliza.BajaVehiculoFlota(PolizaId, boPoliza.ObtenerPorId(PolizaId).Vehiculos.First().Id, "Venta");
        });
    }
}
