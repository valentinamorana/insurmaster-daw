using System;
using System.Data.SqlClient;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Endosos;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // A-19: Poliza.EstadoPago acompana a las cuotas. A-08: CHECKs de Poliza y
    // Cotizacion (DDL, script 017 y DAL_Poliza.AsegurarChecks).
    [TestClass]
    public class EstadoPagoTests
    {
        private const string DniJuan = "31163703";
        private const string DniMaria = "37843948";
        private const string Script = "017_checks_poliza.sql";

        private const string Checks = @"SELECT STRING_AGG(CONCAT(CAST(name AS NVARCHAR(MAX)), '=', definition), ',') WITHIN GROUP (ORDER BY name)
            FROM sys.check_constraints WHERE parent_object_id IN (OBJECT_ID('Poliza'), OBJECT_ID('Cotizacion'))";
        private const string BorrarChecks = @"DECLARE @sql NVARCHAR(MAX) = N'';
            SELECT @sql += N'ALTER TABLE ' + OBJECT_NAME(parent_object_id) + N' DROP CONSTRAINT ' + name + N'; '
            FROM sys.check_constraints WHERE parent_object_id IN (OBJECT_ID('Poliza'), OBJECT_ID('Cotizacion'));
            EXEC (@sql);";

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        private static int PolizaDe(string dni)
        {
            var cliente = new BO_Cliente().ObtenerPorDni(dni).Id;
            return new BO_Poliza().ListarSinRelaciones().First(p => p.ClienteId == cliente).Id;
        }

        private static string EstadoPago(int polizaId) => (string)Sql($"SELECT EstadoPago FROM Poliza WHERE Id = {polizaId}");
        private static Cuota Cuota(int polizaId, int indice) => new DAL_Cuota().ListarPorPoliza(polizaId)[indice];

        // ---- A-19 ----

        [TestMethod]
        public void A19_LaSemillaDejaElEstadoSegunLasCuotas() => Ejecutar(() =>
        {
            Assert.AreEqual(EstadoPagoPoliza.Pagada, EstadoPago(PolizaDe(DniJuan)), "Contado, la unica cuota paga");
            Assert.AreEqual(EstadoPagoPoliza.AlDia, EstadoPago(PolizaDe(DniMaria)), "Mensual, la primera paga");
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A19_LaMoraYElPagoCambianElEstado() => Ejecutar(() =>
        {
            OperarComo("operador");
            var p = PolizaDe(DniMaria);
            var bo = new BO_Cuota();
            // La 2 vencida hace mas de 30 dias (en mora) y la 3 hace 5.
            BO_Cuota.Hoy = () => Cuota(p, 2).FechaVencimiento.AddDays(5);
            Assert.IsTrue(bo.ControlarMora(p));
            Assert.AreEqual(EstadoPagoPoliza.EnMora, EstadoPago(p), "Al suspenderse por mora");

            Assert.IsFalse(bo.RegistrarPago(Cuota(p, 2).Id, MedioPago.Efectivo));
            Assert.AreEqual(EstadoPagoPoliza.EnMora, EstadoPago(p), "La 2 sigue en mora");
            Assert.IsTrue(bo.RegistrarPago(Cuota(p, 1).Id, MedioPago.Efectivo));
            Assert.AreEqual(EstadoPagoPoliza.AlDia, EstadoPago(p), "Sin cuotas en mora");

            for (var i = 3; i < 12; i++) bo.RegistrarPago(Cuota(p, i).Id, MedioPago.Transferencia);
            Assert.AreEqual(EstadoPagoPoliza.Pagada, EstadoPago(p));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A19_RenovarUnaPolizaPagadaLaDejaAlDia_YDeshacerLaVuelvePagada() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var p = PolizaDe(DniJuan);
            var invoker = new PolizaCommandInvoker(p);
            new BO_Poliza().Renovar(p, 6, invoker);
            Assert.AreEqual(EstadoPagoPoliza.AlDia, EstadoPago(p), "Hay cuotas nuevas sin pagar");
            new BO_Poliza().DeshacerUltimoEndoso(p, invoker);
            Assert.AreEqual(EstadoPagoPoliza.Pagada, EstadoPago(p));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A19_AlArrancarSeCorrigenLasPolizasViejas_SoloSiCoincidenConSuDvh() => Ejecutar(() =>
        {
            // Como antes de A-19: todo PENDIENTE, sellado, y sin la marca.
            var juan = PolizaDe(DniJuan);
            var maria = PolizaDe(DniMaria);
            foreach (var id in new[] { juan, maria })
            {
                Sql($"UPDATE Poliza SET EstadoPago = 'PENDIENTE' WHERE Id = {id}");
                VerificadorIntegridad.SellarPoliza(id);
            }
            Sql("DELETE FROM Configuracion WHERE Clave = 'EstadoPagoSincronizado'");
            new DAL_DigitoVerificador().SellarTabla(DAL_Configuracion.Tabla);
            // La de Maria, ademas, cambiada por SQL: no se re-sella.
            Sql($"UPDATE Poliza SET Prima = Prima + 1 WHERE Id = {maria}");

            DatosSemilla.Inicializar();
            Assert.AreEqual(EstadoPagoPoliza.Pagada, EstadoPago(juan));
            Assert.AreEqual(EstadoPagoPoliza.Pendiente, EstadoPago(maria));
            StringAssert.Contains(Diferencias(), "Poliza #" + maria);
            OperarComo("admin");
            Assert.AreEqual(1, BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Integridad" })
                .Eventos.Count(e => e.Descripcion.Contains("estado de pago") && e.Descripcion.Contains("#" + maria)));

            // Una sola vez: con la marca ya puesta no se vuelve a mirar.
            Sql($"UPDATE Poliza SET Prima = Prima - 1 WHERE Id = {maria}");
            DatosSemilla.Inicializar();
            Assert.AreEqual(EstadoPagoPoliza.Pendiente, EstadoPago(maria));
            Assert.AreEqual("", Diferencias());
        });

        // ---- A-08 ----

        [TestMethod]
        public void A08_LaBaseRechazaValoresImposibles() => Ejecutar(() =>
        {
            var p = PolizaDe(DniJuan);
            foreach (var cambio in new[]
            {
                $"UPDATE Poliza SET EstadoPago = 'DEBE' WHERE Id = {p}",
                $"UPDATE Poliza SET FormaPago = 'BIMESTRAL' WHERE Id = {p}",
                $"UPDATE Poliza SET Estado = 9 WHERE Id = {p}",
                $"UPDATE Poliza SET Prima = -1 WHERE Id = {p}",
                $"UPDATE Poliza SET FechaFin = DATEADD(DAY, -1, FechaInicio) WHERE Id = {p}",
                "UPDATE TOP (1) Cotizacion SET Estado = 0",
                "UPDATE TOP (1) Cotizacion SET VigenciaMeses = 0",
                "UPDATE TOP (1) Cotizacion SET PrimaFinal = -5",
                "UPDATE TOP (1) Cotizacion SET FactorClienteTotal = 0"
            })
                Assert.ThrowsException<SqlException>(() => Sql(cambio), cambio);
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A08_Script017_QuedaComoElDdl_YEsIdempotente() => Ejecutar(() =>
        {
            var checks = (string)Sql(Checks);
            Assert.AreEqual(8, checks.Split(new[] { "CK_" }, StringSplitOptions.None).Length - 1);
            Sql(BorrarChecks);
            Assert.IsNull(Sql(Checks) as string);

            Migracion010Tests.CorrerScript(Script);
            Migracion010Tests.CorrerScript(Script);
            Assert.AreEqual(checks, (string)Sql(Checks));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A08_Script017_ConUnaFilaQueNoCumple_NoCambiaNada() => Ejecutar(() =>
        {
            Sql(BorrarChecks);
            Sql($"UPDATE Poliza SET FormaPago = 'BIMESTRAL' WHERE Id = {PolizaDe(DniJuan)}");
            var ex = Assert.ThrowsException<SqlException>(() => Migracion010Tests.CorrerScript(Script));
            StringAssert.Contains(ex.Message, "no cumplen");
            Assert.IsNull(Sql(Checks) as string);
        });

        [TestMethod]
        public void A08_LaAppCreaLosChecksQueFaltan_MenosLosQueNoSeCumplen() => Ejecutar(() =>
        {
            var checks = (string)Sql(Checks);
            Sql(BorrarChecks);
            DatosSemilla.AsegurarChecksPoliza("Prueba");
            Assert.AreEqual(checks, (string)Sql(Checks), "Los mismos del DDL");

            Sql(BorrarChecks);
            Sql($"UPDATE Poliza SET Prima = -1 WHERE Id = {PolizaDe(DniJuan)}");
            DatosSemilla.AsegurarChecksPoliza("Prueba");
            var creados = (string)Sql(Checks);
            Assert.IsFalse(creados.Contains("CK_Poliza_Prima"));
            Assert.AreEqual(7, creados.Split(new[] { "CK_" }, StringSplitOptions.None).Length - 1);
            OperarComo("admin");
            Assert.AreEqual(1, BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Integridad" })
                .Eventos.Count(e => e.Descripcion.Contains("no se crearon CK_Poliza_Prima")));
        });
    }
}
