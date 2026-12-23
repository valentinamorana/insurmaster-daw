using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Endosos;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // M-04: cuotas, pago y mora.
    [TestClass]
    public class CuotasTests
    {
        private const string DniMaria = "37843948";

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        // Mensual, 12 cuotas desde hoy, con la primera pagada por la semilla.
        private static Poliza PolizaDeMaria()
        {
            var cliente = new BO_Cliente().ObtenerPorDni(DniMaria).Id;
            return new BO_Poliza().ObtenerPorId(new BO_Poliza().ListarSinRelaciones().First(p => p.ClienteId == cliente).Id);
        }

        private static List<Cuota> CuotasDe(int polizaId) => new DAL_Cuota().ListarPorPoliza(polizaId);
        private static EstadoPoliza EstadoDe(int polizaId) => new BO_Poliza().ObtenerPorId(polizaId).Estado;
        private static void Hoy(DateTime dia) => BO_Cuota.Hoy = () => dia;

        // Un dia en que la cuota 2 lleva "dias" de vencida.
        private static void DiasDeMora(Poliza p, int dias) => Hoy(CuotasDe(p.Id)[1].FechaVencimiento.AddDays(dias));

        private static void Rechaza<T>(string clave, Action accion) where T : Exception
        {
            var ex = Assert.ThrowsException<T>(accion, clave);
            Assert.AreEqual(TraduccionesSemilla.TextoDeFabrica(clave, "es"), ex.Message);
        }

        // ---- Plan de cuotas ----

        [TestMethod]
        public void M04_LaSumaDeLasCuotasDaLaPrima()
        {
            var inicio = new DateTime(2026, 1, 31);
            foreach (var forma in new[] { "CONTADO", "MENSUAL", "TRIMESTRAL", "SEMESTRAL", "ANUAL" })
                foreach (var prima in new[] { 0.01m, 0.11m, 1m, 100m, 148716.56m, 353074.15m, 999999.99m })
                    for (var meses = 1; meses <= 36; meses++)
                    {
                        var plan = BO_Cuota.Plan(prima, forma, inicio, meses);
                        var caso = $"{forma} {prima} {meses}";
                        Assert.AreEqual(prima, plan.Sum(c => c.Importe), caso);
                        Assert.IsTrue(plan.All(c => c.Importe >= 0 && c.Importe == Math.Round(c.Importe, 2)), caso);
                        Assert.IsTrue(plan.All(c => c.Importe <= plan[plan.Count - 1].Importe), caso);
                        Assert.AreEqual(inicio, plan[0].FechaVencimiento, caso);
                        Assert.IsTrue(plan[plan.Count - 1].FechaVencimiento < inicio.AddMonths(meses), caso);
                    }
        }

        [TestMethod]
        public void M04_CantidadDeCuotasSegunFormaDePagoYVigencia()
        {
            int N(string forma, int meses) => BO_Cuota.Plan(1000m, forma, new DateTime(2026, 1, 1), meses).Count;
            Assert.AreEqual(1, N("CONTADO", 24));
            Assert.AreEqual(12, N("MENSUAL", 12));
            Assert.AreEqual(4, N("TRIMESTRAL", 12));
            Assert.AreEqual(2, N("TRIMESTRAL", 5));
            Assert.AreEqual(2, N("SEMESTRAL", 12));
            Assert.AreEqual(1, N("ANUAL", 12));
            Assert.AreEqual(2, N("ANUAL", 24));
        }

        [TestMethod]
        public void M04_AlEmitirQuedanLasCuotasSelladas() => Ejecutar(() =>
        {
            var p = PolizaDeMaria();
            var cuotas = CuotasDe(p.Id);
            Assert.AreEqual(12, cuotas.Count);
            Assert.AreEqual(p.Prima, cuotas.Sum(c => c.Importe));
            Assert.AreEqual(1, cuotas.Count(c => c.Estado == EstadoCuota.Pagada));
            Assert.AreEqual(13, Contar("Cuota"), "Mas la de contado de Juan");
            Assert.AreEqual("", Diferencias());

            Sql($"UPDATE Cuota SET Estado = 'Pagada', FechaPago = GETDATE(), MedioPago = 'Efectivo' WHERE Id = {cuotas[1].Id}");
            StringAssert.Contains(Diferencias(), "Cuota");
        });

        // ---- Mora ----

        [TestMethod]
        public void M04_LaMoraSuspendeUnaSolaVez_YConMasDeNDias() => Ejecutar(() =>
        {
            OperarComo("operador");
            var p = PolizaDeMaria();
            var bo = new BO_Cuota();

            DiasDeMora(p, 30);
            Assert.AreEqual(0, bo.ControlarMora(), "Con 30 dias justos todavia no");
            Assert.AreEqual(EstadoCuota.Vencida, CuotasDe(p.Id)[1].Estado);
            Assert.AreEqual(EstadoPoliza.Vigente, EstadoDe(p.Id));

            DiasDeMora(p, 31);
            Assert.AreEqual(1, bo.ControlarMora());
            Assert.AreEqual(EstadoPoliza.Suspendida, EstadoDe(p.Id));
            Assert.AreEqual(0, bo.ControlarMora(), "La segunda corrida no hace nada");
            Assert.IsFalse(bo.ControlarMora(p.Id), "Ni abrir la poliza");
            Assert.AreEqual(1, Contar($"EndosoPoliza WHERE PolizaId = {p.Id} AND TipoEndoso = 'Suspender'"));

            var endoso = new DAL_EndosoPoliza().UltimoNoRevertido(p.Id);
            Assert.AreEqual("Mora", endoso.Motivo);
            Assert.IsNull(endoso.EmitidoPor, "Lo hizo el sistema, no quien miraba");
            Assert.AreEqual(2, new BO_Poliza().ListarVersiones(p.Id).Count);
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void M04_ElControlSimultaneoNoSuspendeDosVeces() => Ejecutar(() =>
        {
            var p = PolizaDeMaria();
            DiasDeMora(p, 40);
            var id = p.Id;
            var suspendidas = Enumerable.Range(0, 6).Select(_ => Task.Run(() => new BO_Cuota().ControlarMora(id) ? 1 : 0)).ToArray();
            Task.WaitAll(suspendidas);
            Assert.AreEqual(1, suspendidas.Sum(t => t.Result));
            Assert.AreEqual(1, Contar($"EndosoPoliza WHERE PolizaId = {id} AND TipoEndoso = 'Suspender'"));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void M04_ElRelojCorreUnaVezPorDia() => Ejecutar(() =>
        {
            var p = PolizaDeMaria();
            DiasDeMora(p, 10);
            Assert.AreEqual(0, MoraProgramada.Revisar());
            Assert.IsNull(MoraProgramada.Revisar(), "Hoy ya corrio");
            DiasDeMora(p, 31);
            Assert.AreEqual(1, MoraProgramada.Revisar());
            Assert.IsNull(MoraProgramada.Revisar());
        });

        [TestMethod]
        public void M04_LosDiasDeMoraSeConfiguran() => Ejecutar(() =>
        {
            var p = PolizaDeMaria();
            FijarConfiguracion("MORA_DIAS", "5");
            DiasDeMora(p, 6);
            Assert.AreEqual(1, new BO_Cuota().ControlarMora());
        });

        // Decision de M-04: las polizas anteriores no tienen cuotas y no se suspenden.
        [TestMethod]
        public void M04_UnaPolizaSinCuotasNoEntraEnElControl() => Ejecutar(() =>
        {
            var p = PolizaDeMaria();
            Sql($"DELETE Cuota WHERE PolizaId = {p.Id}");
            Hoy(DateTime.Today.AddDays(200));
            Assert.AreEqual(0, new BO_Cuota().ControlarMora());
            Assert.AreEqual(EstadoPoliza.Vigente, EstadoDe(p.Id));
        });

        // ---- Pago ----

        [TestMethod]
        public void M04_PagarTodasLasVencidasReactiva() => Ejecutar(() =>
        {
            OperarComo("operador");
            var p = PolizaDeMaria();
            var bo = new BO_Cuota();
            Hoy(CuotasDe(p.Id)[2].FechaVencimiento.AddDays(5));   // la 2 y la 3 vencidas
            Assert.IsTrue(bo.ControlarMora(p.Id));
            Assert.AreEqual(2, bo.ListarVencidas().Count);

            Assert.IsFalse(bo.RegistrarPago(CuotasDe(p.Id)[1].Id, MedioPago.Efectivo), "Queda otra vencida");
            Assert.AreEqual(EstadoPoliza.Suspendida, EstadoDe(p.Id));
            Assert.IsTrue(bo.RegistrarPago(CuotasDe(p.Id)[2].Id, MedioPago.TarjetaDebito));
            Assert.AreEqual(EstadoPoliza.Vigente, EstadoDe(p.Id));
            Assert.AreEqual(TipoEndoso.Activar, new DAL_EndosoPoliza().UltimoNoRevertido(p.Id).TipoEndoso);

            var pagada = CuotasDe(p.Id)[2];
            Assert.AreEqual(MedioPago.TarjetaDebito, pagada.MedioPago);
            Assert.AreEqual(DateTime.Today, pagada.FechaPago.Value.Date);
            Assert.IsFalse(bo.ControlarMora(p.Id));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void M04_UnaSuspensionPorOtroMotivoNoSeLevantaAlPagar() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var p = PolizaDeMaria();
            new BO_Poliza().Suspender(p.Id, "Pedido del cliente");
            Hoy(CuotasDe(p.Id)[1].FechaVencimiento.AddDays(3));
            Assert.IsFalse(new BO_Cuota().RegistrarPago(CuotasDe(p.Id)[1].Id, MedioPago.Efectivo));
            Assert.AreEqual(EstadoPoliza.Suspendida, EstadoDe(p.Id));
        });

        [TestMethod]
        public void M04_ConMoraNoSeReactivaAMano() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var p = PolizaDeMaria();
            DiasDeMora(p, 40);
            new BO_Cuota().ControlarMora(p.Id);
            Rechaza<ExcepcionEndoso>("ERR_ENDOSO_REACTIVAR_MORA", () => new BO_Poliza().Reactivar(p.Id));
            Assert.AreEqual(EstadoPoliza.Suspendida, EstadoDe(p.Id));
        });

        [TestMethod]
        public void M04_ElPagoExigePatente_YNoSeRepite() => Ejecutar(() =>
        {
            var p = PolizaDeMaria();
            var bo = new BO_Cuota();
            var id = CuotasDe(p.Id)[1].Id;
            OperarComo("webmaster");
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.RegistrarPago(id, MedioPago.Efectivo));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.ListarVencidas());
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.ListarPorPoliza(p.Id));
            foreach (var usuario in new[] { "operador", "supervisor", "admin" })
            {
                OperarComo(usuario);
                bo.ObtenerParaPagar(id);
            }
            Rechaza<ExcepcionNegocio>("ERR_CUOTA_MEDIO", () => bo.RegistrarPago(id, (MedioPago)99));
            bo.RegistrarPago(id, MedioPago.Transferencia);
            Rechaza<ExcepcionNegocio>("ERR_CUOTA_PAGADA", () => bo.RegistrarPago(id, MedioPago.Transferencia));
            OperarComo("admin");
            Assert.AreEqual(1, BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Cuotas" }).Eventos.Count(e => e.Descripcion.Contains("cuota 2/12")));
        });

        [TestMethod]
        public void M04_DeUnaPolizaCanceladaSoloSeCobraLoVencidoHastaEntonces() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var p = PolizaDeMaria();
            new BO_Poliza().Cancelar(p.Id, "Pedido del cliente");
            Hoy(DateTime.Today.AddDays(120));
            var bo = new BO_Cuota();
            Assert.AreEqual(0, bo.ListarVencidas().Count);
            Rechaza<ExcepcionNegocio>("ERR_CUOTA_POLIZA_CANCELADA", () => bo.RegistrarPago(CuotasDe(p.Id)[1].Id, MedioPago.Efectivo));
            Assert.AreEqual(0, bo.ControlarMora());
        });

        // ---- Renovacion ----

        [TestMethod]
        public void M04_RenovarAgregaCuotas_YDeshacerLasQuitaSiNoSePagaron() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var p = PolizaDeMaria();
            var bo = new BO_Poliza();
            var invoker = new PolizaCommandInvoker(p.Id);
            bo.Renovar(p.Id, 6, invoker);
            var nuevas = CuotasDe(p.Id).Skip(12).ToList();
            Assert.AreEqual(6, nuevas.Count);
            Assert.AreEqual(13, nuevas[0].Numero);
            Assert.AreEqual(p.FechaFin, nuevas[0].FechaVencimiento);
            Assert.AreEqual(BO_Poliza.PrimaDelPeriodo(p.Prima, 6), nuevas.Sum(c => c.Importe));

            bo.DeshacerUltimoEndoso(p.Id, invoker);
            Assert.AreEqual(12, CuotasDe(p.Id).Count);
            Assert.AreEqual("", Diferencias());

            bo.Renovar(p.Id, 6, invoker);
            new BO_Cuota().RegistrarPago(CuotasDe(p.Id)[12].Id, MedioPago.Efectivo);
            Rechaza<ExcepcionEndoso>("ERR_ENDOSO_DESHACER_CUOTA_PAGADA", () => bo.DeshacerUltimoEndoso(p.Id, invoker));
            Assert.AreEqual(18, CuotasDe(p.Id).Count);
            Assert.AreEqual(EstadoPoliza.Renovada, EstadoDe(p.Id));
            Assert.AreEqual("", Diferencias());
        });

        // ---- Reporte y demo ----

        [TestMethod]
        public void M04_ReporteDeMora() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var p = PolizaDeMaria();
            var cuotas = CuotasDe(p.Id);
            Hoy(cuotas[2].FechaVencimiento.AddDays(4));
            var bo = new BO_Reportes();
            var fila = bo.Mora().Single();
            Assert.AreEqual(p.NumeroPoliza, fila.NumeroPoliza);
            Assert.AreEqual(2, fila.Cuotas);
            Assert.AreEqual(cuotas[1].Importe + cuotas[2].Importe, fila.Importe);
            Assert.AreEqual((BO_Cuota.Hoy() - cuotas[1].FechaVencimiento).Days, fila.Dias);

            var csv = Encoding.UTF8.GetString(bo.ExportarCsv(TipoReporte.Mora, DateTime.Today, DateTime.Today, 30));
            StringAssert.Contains(csv, p.NumeroPoliza);
            Assert.IsTrue(bo.ExportarPdf(TipoReporte.Mora, DateTime.Today, DateTime.Today, 30).Length > 500);
            OperarComo("operador");
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Mora());
        });

        [TestMethod]
        public void M04_LaDemoTieneUnaPolizaEnMora_QueSeReactivaAlPagar() => Ejecutar(() =>
        {
            DatosDemoHistoricos.AsegurarPolizaEnMora();
            var polizas = Contar("Poliza");
            DatosDemoHistoricos.AsegurarPolizaEnMora();   // una sola vez
            Assert.AreEqual(polizas, Contar("Poliza"));

            OperarComo("operador");
            var bo = new BO_Cuota();
            var vencidas = bo.ListarVencidas();
            Assert.AreEqual(2, vencidas.Count);
            var id = vencidas[0].PolizaId;
            Assert.AreEqual(EstadoPoliza.Suspendida, EstadoDe(id));
            Assert.AreEqual("", Diferencias());
            bo.RegistrarPago(vencidas[0].Id, MedioPago.Efectivo);
            Assert.IsTrue(bo.RegistrarPago(vencidas[1].Id, MedioPago.Efectivo));
            Assert.AreEqual(EstadoPoliza.Vigente, EstadoDe(id));
            Assert.AreEqual("", Diferencias());
        });
    }
}
