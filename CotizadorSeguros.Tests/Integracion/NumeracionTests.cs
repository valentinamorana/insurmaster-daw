using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Numero de cotizacion y de poliza: correlativo dentro del segundo, sin choques con
    // altas simultaneas (antes el final era al azar y podia repetirse).
    [TestClass]
    public class NumeracionTests
    {
        private const int Hilos = 16;
        private const int PorHilo = 15;

        // Todos los hilos arrancan juntos.
        private static List<string> EnParalelo(int hilos, Action<int> accion)
        {
            var errores = new ConcurrentQueue<string>();
            using (var salida = new ManualResetEventSlim())
            {
                var lista = Enumerable.Range(0, hilos).Select(n => new Thread(() =>
                {
                    salida.Wait();
                    try { accion(n); } catch (Exception ex) { errores.Enqueue(ex.Message); }
                })).ToList();
                lista.ForEach(h => h.Start());
                salida.Set();
                lista.ForEach(h => h.Join());
            }
            return errores.ToList();
        }

        // Un vehiculo sin poliza, igual al de la cotizacion modelo.
        private static Vehiculo VehiculoNuevo(Cotizacion modelo, int n)
        {
            var original = new BO_Vehiculo().ObtenerPorId(modelo.Vehiculos[0].VehiculoId);
            var v = new Vehiculo
            {
                ClienteId = original.ClienteId, Patente = "ZZ" + n.ToString("000") + "ZZ", Marca = original.Marca, Modelo = original.Modelo,
                AnioFabricacion = original.AnioFabricacion, TipoVehiculo = original.TipoVehiculo, ValorMercado = original.ValorMercado
            };
            new BO_Vehiculo().Alta(v);
            return v;
        }

        private static Cotizacion Modelo() =>
            new BO_Cotizacion().ObtenerPorId((int)Sql("SELECT TOP 1 Id FROM Cotizacion ORDER BY Id"));

        [TestMethod]
        public void CotizacionesSimultaneasNoRepitenNumero() => Ejecutar(() =>
        {
            OperarComo("operador");
            var modelo = Modelo();
            var antes = Contar("Cotizacion");
            var vehiculos = new List<int> { VehiculoNuevo(modelo, 1).Id };
            var numeros = new ConcurrentBag<string>();

            var errores = EnParalelo(Hilos, _ =>
            {
                for (var i = 0; i < PorHilo; i++)
                    numeros.Add(new BO_Cotizacion().Cotizar(modelo.ClienteId, vehiculos, modelo.ProductoId, modelo.TipoCoberturaId, 12).NumeroCotizacion);
            });

            Assert.AreEqual(0, errores.Count, string.Join(" | ", errores.Distinct()));
            Assert.AreEqual(Hilos * PorHilo, numeros.Distinct().Count());
            Assert.AreEqual(antes + Hilos * PorHilo, Contar("Cotizacion"));
            foreach (var n in numeros) StringAssert.Matches(n, new Regex(@"^COT-\d{14}-\d{3,}$"));
            // Hubo varias en un mismo segundo: si no, la prueba no probaria nada.
            Assert.IsTrue(numeros.GroupBy(n => n.Substring(0, 18)).Any(g => g.Count() > 1), "No hubo altas en el mismo segundo");
            Assert.AreEqual(0, VerificadorIntegridad.Verificar().Count, "La integridad tiene que seguir sana");
        });

        [TestMethod]
        public void PolizasSimultaneasNoRepitenNumero() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var modelo = Modelo();
            var cotizaciones = Enumerable.Range(1, 12).Select(n => new BO_Cotizacion().Cotizar(modelo.ClienteId,
                new List<int> { VehiculoNuevo(modelo, n).Id }, modelo.ProductoId, modelo.TipoCoberturaId, 12).Id).ToList();

            var numeros = new ConcurrentBag<string>();
            var errores = EnParalelo(cotizaciones.Count, n => numeros.Add(new BO_Poliza().Emitir(cotizaciones[n], "MENSUAL").NumeroPoliza));

            Assert.AreEqual(0, errores.Count, string.Join(" | ", errores.Distinct()));
            Assert.AreEqual(12, numeros.Distinct().Count());
            foreach (var n in numeros) StringAssert.Matches(n, new Regex(@"^POL-\d{14}-\d{3,}$"));
            Assert.AreEqual(0, VerificadorIntegridad.Verificar().Count, "La integridad tiene que seguir sana");
        });
    }
}
