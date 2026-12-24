using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Auditoria A-10: reglas de BO_Patente sobre el arbol de familias y patentes.
    [TestClass]
    public class PatentesFamiliasTests
    {
        private static readonly BO_Patente Bo = new BO_Patente();

        private static int Id(string codigo) => (int)Sql($"SELECT Id FROM Componente WHERE Codigo = '{codigo}'");
        private static int IdFamilia(string nombre) => (int)Sql($"SELECT Id FROM Componente WHERE Nombre = '{nombre}' AND TipoComponente = 'Familia'");
        private static int[] Hijos(int familia) => ((Familia)Bo.ObtenerComponente(familia)).Hijos.Select(h => h.Id).OrderBy(x => x).ToArray();

        private static void Rechaza(string clave, Action accion, params object[] datos) =>
            Assert.AreEqual(Textos.T(clave, datos), Assert.ThrowsException<ExcepcionNegocio>(accion, clave).Message);

        private static void IntegridadSana() => Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar()));

        // ---- Ciclos ----

        [TestMethod]
        public void A10_NoSePuedeCrearUnCicloEntreFamilias() => Ejecutar(() =>
        {
            OperarComo("admin");
            int a = Bo.CrearFamilia("Familia A"), b = Bo.CrearFamilia("Familia B"), c = Bo.CrearFamilia("Familia C");
            Bo.GuardarFamilia(a, "Familia A", new[] { b });
            Bo.GuardarFamilia(b, "Familia B", new[] { c });

            Rechaza("ERR_FAMILIA_SE_CONTIENE", () => Bo.GuardarFamilia(a, "Familia A", new[] { a, b }));
            Rechaza("ERR_FAMILIA_CICLO", () => Bo.GuardarFamilia(b, "Familia B", new[] { c, a }), "Familia A", "Familia B");
            // Indirecto (A > B > C > A), y con el nombre cambiado: no queda nada a medias.
            Rechaza("ERR_FAMILIA_CICLO", () => Bo.GuardarFamilia(c, "Otro nombre", new[] { a }), "Familia A", "Familia C");

            CollectionAssert.AreEqual(new[] { b }, Hijos(a));
            CollectionAssert.AreEqual(new[] { c }, Hijos(b));
            Assert.AreEqual(0, Hijos(c).Length);
            Assert.AreEqual("Familia C", Bo.ObtenerComponente(c).Nombre);
            IntegridadSana();
        });

        // ---- Familias y patentes de sistema ----

        [TestMethod]
        public void A10_LasFamiliasDeSistemaNoSeBorranNiPierdenNada() => Ejecutar(() =>
        {
            OperarComo("admin");
            var familias = Bo.ListarFamilias();
            Assert.IsTrue(familias.Count >= 4 && familias.All(f => f.EsSistema), "las de la semilla son de sistema");
            foreach (var f in familias) Rechaza("ERR_COMPONENTE_SISTEMA_BAJA", () => Bo.Baja(f.Id));
            foreach (var p in Bo.ListarPatentes()) Rechaza("ERR_COMPONENTE_SISTEMA_BAJA", () => Bo.Baja(p.Id));

            var operador = IdFamilia("Operador");
            var hijos = Hijos(operador);
            Rechaza("ERR_FAMILIA_SISTEMA", () => Bo.GuardarFamilia(operador, "Vendedor", hijos));
            Rechaza("ERR_FAMILIA_SISTEMA", () => Bo.GuardarFamilia(operador, "Operador", hijos.Skip(1)));
            CollectionAssert.AreEqual(hijos, Hijos(operador));

            // Agregarles si se puede.
            Bo.GuardarFamilia(operador, "Operador", hijos.Concat(new[] { Id(CodigoPatente.VerReportes) }));
            Assert.AreEqual(hijos.Length + 1, Hijos(operador).Length);
            IntegridadSana();
        });

        // ---- WEBMASTER ----

        [TestMethod]
        public void A10_UnaFamiliaConWebmasterSoloLaEditaUnWebmaster() => Ejecutar(() =>
        {
            OperarComo("admin");
            int webmaster = Id(CodigoPatente.Webmaster), deSistema = IdFamilia("Webmaster");
            var familia = Bo.CrearFamilia("Soporte");
            Rechaza("ERR_FAMILIA_SOLO_WEBMASTER", () => Bo.GuardarFamilia(familia, "Soporte", new[] { webmaster }));
            // Tampoco a traves de una familia que la contiene.
            Rechaza("ERR_FAMILIA_SOLO_WEBMASTER", () => Bo.GuardarFamilia(familia, "Soporte", new[] { deSistema }));
            Assert.AreEqual(0, Hijos(familia).Length);

            // El webmaster, con el ABM de familias, si puede.
            AsignarPatente("webmaster", CodigoPatente.AbmFamilia);
            OperarComo("webmaster");
            Bo.GuardarFamilia(familia, "Soporte", new[] { webmaster });
            CollectionAssert.AreEqual(new[] { webmaster }, Hijos(familia));

            // Y ya con WEBMASTER adentro, admin no la puede renombrar ni sacarsela.
            OperarComo("admin");
            Rechaza("ERR_FAMILIA_SOLO_WEBMASTER", () => Bo.GuardarFamilia(familia, "Soporte dos", new[] { webmaster }));
            Rechaza("ERR_FAMILIA_SOLO_WEBMASTER", () => Bo.GuardarFamilia(familia, "Soporte", new int[0]));
            CollectionAssert.AreEqual(new[] { webmaster }, Hijos(familia));
            IntegridadSana();
        });

        // ---- Permisos: cada operacion pide su patente ----

        [TestMethod]
        public void A10_SinLaPatenteCorrespondienteNoSePuedeEditar() => Ejecutar(() =>
        {
            OperarComo("admin");
            var familia = Bo.CrearFamilia("Mesa de ayuda");
            var patente = Id(CodigoPatente.Cotizar);
            var nombre = Bo.ObtenerComponente(patente).Nombre;

            // Con ABM_PATENTE sola no se tocan las familias.
            AsignarPatente("operador", CodigoPatente.AbmPatente);
            OperarComo("operador");
            Rechaza("ERR_SIN_PERMISO", () => Bo.CrearFamilia("Otra"));
            Rechaza("ERR_SIN_PERMISO", () => Bo.GuardarFamilia(familia, "Otra", new int[0]));
            Rechaza("ERR_SIN_PERMISO", () => Bo.Baja(familia));
            Bo.ActualizarNombrePatente(patente, "Cotizar seguros");
            Assert.AreEqual("Cotizar seguros", Bo.ObtenerComponente(patente).Nombre);
            Assert.AreEqual(CodigoPatente.Cotizar, ((Patente)Bo.ObtenerComponente(patente)).Codigo, "el codigo no cambia");

            // Con ABM_FAMILIA sola no se tocan las patentes.
            AsignarPatente("webmaster", CodigoPatente.AbmFamilia);
            OperarComo("webmaster");
            Rechaza("ERR_SIN_PERMISO", () => Bo.ActualizarNombrePatente(patente, nombre));
            Rechaza("ERR_SIN_PERMISO", () => Bo.Baja(patente));
            Bo.GuardarFamilia(familia, "Mesa de ayuda dos", new[] { patente });
            Assert.AreEqual("Mesa de ayuda dos", Bo.ObtenerComponente(familia).Nombre);
            IntegridadSana();
        });

        // ---- Alta, baja y datos ----

        [TestMethod]
        public void A10_UnaFamiliaEnUsoNoSeBorra_YAlBorrarlaSeVacia() => Ejecutar(() =>
        {
            OperarComo("admin");
            int madre = Bo.CrearFamilia("Madre"), hija = Bo.CrearFamilia("Hija"), cotizar = Id(CodigoPatente.Cotizar);
            Bo.GuardarFamilia(hija, "Hija", new[] { cotizar });
            Bo.GuardarFamilia(madre, "Madre", new[] { hija });
            Rechaza("ERR_COMPONENTE_EN_FAMILIAS", () => Bo.Baja(hija), "Madre");
            Bo.GuardarFamilia(madre, "Madre", new int[0]);

            var usuario = (int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'operador'");
            Sql($"INSERT INTO UsuarioComponente (UsuarioId, ComponenteId, DVH) VALUES ({usuario}, {hija}, '" +
                VerificadorIntegridad.CalcularDVH(new UsuarioComponente { UsuarioId = usuario, ComponenteId = hija }) + "')");
            VerificadorIntegridad.RecalcularDVVUsuarioComponente();
            Rechaza("ERR_COMPONENTE_EN_USUARIOS", () => Bo.Baja(hija), "operador");
            Sql($"DELETE FROM UsuarioComponente WHERE ComponenteId = {hija}");
            VerificadorIntegridad.RecalcularDVVUsuarioComponente();

            Bo.Baja(hija);
            Assert.AreEqual(0, Contar($"FamiliaHijo WHERE FamiliaId = {hija}"));
            Assert.AreEqual(false, Sql($"SELECT Activo FROM Componente WHERE Id = {hija}"));
            Rechaza("ERR_COMPONENTE_DADO_DE_BAJA", () => Bo.GuardarFamilia(madre, "Madre", new[] { hija }), "Hija");
            IntegridadSana();
            Assert.IsTrue(Bo.CrearFamilia("Hija") > hija, "el nombre de una familia dada de baja se puede volver a usar");
        });

        [TestMethod]
        public void A10_LosDatosInvalidosSeRechazan() => Ejecutar(() =>
        {
            OperarComo("admin");
            var familia = Bo.CrearFamilia("  Ventas  ");
            Assert.AreEqual("Ventas", Bo.ObtenerComponente(familia).Nombre);
            Rechaza("ERR_FAMILIA_NOMBRE_EXISTE", () => Bo.CrearFamilia("VENTAS"), "VENTAS");
            Rechaza("ERR_PATENTE_NOMBRE_REQUERIDO", () => Bo.CrearFamilia(" "));
            Rechaza("ERR_PATENTE_NOMBRE_LARGO", () => Bo.CrearFamilia("ab"));
            Rechaza("ERR_FAMILIA_NOMBRE_OTRA", () => Bo.GuardarFamilia(familia, "operador", new int[0]), "operador");
            Rechaza("ERR_FAMILIA_NO_EXISTE", () => Bo.GuardarFamilia(-1, "Nada", null));
            Rechaza("ERR_COMPONENTE_NO_DISPONIBLE", () => Bo.GuardarFamilia(familia, "Ventas", new[] { -1 }));
            Rechaza("ERR_COMPONENTE_NO_EXISTE", () => Bo.Baja(-1));
            Rechaza("ERR_PATENTE_NO_EXISTE", () => Bo.ActualizarNombrePatente(familia, "Una familia"));

            var registros = Contar("EventoBitacora");
            Bo.GuardarFamilia(familia, "Ventas", null);   // sin cambios no se escribe nada
            Assert.AreEqual(registros, Contar("EventoBitacora"));
        });
    }
}
