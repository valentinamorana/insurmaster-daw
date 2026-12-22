using System;
using System.Linq;
using System.Text;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-08: permisos de los reportes, consultas contra la base y exportacion.
    [TestClass]
    public class ReportesIntegracionTests
    {
        private static readonly DateTime Desde = DateTime.Today.AddDays(-BO_Reportes.MaxDiasRango);
        private static string EnRango(string columna) => $"{columna} >= '{Desde:yyyyMMdd}'";
        private static readonly DateTime Hasta = DateTime.Today;

        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        [TestMethod]
        public void RF08_VerReportesLaTienenAdministradorYSupervisor_NoElOperador() => Ejecutar(() =>
        {
            foreach (var usuario in new[] { "admin", "supervisor" })
            {
                OperarComo(usuario);
                new BO_Reportes().Conversion(Desde, Hasta);
                new BO_Reportes().PorVencer(30);
            }
            OperarComo("operador");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Reportes().Conversion(Desde, Hasta));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Reportes().Primas(Desde, Hasta));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Reportes().PorVencer(30));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Reportes().ExportarCsv(TipoReporte.Conversion, Desde, Hasta, 30));
        });

        [TestMethod]
        public void RF08_ElReporteDeSeguridadEsSoloDelWebmaster() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Reportes().Seguridad(Desde, Hasta));
            OperarComo("admin");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Reportes().ExportarPdf(TipoReporte.Seguridad, Desde, Hasta, 30));
            OperarComo("webmaster");
            new BO_Reportes().Seguridad(Desde, Hasta);
            // El webmaster no tiene VER_REPORTES: ve solo seguridad.
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Reportes().Conversion(Desde, Hasta));
        });

        [TestMethod]
        public void RF08_ConversionYPrimas_CoincidenConLaBase() => Ejecutar(() =>
        {
            OperarComo("admin");
            var bo = new BO_Reportes();
            var conv = bo.Conversion(Desde, Hasta);
            Assert.AreEqual(Contar("Cotizacion WHERE " + EnRango("Fecha")), conv.Total.Cotizadas);
            Assert.AreEqual(Contar("Cotizacion WHERE Estado = 2 AND " + EnRango("Fecha")), conv.Total.Convertidas);
            Assert.AreEqual(Contar("Cotizacion WHERE (Estado = 3 OR (Estado = 1 AND VigenteHasta < CAST(GETDATE() AS DATE))) AND " + EnRango("Fecha")), conv.Total.Vencidas);

            var primas = bo.Primas(Desde, Hasta);
            Assert.AreEqual(Contar("Poliza WHERE Estado <> 2 AND " + EnRango("FechaCreacion")), primas.Polizas);
            Assert.AreEqual(Convert.ToDecimal(Sql("SELECT ISNULL(SUM(Prima), 0) FROM Poliza WHERE Estado <> 2 AND " + EnRango("FechaCreacion"))), primas.Total);
            Assert.AreEqual(primas.Total, primas.PorZona.Sum(g => g.Monto));
            Assert.AreEqual(primas.Total, primas.PorProducto.Sum(g => g.Monto));

            // Un periodo vacio no rompe.
            var vacio = bo.Primas(new DateTime(2001, 1, 1), new DateTime(2001, 1, 31));
            Assert.AreEqual(0, vacio.Polizas);
            Assert.AreEqual(0m, vacio.Total);
        });

        [TestMethod]
        public void RF08_PorVencer_SoloVigentesDentroDelPlazo() => Ejecutar(() =>
        {
            OperarComo("admin");
            var hoy = DateTime.Today;
            var id = (int)Sql("SELECT MIN(Id) FROM Poliza WHERE Estado = 1");
            // Por fuera de la app: alcanza para el reporte (no se verifica integridad aca).
            Sql($"UPDATE Poliza SET FechaFin = '{hoy.AddDays(45):yyyyMMdd}' WHERE Id = {id}");

            var bo = new BO_Reportes();
            Assert.IsFalse(bo.PorVencer(30).Any(p => p.Id == id));
            var en60 = bo.PorVencer(60).Single(p => p.Id == id);
            Assert.AreEqual(45, en60.Dias);
            Assert.IsFalse(string.IsNullOrWhiteSpace(en60.Cliente.Replace(",", "")), "El nombre del cliente se descifra para mostrarlo");
            Assert.IsTrue(bo.PorVencer(90).Any(p => p.Id == id));
            Assert.IsTrue(bo.PorVencer(90).All(p => p.Dias >= 0 && p.Dias <= 90));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.PorVencer(45));
        });

        [TestMethod]
        public void RF08_Seguridad_CuentaIntentosBloqueosEIncidencias() => Ejecutar(() =>
        {
            var antes = Contar("IntentoLogin");
            DesdeIp("203.0.113.9");
            new BO_Usuario().IniciarSesion("operador2", "mal1");
            new BO_Usuario().IniciarSesion("operador2", "mal2");
            new BO_Usuario().IniciarSesion("operador2", "mal3");   // tercer intento: bloquea

            OperarComo("webmaster");
            var r = new BO_Reportes().Seguridad(DateTime.Today, DateTime.Today);
            Assert.AreEqual(Contar("IntentoLogin WHERE Fecha >= CAST(GETDATE() AS DATE)"), r.IntentosPorResultado.Sum(g => g.Cantidad));
            Assert.IsTrue(r.IntentosPorResultado.Single(g => g.Grupo == "ContrasenaIncorrecta").Cantidad >= 3);
            Assert.AreEqual(1, r.BloqueosUsuarioAutomaticos);
            Assert.AreEqual(Contar("Usuario WHERE Bloqueado = 1 AND Activo = 1"), r.UsuariosBloqueadosAhora);
            Assert.IsTrue(r.UsuariosBloqueadosAhora >= 1);
            Assert.AreEqual(Contar("Incidencia WHERE FechaDeteccion >= CAST(GETDATE() AS DATE)"), r.IncidenciasPorEstado.Sum(g => g.Cantidad));
        });

        [TestMethod]
        public void RF08_ExportarDejaRegistroYGeneraCsvYPdf() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var eventos = Contar("EventoBitacora WHERE Modulo = 'Reportes'");
            var bo = new BO_Reportes();

            var csv = bo.ExportarCsv(TipoReporte.Primas, Desde, Hasta, 30);
            CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, csv.Take(3).ToArray());
            var texto = Encoding.UTF8.GetString(csv, 3, csv.Length - 3);
            var lineas = texto.Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.AreEqual("Por producto", lineas[0]);
            Assert.AreEqual("Producto;Pólizas;Prima", lineas[1]);

            var pdf = bo.ExportarPdf(TipoReporte.Conversion, Desde, Hasta, 30);
            Assert.AreEqual("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
            bo.ExportarPdf(TipoReporte.PorVencer, Desde, Hasta, 90);

            Assert.AreEqual(eventos + 3, Contar("EventoBitacora WHERE Modulo = 'Reportes'"));
            SinDiferencias();
        });

        [TestMethod]
        public void RF08_RangoInvalido() => Ejecutar(() =>
        {
            OperarComo("admin");
            var bo = new BO_Reportes();
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Conversion(Hasta, Hasta.AddDays(-1)));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Primas(Hasta.AddYears(-4), Hasta));
        });
    }
}
