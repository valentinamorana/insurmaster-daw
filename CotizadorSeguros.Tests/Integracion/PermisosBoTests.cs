using System;
using System.Collections.Generic;
using System.IO;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Auditoria A-04: las operaciones que antes dependian solo de la pagina ahora
    // repiten el control de la patente en la BO. Una pagina o un endpoint nuevo sin
    // control no las deja abiertas.
    //
    // "webmaster" (semilla: WEBMASTER y VER_BITACORA) no tiene ninguna patente del
    // negocio; "operador" no tiene VER_BITACORA. El control va antes de validar los
    // datos, asi que alcanza con datos vacios o ids inexistentes.
    [TestClass]
    public class PermisosBoTests
    {
        private static void SinPermiso(string que, Action accion)
        {
            var ex = Assert.ThrowsException<ExcepcionNegocio>(accion, que);
            Assert.AreEqual(Textos.T("ERR_SIN_PERMISO"), ex.Message, que);
        }

        private static IEnumerable<KeyValuePair<string, Action>> OperacionesDelNegocio()
        {
            var familiaId = (int)Sql("SELECT MIN(Id) FROM Componente WHERE TipoComponente = 'Familia'");
            var patenteId = (int)Sql("SELECT MIN(Id) FROM Componente WHERE TipoComponente = 'Patente'");
            var ops = new Dictionary<string, Action>
            {
                ["Producto.Alta"] = () => new BO_Producto().Alta(new Producto()),
                ["Producto.Modificar"] = () => new BO_Producto().Modificar(new Producto()),
                ["Producto.Baja"] = () => new BO_Producto().Baja(-1),
                ["TipoCobertura.Alta"] = () => new BO_TipoCobertura().Alta(new TipoCobertura()),
                ["TipoCobertura.Modificar"] = () => new BO_TipoCobertura().Modificar(new TipoCobertura()),
                ["TipoCobertura.Baja"] = () => new BO_TipoCobertura().Baja(-1),
                ["FactorRiesgo.Alta"] = () => new BO_FactorRiesgo().Alta(new FactorRiesgo()),
                ["FactorRiesgo.Modificar"] = () => new BO_FactorRiesgo().Modificar(new FactorRiesgo()),
                ["FactorRiesgo.Baja"] = () => new BO_FactorRiesgo().Baja(-1),
                ["Descuento.Alta"] = () => new BO_Descuento().Alta(new Descuento()),
                ["Descuento.Modificar"] = () => new BO_Descuento().Modificar(new Descuento()),
                ["Descuento.Baja"] = () => new BO_Descuento().Baja(-1),
                ["Idioma.Alta"] = () => new BO_Idioma().Alta(new Idioma(), out _),
                ["Idioma.Modificar"] = () => new BO_Idioma().Modificar(new Idioma()),
                ["Idioma.EstablecerDefecto"] = () => new BO_Idioma().EstablecerDefecto(-1),
                ["Idioma.Baja"] = () => new BO_Idioma().Baja(-1),
                ["Idioma.AltaTraduccion"] = () => new BO_Idioma().AltaTraduccion(new Traduccion()),
                ["Idioma.ModificarTraduccion"] = () => new BO_Idioma().ModificarTraduccion(new Traduccion()),
                ["Idioma.EliminarTraduccion"] = () => new BO_Idioma().EliminarTraduccion(-1),
                ["Patente.ActualizarNombrePatente"] = () => new BO_Patente().ActualizarNombrePatente(patenteId, "Otro nombre"),
                ["Patente.CrearFamilia"] = () => new BO_Patente().CrearFamilia("Familia nueva"),
                ["Patente.GuardarFamilia"] = () => new BO_Patente().GuardarFamilia(familiaId, "Otro nombre", new int[0]),
                ["Patente.Baja (familia)"] = () => new BO_Patente().Baja(familiaId),
                ["Patente.Baja (patente)"] = () => new BO_Patente().Baja(patenteId),
                ["Vehiculo.Alta"] = () => new BO_Vehiculo().Alta(new Vehiculo()),
                ["Vehiculo.Modificar"] = () => new BO_Vehiculo().Modificar(new Vehiculo()),
                ["Vehiculo.Baja"] = () => new BO_Vehiculo().Baja(-1),
                ["Cliente.Alta"] = () => new BO_Cliente().Alta(new Cliente()),
                ["Cliente.Modificar"] = () => new BO_Cliente().Modificar(new Cliente()),
                ["Cliente.Baja"] = () => new BO_Cliente().Baja(-1),
                ["Cliente.ImportarXml"] = () => new BO_Cliente().ImportarXml(new MemoryStream(), null, out _),
                ["Cotizacion.Cotizar"] = () => new BO_Cotizacion().Cotizar(-1, new List<int> { -1 }, -1, -1, 12),
                ["Cotizacion.CambiarEstado"] = () => new BO_Cotizacion().CambiarEstado(-1, EstadoCotizacion.Cancelada),
            };
            return ops;
        }

        [TestMethod]
        public void A04_SinLaPatente_LaBoRechazaCadaOperacion() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            var componentes = Contar("Componente");
            foreach (var op in OperacionesDelNegocio()) SinPermiso(op.Key, op.Value);
            Assert.AreEqual(componentes, Contar("Componente"), "no se creo ninguna familia");

            OperarComo("operador");
            SinPermiso("Bitacora.Listar", () => BO_Bitacora.Listar(new FiltroBitacora()));
            SinPermiso("Bitacora.ExportarPdfUltimosDias", () => BO_Bitacora.ExportarPdfUltimosDias(1));
        });

        [TestMethod]
        public void A04_SinSesion_LaBoRechazaCadaOperacion() => Ejecutar(() =>
        {
            DesdeIp("10.0.0.1");
            foreach (var op in OperacionesDelNegocio()) SinPermiso(op.Key, op.Value);
            SinPermiso("Bitacora.Listar", () => BO_Bitacora.Listar(new FiltroBitacora()));
        });

        // Con la patente, el control deja pasar: las operaciones siguen funcionando.
        [TestMethod]
        public void A04_ConLaPatente_LaOperacionSigue() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            Assert.IsTrue(BO_Bitacora.Listar(new FiltroBitacora { TamanioPagina = 1 }).TotalRegistros > 0);

            OperarComo("admin");
            var id = new BO_Patente().CrearFamilia("Auditoria A04");
            Assert.IsTrue(id > 0);
            new BO_Patente().Baja(id);
        });
    }
}
