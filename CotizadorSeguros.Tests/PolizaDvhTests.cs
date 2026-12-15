using System;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // DVH de Poliza y PolizaVersion (formato 2): los campos agregados tienen que
    // cambiar el digito, y las fechas DATETIME se comparan al segundo.
    [TestClass]
    public class PolizaDvhTests
    {
        private static Poliza Poliza() => new Poliza
        {
            Id = 7, NumeroPoliza = "POL-0007", CotizacionId = 3, ClienteId = 2, ProductoId = 1,
            TipoCoberturaId = 4, FechaInicio = new DateTime(2026, 1, 10), FechaFin = new DateTime(2027, 1, 10),
            Prima = 1500.50m, Estado = EstadoPoliza.Vigente, FormaPago = "CONTADO", EstadoPago = "PENDIENTE",
            Activo = true
        };

        private static PolizaVersion Version() => new PolizaVersion
        {
            Id = 11, PolizaId = 7, NumeroRevision = 1, NumeroEndoso = "E001", EndosoId = 5,
            TipoEndoso = TipoEndoso.Suspender, FechaVigencia = new DateTime(2026, 3, 1), TipoCoberturaId = 4,
            Prima = 1500.50m, PrimaAjuste = 0m, Estado = EstadoPoliza.Suspendida,
            FechaInicio = new DateTime(2026, 1, 10), FechaFin = new DateTime(2027, 1, 10),
            SnapshotVehiculos = "AB123CD:1500.50", Motivo = "Falta de pago", EmitidoPor = 2
        };

        [TestMethod]
        public void DvhPoliza_CambiaConLosCamposNuevos()
        {
            var original = VerificadorIntegridad.CalcularDVH(Poliza());

            var p = Poliza(); p.FechaActivacion = new DateTime(2026, 2, 1, 10, 0, 0);
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(p));
            p = Poliza(); p.FechaSuspension = new DateTime(2026, 2, 1, 10, 0, 0);
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(p));
            p = Poliza(); p.FechaCancelacion = new DateTime(2026, 2, 1, 10, 0, 0);
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(p));
            p = Poliza(); p.MotivoCancelacion = "Pedido del cliente";
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(p));
        }

        [TestMethod]
        public void DvhPoliza_FechasDistintasDanDistintoDvh()
        {
            var a = Poliza(); a.FechaSuspension = new DateTime(2026, 2, 1, 10, 0, 0);
            var b = Poliza(); b.FechaSuspension = new DateTime(2026, 2, 1, 10, 0, 1);
            // Suspension y cancelacion con la misma fecha no se confunden entre si.
            var c = Poliza(); c.FechaCancelacion = new DateTime(2026, 2, 1, 10, 0, 0);

            Assert.AreNotEqual(VerificadorIntegridad.CalcularDVH(a), VerificadorIntegridad.CalcularDVH(b));
            Assert.AreNotEqual(VerificadorIntegridad.CalcularDVH(a), VerificadorIntegridad.CalcularDVH(c));
        }

        // DATETIME guarda milisegundos redondeados a 1/300 s: dentro del mismo segundo
        // el DVH no cambia.
        [TestMethod]
        public void DvhPoliza_IgnoraFraccionesDeSegundo()
        {
            var a = Poliza(); a.FechaCancelacion = new DateTime(2026, 2, 1, 10, 0, 0).AddTicks(1234567);
            var b = Poliza(); b.FechaCancelacion = new DateTime(2026, 2, 1, 10, 0, 0, 123);

            Assert.AreEqual(VerificadorIntegridad.CalcularDVH(a), VerificadorIntegridad.CalcularDVH(b));
        }

        [TestMethod]
        public void DvhVersion_CambiaConLosCamposNuevos()
        {
            var original = VerificadorIntegridad.CalcularDVH(Version());

            var v = Version(); v.EmitidoPor = 3;
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(v));
            v = Version(); v.EmitidoPor = null;
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(v));
            v = Version(); v.Motivo = "Otro motivo";
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(v));
            v = Version(); v.SnapshotVehiculos = "AB123CD:1500.50;EF456GH:900.00";
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(v));
            v = Version(); v.EndosoId = 6;
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(v));
            v = Version(); v.NumeroEndoso = "E002";
            Assert.AreNotEqual(original, VerificadorIntegridad.CalcularDVH(v));
        }

        [TestMethod]
        public void DvhVersion_MismosDatosMismoValor()
        {
            Assert.AreEqual(VerificadorIntegridad.CalcularDVH(Version()), VerificadorIntegridad.CalcularDVH(Version()));
        }
    }
}
