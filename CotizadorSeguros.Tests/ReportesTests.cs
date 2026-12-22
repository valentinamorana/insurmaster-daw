using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Documentos;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // RF-08: calculos de los reportes con datos conocidos y formato del CSV.
    [TestClass]
    public class ReportesTests
    {
        private static readonly DateTime Hoy = new DateTime(2026, 12, 21);

        private static FilaCotizacionReporte Cot(int mes, int dia, EstadoCotizacion estado, int venceEnDias = 30) =>
            new FilaCotizacionReporte { Fecha = new DateTime(2026, mes, dia), Estado = estado, VigenteHasta = new DateTime(2026, mes, dia).AddDays(venceEnDias) };

        [TestMethod]
        public void RF08_Conversion_TotalesYPorcentajePorMes()
        {
            var filas = new List<FilaCotizacionReporte>
            {
                // Octubre: 4 cotizadas, 1 convertida, 1 vencida, 1 activa que ya vencio (cuenta
                // como vencida), 1 cancelada.
                Cot(10, 3, EstadoCotizacion.Convertida),
                Cot(10, 5, EstadoCotizacion.Vencida),
                Cot(10, 8, EstadoCotizacion.Activa, venceEnDias: 15),
                Cot(10, 9, EstadoCotizacion.Cancelada),
                // Diciembre: 2 cotizadas, 2 convertidas; una activa todavia vigente.
                Cot(12, 1, EstadoCotizacion.Convertida),
                Cot(12, 2, EstadoCotizacion.Convertida),
                Cot(12, 20, EstadoCotizacion.Activa, venceEnDias: 30),
            };
            var r = BO_Reportes.CalcularConversion(filas, new DateTime(2026, 10, 1), new DateTime(2026, 12, 31), Hoy);

            Assert.AreEqual(7, r.Total.Cotizadas);
            Assert.AreEqual(3, r.Total.Convertidas);
            Assert.AreEqual(2, r.Total.Vencidas);
            Assert.AreEqual(100.0 * 3 / 7, r.Total.PorcentajeConversion.Value, 1e-9);

            // Noviembre aparece aunque no tenga cotizaciones (la evolucion no salta meses).
            CollectionAssert.AreEqual(new[] { 10, 11, 12 }, r.PorMes.Select(m => m.Mes).ToArray());
            var oct = r.PorMes[0];
            Assert.AreEqual(4, oct.Cotizadas); Assert.AreEqual(1, oct.Convertidas); Assert.AreEqual(2, oct.Vencidas);
            Assert.AreEqual(25.0, oct.PorcentajeConversion.Value, 1e-9);
            Assert.AreEqual(0, r.PorMes[1].Cotizadas);
            Assert.IsNull(r.PorMes[1].PorcentajeConversion, "Sin cotizaciones el porcentaje no es 0: no hay");
            Assert.AreEqual(3, r.PorMes[2].Cotizadas); Assert.AreEqual(2, r.PorMes[2].Convertidas); Assert.AreEqual(0, r.PorMes[2].Vencidas);

            // La suma de los meses da el total.
            Assert.AreEqual(r.Total.Cotizadas, r.PorMes.Sum(m => m.Cotizadas));
            Assert.AreEqual(r.Total.Convertidas, r.PorMes.Sum(m => m.Convertidas));
            Assert.AreEqual(r.Total.Vencidas, r.PorMes.Sum(m => m.Vencidas));
        }

        [TestMethod]
        public void RF08_Conversion_SinDatos()
        {
            var r = BO_Reportes.CalcularConversion(new FilaCotizacionReporte[0], new DateTime(2026, 12, 1), new DateTime(2026, 12, 21), Hoy);
            Assert.AreEqual(0, r.Total.Cotizadas);
            Assert.IsNull(r.Total.PorcentajeConversion);
            Assert.AreEqual(1, r.PorMes.Count);
        }

        private static FilaPrimaReporte P(int mes, string producto, string cobertura, string zona, decimal prima) =>
            new FilaPrimaReporte { Fecha = new DateTime(2026, mes, 10), Producto = producto, Cobertura = cobertura, Zona = zona, Prima = prima };

        [TestMethod]
        public void RF08_Primas_TotalesPorGrupo()
        {
            var filas = new[]
            {
                P(11, "Auto", "Terceros", "1406", 1000.50m),
                P(11, "Auto", "Todo riesgo", "1406", 3000m),
                P(12, "Moto", "Terceros", null, 500m),
                P(12, "Auto", "Terceros", " 1406 ", 1500m),
                P(12, "Moto", "Terceros", "", 250.25m),
            };
            var r = BO_Reportes.CalcularPrimas(filas, "(sin zona)");

            Assert.AreEqual(5, r.Polizas);
            Assert.AreEqual(6250.75m, r.Total);

            CollectionAssert.AreEqual(new[] { "Auto|3|5500.50", "Moto|2|750.25" },
                r.PorProducto.Select(g => $"{g.Grupo}|{g.Cantidad}|{g.Monto:0.00}".Replace(',', '.')).ToArray());
            CollectionAssert.AreEqual(new[] { "Terceros|4|3250.75", "Todo riesgo|1|3000.00" },
                r.PorCobertura.Select(g => $"{g.Grupo}|{g.Cantidad}|{g.Monto:0.00}".Replace(',', '.')).ToArray());
            // Sin codigo postal (nulo o vacio) va a un solo grupo; los espacios no separan zonas.
            CollectionAssert.AreEqual(new[] { "1406|3|5500.50", "(sin zona)|2|750.25" },
                r.PorZona.Select(g => $"{g.Grupo}|{g.Cantidad}|{g.Monto:0.00}".Replace(',', '.')).ToArray());
            // Por mes, en orden cronologico.
            CollectionAssert.AreEqual(new[] { "2026-11|2|4000.50", "2026-12|3|2250.25" },
                r.PorMes.Select(g => $"{g.Grupo}|{g.Cantidad}|{g.Monto:0.00}".Replace(',', '.')).ToArray());

            // Cada agrupacion suma el total.
            foreach (var grupos in new[] { r.PorProducto, r.PorCobertura, r.PorZona, r.PorMes })
            {
                Assert.AreEqual(r.Total, grupos.Sum(g => g.Monto));
                Assert.AreEqual(r.Polizas, grupos.Sum(g => g.Cantidad));
            }
        }

        [TestMethod]
        public void RF08_Csv_PuntoYComa_Utf8ConBom_YComillas()
        {
            var bytes = ExportadorCsv.Generar(new List<IList<string>>
            {
                new[] { "Producto", "Prima" },
                new[] { "Póliza; ñandú", "1234,56" },
                new[] { "Con \"comillas\"", "-12,5" },
                new[] { "Dos\nrenglones", "" },
            });
            CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray(), "Falta el BOM de UTF-8");
            var texto = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            Assert.AreEqual(
                "Producto;Prima\r\n" +
                "\"Póliza; ñandú\";1234,56\r\n" +
                "\"Con \"\"comillas\"\"\";-12,5\r\n" +
                "\"Dos\nrenglones\";\r\n", texto);
        }

        [TestMethod]
        public void RF08_Csv_NoDejaFormulasEjecutables()
        {
            Assert.AreEqual("'=1+1", ExportadorCsv.Celda("=1+1"));
            Assert.AreEqual("'+54 11", ExportadorCsv.Celda("+54 11"));
            Assert.AreEqual("'@SUMA(A1)", ExportadorCsv.Celda("@SUMA(A1)"));
            Assert.AreEqual("'-2+3", ExportadorCsv.Celda("-2+3"));
            Assert.AreEqual("-1234,50", ExportadorCsv.Celda("-1234,50"), "Un numero negativo no es una formula");
            Assert.AreEqual("\"'=HIPERVINCULO(\"\"x\"\";\"\"y\"\")\"", ExportadorCsv.Celda("=HIPERVINCULO(\"x\";\"y\")"));
        }
    }
}
