using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-06: incidencias automaticas, reportes de los usuarios y su gestion.
    [TestClass]
    public class IncidenciasTests
    {
        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        private static int Incidencias(string tipo) => Contar($"Incidencia WHERE Tipo = '{tipo}'");

        // Una modificacion directa en la base, sin pasar por la app.
        private static void Adulterar(string nombre) =>
            Sql($"UPDATE Producto SET Nombre = '{nombre}' WHERE Id = (SELECT MIN(Id) FROM Producto)");

        [TestMethod]
        public void RF06_UnUpdateDirectoAbreUnaIncidenciaDeIntegridad_YOtroEnLaHoraNoAbreOtra() => Ejecutar(() =>
        {
            Adulterar("Adulterado 1");
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "Producto"));

            var inc = Sql("SELECT Tipo + '|' + Origen + '|' + Estado + '|' + Severidad + '|' + Titulo FROM Incidencia");
            Assert.AreEqual("Integridad|Automatica|Abierta|Critical|INCIDENCIA_TIT_INTEGRIDAD", inc);
            StringAssert.StartsWith((string)Sql("SELECT Numero FROM Incidencia"), "INC-" + DateTime.Now.ToString("yyyyMMdd") + "-001");

            // La verificacion periodica que sigue viendo lo mismo no suma nada.
            VerificadorIntegridad.Verificar();
            Assert.AreEqual(1, (int)Sql("SELECT Ocurrencias FROM Incidencia"));

            // Otra falla distinta dentro de la hora: se suma a la misma incidencia.
            Sql("UPDATE TipoCobertura SET Nombre = 'Adulterada' WHERE Id = (SELECT MIN(Id) FROM TipoCobertura)");
            VerificadorIntegridad.Verificar();
            Assert.AreEqual(1, Incidencias("Integridad"));
            Assert.AreEqual(2, (int)Sql("SELECT Ocurrencias FROM Incidencia"));
            Assert.AreEqual(2, Contar("IncidenciaHistorial"));

            // La descripcion va cifrada: el texto no esta en claro en la tabla.
            Assert.AreEqual(0, Contar("Incidencia WHERE CAST(Descripcion AS NVARCHAR(MAX)) LIKE '%Producto%'"));
        });

        [TestMethod]
        public void RF06_PasadaLaHora_UnaFallaNuevaAbreOtraIncidencia() => Ejecutar(() =>
        {
            var reloj = DateTime.Now;
            BO_Incidencia.Ahora = () => reloj;
            Adulterar("Adulterado 1");
            VerificadorIntegridad.Verificar();

            reloj = reloj.AddMinutes(61);
            Sql("UPDATE TipoCobertura SET Nombre = 'Adulterada' WHERE Id = (SELECT MIN(Id) FROM TipoCobertura)");
            VerificadorIntegridad.Verificar();
            Assert.AreEqual(2, Incidencias("Integridad"));
        });

        [TestMethod]
        public void RF06_ElBloqueoDeUnaIpYLaInyeccionAbrenIncidenciasDeSeguridadSeparadas() => Ejecutar(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                DesdeIp("203.0.113.50");
                new BO_Usuario().IniciarSesion("intruso" + (i % 3), "x" + i);
            }
            DesdeIp("198.51.100.7");
            new BO_Usuario().IniciarSesion("admin' OR '1'='1", "x");
            DesdeIp("198.51.100.8");
            new BO_Usuario().IniciarSesion("x'; DROP TABLE Usuario; --", "x");

            Assert.AreEqual(1, Contar("Incidencia WHERE Tipo = 'Seguridad' AND Fuente = 'BloqueoIp' AND Severidad = 'Critical'"));
            Assert.AreEqual(1, Contar("Incidencia WHERE Tipo = 'Seguridad' AND Fuente = 'Inyeccion' AND Ocurrencias = 2"));
            // Quedan vinculadas al evento de la bitacora que las origino.
            Assert.AreEqual(0, Contar("Incidencia WHERE EventoBitacoraId IS NULL"));
            SinDiferencias();
        });

        [TestMethod]
        public void RF06_ElWebmasterLlevaLaIncidenciaDeAbiertaACerradaConComentariosEnElHistorial() => Ejecutar(() =>
        {
            Adulterar("Adulterado");
            VerificadorIntegridad.Verificar();
            var id = (int)Sql("SELECT Id FROM Incidencia");

            OperarComo("webmaster");
            var bo = new BO_Incidencia();
            var webmaster = (int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'webmaster'");
            bo.Asignar(id, webmaster, null);
            bo.CambiarEstado(id, EstadoIncidencia.EnAnalisis, "Reviso el producto modificado");
            bo.CambiarEstado(id, EstadoIncidencia.Resuelta, "Se restauro el nombre original", "Restore del backup de anoche");
            bo.CambiarEstado(id, EstadoIncidencia.Cerrada, "Verificado sin diferencias");

            var inc = bo.ObtenerDetalle(id, out var historial);
            Assert.AreEqual(EstadoIncidencia.Cerrada, inc.Estado);
            Assert.AreEqual("webmaster", inc.NombreAsignadaA);
            Assert.IsNotNull(inc.FechaResolucion);
            Assert.IsNotNull(inc.FechaCierre);
            Assert.AreEqual("Restore del backup de anoche", inc.AccionesTomadas);
            CollectionAssert.AreEqual(
                new[] { "Abierta", "Abierta", "EnAnalisis", "Resuelta", "Cerrada" },
                historial.Select(h => h.EstadoNuevo.ToString()).ToArray());
            Assert.AreEqual("Verificado sin diferencias", historial.Last().Comentario);
            Assert.AreEqual("webmaster", historial.Last().NombreUsuario);

            // Cerrada es final, y el comentario es obligatorio.
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.CambiarEstado(id, EstadoIncidencia.Abierta, "Reabro"));
            // La cerrada no recibe eventos nuevos: otra falla abre otra.
            Sql("UPDATE TipoCobertura SET Nombre = 'Adulterada' WHERE Id = (SELECT MIN(Id) FROM TipoCobertura)");
            VerificadorIntegridad.Verificar();
            Assert.AreEqual(2, Incidencias("Integridad"));
            var nueva = (int)Sql("SELECT MAX(Id) FROM Incidencia");
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.CambiarEstado(nueva, EstadoIncidencia.EnAnalisis, "  "));
            Assert.AreEqual(1, Contar($"IncidenciaHistorial WHERE IncidenciaId = {nueva}"));
        });

        [TestMethod]
        public void RF06_ElCambioDeEstadoQuedaEnElHistorial_YReabrirBorraLaResolucion() => Ejecutar(() =>
        {
            OperarComo("operador");
            new BO_Incidencia().Reportar("No carga la grilla", "Ver las cotizaciones", "~/Cotizaciones.aspx", null);
            var id = (int)Sql("SELECT Id FROM Incidencia");

            OperarComo("webmaster");
            var bo = new BO_Incidencia();
            bo.CambiarEstado(id, EstadoIncidencia.Resuelta, "Se reinicio el pool");
            Assert.AreEqual(1, Contar($"Incidencia WHERE Id = {id} AND FechaResolucion IS NOT NULL"));
            bo.CambiarEstado(id, EstadoIncidencia.EnAnalisis, "Volvio a pasar");
            Assert.AreEqual(1, Contar($"Incidencia WHERE Id = {id} AND FechaResolucion IS NULL AND Estado = 'EnAnalisis'"));
            Assert.AreEqual(1, Contar($"IncidenciaHistorial WHERE IncidenciaId = {id} AND EstadoAnterior = 'Resuelta' AND EstadoNuevo = 'EnAnalisis' AND Comentario = 'Volvio a pasar'"));
            SinDiferencias();
        });

        [TestMethod]
        public void RF06_UnOperadorReporta_VeSoloSusReportes_YNoGestiona() => Ejecutar(() =>
        {
            OperarComo("operador2");
            new BO_Incidencia().Reportar("Otro problema", "Que ande", "~/Default.aspx", null);
            var ajena = (int)Sql("SELECT Id FROM Incidencia");
            Adulterar("Adulterado");
            VerificadorIntegridad.Verificar();
            var automatica = (int)Sql("SELECT Id FROM Incidencia WHERE Origen = 'Automatica'");

            OperarComo("operador");
            var bo = new BO_Incidencia();
            var numero = bo.Reportar("El PDF sale en blanco", "Que se vea la poliza", "~/PolizaDetalle.aspx", "2026-12-21 10:00:00 NullReferenceException en ~/PolizaDetalle.aspx");
            StringAssert.StartsWith(numero, "INC-");

            var mias = bo.MisReportes();
            Assert.AreEqual(1, mias.Count);
            Assert.AreEqual(numero, mias[0].Numero);
            Assert.AreEqual(TipoIncidencia.Funcional, mias[0].Tipo);
            Assert.AreEqual(OrigenIncidencia.ReportadaPorUsuario, mias[0].Origen);
            StringAssert.Contains(mias[0].Descripcion, "~/PolizaDetalle.aspx");
            StringAssert.Contains(mias[0].Descripcion, "NullReferenceException");

            // Ve el estado y el historial de la suya...
            bo.ObtenerDetalle(mias[0].Id, out var historial);
            Assert.AreEqual(1, historial.Count);
            // ...pero no las de otros ni las automaticas, ni la lista general.
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.ObtenerDetalle(ajena, out _));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.ObtenerDetalle(automatica, out _));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Listar(new FiltroIncidencia()));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.CambiarEstado(mias[0].Id, EstadoIncidencia.Cerrada, "Cierro yo"));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Indicadores());

            // El webmaster ve todas.
            OperarComo("webmaster");
            Assert.AreEqual(3, new BO_Incidencia().Listar(new FiltroIncidencia()).Count);
            // La unica diferencia es la del producto adulterado a proposito.
            Assert.IsTrue(VerificadorIntegridad.Verificar().All(d => d.Tabla == "Producto"));
        });

        [TestMethod]
        public void RF06_ElReporteValidaLosCamposYLimitaLaCantidadPorHora() => Ejecutar(() =>
        {
            OperarComo("operador");
            var bo = new BO_Incidencia();
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Reportar("", "algo", "-", null));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Reportar("algo", new string('x', 1001), "-", null));
            for (var i = 0; i < BO_Incidencia.MaxReportesPorHora; i++) bo.Reportar("Problema " + i, "Que ande", "-", null);
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Reportar("Uno mas", "Que ande", "-", null));
            Assert.AreEqual(BO_Incidencia.MaxReportesPorHora, Contar("Incidencia"));
            // Numeros correlativos del dia.
            Assert.AreEqual(1, Contar($"Incidencia WHERE Numero = 'INC-{DateTime.Now:yyyyMMdd}-010'"));
        });

        [TestMethod]
        public void RF06_FiltrosEIndicadoresDelTablero() => Ejecutar(() =>
        {
            var reloj = DateTime.Now.AddHours(-10);
            BO_Incidencia.Ahora = () => reloj;
            OperarComo("operador");
            new BO_Incidencia().Reportar("Uno", "Que ande", "-", null);
            new BO_Incidencia().Reportar("Dos", "Que ande", "-", null);
            new BO_Incidencia().Reportar("Tres", "Que ande", "-", null);
            var ids = new[] { 1, 2, 3 }.Select(n => (int)Sql($"SELECT Id FROM Incidencia WHERE Numero LIKE '%-00{n}'")).ToArray();

            OperarComo("webmaster");
            var bo = new BO_Incidencia();
            reloj = reloj.AddHours(2);                 // resuelta en 2 h: dentro del objetivo
            bo.CambiarEstado(ids[0], EstadoIncidencia.Resuelta, "Listo");
            reloj = reloj.AddHours(4);                 // resuelta en 6 h: fuera
            bo.CambiarEstado(ids[1], EstadoIncidencia.Cerrada, "Listo");

            var ind = bo.Indicadores();
            Assert.AreEqual(1, ind.Abiertas);
            Assert.AreEqual(2, ind.Resueltas);
            Assert.AreEqual(1, ind.ResueltasEnObjetivo);
            Assert.AreEqual(50.0, ind.PorcentajeEnObjetivo);

            Assert.AreEqual(1, bo.Listar(new FiltroIncidencia { Estado = EstadoIncidencia.Cerrada }).Count);
            Assert.AreEqual(3, bo.Listar(new FiltroIncidencia { Tipo = TipoIncidencia.Funcional }).Count);
            Assert.AreEqual(0, bo.Listar(new FiltroIncidencia { Tipo = TipoIncidencia.Seguridad }).Count);
            Assert.AreEqual(0, bo.Listar(new FiltroIncidencia { Desde = DateTime.Today.AddDays(1) }).Count);
        });

        [TestMethod]
        public void RF06_ElResponsableTieneQueGestionarIncidencias() => Ejecutar(() =>
        {
            OperarComo("operador");
            new BO_Incidencia().Reportar("Uno", "Que ande", "-", null);
            var id = (int)Sql("SELECT Id FROM Incidencia");
            var operador = (int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'operador'");

            OperarComo("webmaster");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Incidencia().Asignar(id, operador, null));
            CollectionAssert.AreEqual(new[] { "webmaster" }, new BO_Incidencia().ListarResponsables().Select(u => u.NombreUsuario).ToArray());
        });

        [TestMethod]
        public void RF06_TocarUnaIncidenciaEnLaBaseSeDetecta() => Ejecutar(() =>
        {
            OperarComo("operador");
            new BO_Incidencia().Reportar("Uno", "Que ande", "-", null);
            SinDiferencias();
            Sql("UPDATE Incidencia SET Estado = 'Cerrada'");
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "Incidencia"));
        });
    }
}
