using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // M-05: historial de cambios campo por campo, y su script 016.
    [TestClass]
    public class HistorialCambiosTests
    {
        private const string Script = "016_auditoria_cambios.sql";
        private const string DniMaria = "37843948";

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        private static List<AuditoriaCambio> Cambios(string tabla, int id) => new DAL_AuditoriaCambio().ListarDe(tabla, id, 100);
        private static string Campos(string tabla, int id) => string.Join(",", Cambios(tabla, id).Select(c => c.Campo).OrderBy(c => c, StringComparer.Ordinal));

        [TestMethod]
        public void M05_EditarUnCliente_UnaFilaPorCampoQueCambio_YNingunaPorLosDemas() => Ejecutar(() =>
        {
            OperarComo("operador");
            var bo = new BO_Cliente();
            var c = bo.ObtenerPorDni(DniMaria);
            var (telefono, siniestros) = (c.Telefono, c.AntecedentesNegativos);
            c.Telefono = "11-5555-0101";
            c.AntecedentesNegativos = !siniestros;
            bo.Modificar(c);

            var cambios = Cambios("Cliente", c.Id);
            Assert.AreEqual("AntecedentesNegativos,Telefono", Campos("Cliente", c.Id));
            var t = cambios.Single(x => x.Campo == "Telefono");
            Assert.AreEqual(telefono ?? "", t.ValorAnterior ?? "");
            Assert.AreEqual("11-5555-0101", t.ValorNuevo);
            Assert.AreEqual("operador", t.NombreUsuario);

            bo.Modificar(bo.ObtenerPorId(c.Id));   // guardar sin cambiar nada
            Assert.AreEqual(2, Contar("AuditoriaCambio"));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void M05_LosValoresQuedanCifrados_YSellados() => Ejecutar(() =>
        {
            OperarComo("operador");
            var bo = new BO_Cliente();
            var c = bo.ObtenerPorDni(DniMaria);
            var anterior = c.Email;
            c.Email = "nuevo.mail@example.com";
            bo.Modificar(c);
            // Los dos emails completos: un patron corto como '%@%.%' lo cumplian a veces los
            // bytes al azar del cifrado y la prueba fallaba sin motivo.
            foreach (var tipo in new[] { "VARCHAR(MAX)", "NVARCHAR(MAX)" })
                Assert.AreEqual(0, Contar($"AuditoriaCambio WHERE CONVERT({tipo}, ValorNuevo) LIKE '%nuevo.mail@example.com%' OR CONVERT({tipo}, ValorAnterior) LIKE '%{anterior}%'"));
            Assert.AreEqual(1, Contar("AuditoriaCambio WHERE ValorNuevo IS NOT NULL AND DVH IS NOT NULL"));
            Assert.AreEqual("", Diferencias());
            Sql("UPDATE AuditoriaCambio SET UsuarioId = NULL");
            StringAssert.Contains(Diferencias(), "AuditoriaCambio");
        });

        [TestMethod]
        public void M05_SiElCambioNoSeGuarda_NoQuedaEnElHistorial() => Ejecutar(() =>
        {
            OperarComo("operador");
            var c = new BO_Cliente().ObtenerPorDni(DniMaria);
            c.Telefono = "11-5555-0102";
            using (new UnidadDeTrabajo()) new BO_Cliente().Modificar(c);   // sin Confirmar
            Assert.AreEqual(0, Contar("AuditoriaCambio"));
            // Y al reves: si el historial no se puede escribir, el cambio no se guarda.
            Sql("ALTER TABLE AuditoriaCambio ADD CONSTRAINT CK_Prueba CHECK (Id < 0)");
            Assert.ThrowsException<SqlException>(() => new BO_Cliente().Modificar(c));
            Assert.AreNotEqual("11-5555-0102", new BO_Cliente().ObtenerPorId(c.Id).Telefono);
        });

        [TestMethod]
        public void M05_LaContrasenaNuncaAparece() => Ejecutar(() =>
        {
            OperarComo("admin");
            var bo = new BO_Usuario();
            var u = bo.Listar().First(x => x.NombreUsuario == "operador");
            var hash = (string)Sql($"SELECT PasswordHash FROM Usuario WHERE Id = {u.Id}");
            var completo = bo.ObtenerPorId(u.Id);
            bo.Modificar(u.Id, "operador.nuevo@example.com", "OtraClave#2026", completo.Componentes.Select(c => c.Id).ToList());
            Assert.AreNotEqual(hash, (string)Sql($"SELECT PasswordHash FROM Usuario WHERE Id = {u.Id}"), "La clave tiene que haber cambiado");
            Assert.AreEqual("Email", Campos("Usuario", u.Id));
            foreach (var c in Cambios("Usuario", u.Id))
                foreach (var v in new[] { c.ValorAnterior ?? "", c.ValorNuevo ?? "" })
                    Assert.IsFalse(v.Contains("OtraClave") || v.Contains("$") || v.Contains(hash), c.Campo);
        });

        // Una columna nueva tiene que decidirse: se registra (y con su nombre traducido) o no.
        [TestMethod]
        public void M05_TodaColumnaEstaDecidida_YTraducida() => Ejecutar(() =>
        {
            foreach (var tabla in HistorialDeCambios.Tablas.Where(x => x != HistorialDeCambios.Configuracion))
            {
                var campos = HistorialDeCambios.CamposDe(tabla).ToList();
                var columnas = ((string)Sql($"SELECT STRING_AGG(CAST(name AS NVARCHAR(MAX)), ',') FROM sys.columns WHERE object_id = OBJECT_ID('{tabla}')")).Split(',');
                Assert.AreEqual("", string.Join(",", columnas.Except(campos).Except(HistorialDeCambios.NoRegistrados)), tabla + ": sin decidir");
                Assert.AreEqual("", string.Join(",", campos.Except(columnas)), tabla + ": no existen");
                Assert.IsFalse(campos.Intersect(HistorialDeCambios.NoRegistrados).Any(), tabla);
                foreach (var campo in campos)
                    Assert.IsNotNull(TraduccionesSemilla.TextoDeFabrica("CAMBIOS_CAMPO_" + campo.ToUpperInvariant(), "en"), campo);
                Assert.IsNotNull(TraduccionesSemilla.TextoDeFabrica("CAMBIOS_TABLA_" + tabla.ToUpperInvariant(), "en"), tabla);
            }
        });

        [TestMethod]
        public void M05_CatalogosVehiculoYConfiguracion() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            var producto = new DAL_Producto().Listar().First();
            producto.PrimaBase += 10.5m;
            new DAL_Producto().Modificar(producto);
            Assert.AreEqual("PrimaBase", Campos("Producto", producto.Id));

            var cobertura = new DAL_TipoCobertura().Listar().First();
            cobertura.Nombre += " X";
            new DAL_TipoCobertura().Modificar(cobertura);
            Assert.AreEqual("Nombre", Campos("TipoCobertura", cobertura.Id));

            var factor = new DAL_FactorRiesgo().Listar().First();
            factor.Multiplicador += 0.0125m;
            new DAL_FactorRiesgo().Modificar(factor);
            Assert.AreEqual("Multiplicador", Campos("FactorRiesgo", factor.Id));

            var descuento = new DAL_Descuento().Listar().First();
            new DAL_Descuento().Baja(descuento.Id, null);
            Assert.AreEqual("Activo", Campos("Descuento", descuento.Id));
            Assert.AreEqual("False", Cambios("Descuento", descuento.Id)[0].ValorNuevo);

            OperarComo("supervisor");   // el webmaster no tiene ABM_VEHICULO (auditoria A-04)
            var vehiculo = new BO_Vehiculo().ListarPorCliente(new BO_Cliente().ObtenerPorDni(DniMaria).Id).First();
            vehiculo.NumeroMotor = "MOTORNUEVO1";
            new BO_Vehiculo().Modificar(vehiculo);
            Assert.AreEqual("NumeroMotor", Campos("Vehiculo", vehiculo.Id));

            OperarComo("webmaster");

            BO_Configuracion.Guardar(new Dictionary<string, string> { ["MORA_DIAS"] = "45" });
            var conf = BO_HistorialCambios.Listar(new FiltroCambios { Tabla = "Configuracion" });
            Assert.AreEqual(1, conf.Total);
            Assert.AreEqual("MORA_DIAS 30 45", $"{conf.Cambios[0].Campo} {conf.Cambios[0].ValorAnterior} {conf.Cambios[0].ValorNuevo}");
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void M05_PermisosFiltrosYPdf() => Ejecutar(() =>
        {
            OperarComo("operador");
            var c = new BO_Cliente().ObtenerPorDni(DniMaria);
            c.Telefono = "11-5555-0103";
            new BO_Cliente().Modificar(c);
            Assert.AreEqual(1, BO_HistorialCambios.ListarDe("Cliente", c.Id).Count);
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_HistorialCambios.ListarDe("Usuario", 1));
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_HistorialCambios.ListarDe("Producto", 1));
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_HistorialCambios.Listar(new FiltroCambios()));
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_HistorialCambios.ExportarPdf(new FiltroCambios()));

            OperarComo("webmaster");
            int Total(FiltroCambios f) => BO_HistorialCambios.Listar(f).Total;
            var usuario = BO_HistorialCambios.ListarUsuarios().Single();
            Assert.AreEqual("operador", usuario.Value);
            Assert.AreEqual(1, Total(new FiltroCambios { Tabla = "Cliente", UsuarioId = usuario.Key, Desde = DateTime.Today, Hasta = DateTime.Today }));
            Assert.AreEqual(0, Total(new FiltroCambios { Tabla = "Vehiculo" }));
            Assert.AreEqual(0, Total(new FiltroCambios { UsuarioId = -1 }));
            Assert.AreEqual(0, Total(new FiltroCambios { Desde = DateTime.Today.AddDays(1) }));
            Assert.AreEqual(0, Total(new FiltroCambios { Hasta = DateTime.Today.AddDays(-1) }));
            Assert.ThrowsException<ExcepcionNegocio>(() => Total(new FiltroCambios { Desde = DateTime.Today, Hasta = DateTime.Today.AddDays(-1) }));

            var pdf = BO_HistorialCambios.ExportarPdf(new FiltroCambios());
            Assert.AreEqual("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
            Assert.AreEqual(1, BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Historial" }).Eventos.Count);
        });

        [TestMethod]
        public void Script016_QuedaComoElDdl_YNoRecreaUnaTablaBorrada() => Ejecutar(() =>
        {
            const string esquema = @"SELECT CONCAT(
                (SELECT STRING_AGG(CONCAT(CAST(COLUMN_NAME AS NVARCHAR(MAX)), ':', DATA_TYPE, ':', CHARACTER_MAXIMUM_LENGTH, ':', IS_NULLABLE), ',')
                    WITHIN GROUP (ORDER BY ORDINAL_POSITION) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'AuditoriaCambio'), '|',
                (SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY name) FROM sys.indexes WHERE object_id = OBJECT_ID('AuditoriaCambio')))";
            var antes = (string)Sql(esquema);
            Sql("DROP TABLE AuditoriaCambio");
            Assert.ThrowsException<SqlException>(() => Migracion010Tests.CorrerScript(Script));
            Assert.AreEqual(0, Contar("sys.tables WHERE name = 'AuditoriaCambio'"));

            Sql("DELETE FROM DigitoVerificador WHERE Tabla = 'AuditoriaCambio'");
            Migracion010Tests.CorrerScript(Script);
            Migracion010Tests.CorrerScript(Script);   // idempotente
            Assert.AreEqual(antes, (string)Sql(esquema));
            Assert.AreEqual("", Diferencias());
        });
    }
}
