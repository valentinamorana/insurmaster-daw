using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Una modificacion o una baja sobre una tabla protegida recalcula su DVV completo.
    // Si antes de escribir el DVV ya no correspondia (filas borradas o agregadas por
    // fuera), ese recalculo tapaba la diferencia. Ahora la escritura se rechaza
    // (IntegridadComprometidaException) y la verificacion la sigue informando.
    [TestClass]
    public class IntegridadEscrituraTests
    {
        private static bool Informa(string tabla) => VerificadorIntegridad.Verificar().Any(d => d.Tabla == tabla);

        private static string Dvv(string tabla) => (string)Sql($"SELECT DVV FROM DigitoVerificador WHERE Tabla = '{tabla}'");

        private static string Valor(string clave) => (string)Sql($"SELECT Valor FROM Configuracion WHERE Clave = '{clave}'");

        // ---- Tablas con DVH generico ----

        [TestMethod]
        public void UnaFilaBorradaPorSql_NoLaTapaUnaModificacionPosterior() => Ejecutar(() =>
        {
            FijarConfiguracion("PRUEBA_A", "1");
            FijarConfiguracion("PRUEBA_B", "1");
            Assert.IsFalse(Informa("Configuracion"));
            Sql("DELETE FROM Configuracion WHERE Clave = 'PRUEBA_A';");
            var dvv = Dvv("Configuracion");
            Assert.IsTrue(Informa("Configuracion"));

            var ex = Assert.ThrowsException<IntegridadComprometidaException>(() => FijarConfiguracion("PRUEBA_B", "2"));
            Assert.AreEqual("Configuracion", ex.Tabla);

            // Rollback completo: ni el valor nuevo ni un DVV recalculado.
            Assert.AreEqual("1", Valor("PRUEBA_B"));
            Assert.AreEqual(dvv, Dvv("Configuracion"));
            Assert.IsTrue(Informa("Configuracion"));
        });

        [TestMethod]
        public void UnaBajaSobreUnaTablaAlterada_SeRechaza() => Ejecutar(() =>
        {
            var dal = new DAL_Traduccion();
            var ids = dal.ListarPorIdioma(1).OrderBy(t => t.Id).Select(t => t.Id).Take(2).ToArray();
            Sql($"DELETE FROM Traduccion WHERE Id = {ids[0]};");
            var dvv = Dvv("Traduccion");

            Assert.ThrowsException<IntegridadComprometidaException>(() => dal.Eliminar(ids[1]));
            Assert.AreEqual(1, Contar($"Traduccion WHERE Id = {ids[1]}"));
            Assert.AreEqual(dvv, Dvv("Traduccion"));
            Assert.IsTrue(Informa("Traduccion"));
        });

        [TestMethod]
        public void UnaFilaAgregadaPorSql_TampocoLaTapaUnaModificacion() => Ejecutar(() =>
        {
            FijarConfiguracion("PRUEBA_B", "1");
            Sql("INSERT INTO Configuracion (Clave, Valor, FechaModificacion) VALUES ('INYECTADA', '9', SYSDATETIME());");
            Assert.ThrowsException<IntegridadComprometidaException>(() => FijarConfiguracion("PRUEBA_B", "2"));
            Assert.IsTrue(Informa("Configuracion"));
        });

        [TestMethod]
        public void UnAltaSobreUnaTablaAlterada_SeRechaza() => Ejecutar(() =>
        {
            FijarConfiguracion("PRUEBA_A", "1");
            Sql("DELETE FROM Configuracion WHERE Clave = 'PRUEBA_A';");
            var dvv = Dvv("Configuracion");
            Assert.ThrowsException<IntegridadComprometidaException>(() => FijarConfiguracion("PRUEBA_C", "1"));
            Assert.IsNull(Valor("PRUEBA_C"));
            Assert.AreEqual(dvv, Dvv("Configuracion"));
            Assert.IsTrue(Informa("Configuracion"));
        });

        // Cada tabla con DVH generico, una por una: con el DVV alterado, sellar una fila
        // (lo que hace toda modificacion) se rechaza y el DVV queda como estaba.
        private class SelladoDirecto : BaseDAL
        {
            public void Modificar(string tabla, int id) => EscribirSellado(tabla, () => SellarFila(tabla, id));
        }

        [TestMethod]
        public void TodasLasTablasSelladas_RechazanUnaModificacionConElDvvAlterado() => Ejecutar(() =>
        {
            var probadas = 0;
            foreach (var tabla in DigitoVerificadorFila.TablasSelladas)
            {
                var id = Sql("SELECT MIN(Id) FROM " + tabla) as int?;
                if (id == null) continue;   // sin filas no hay que modificar
                Sql($"UPDATE DigitoVerificador SET DVV = 'v2:' + REPLICATE('0', 64) WHERE Tabla = '{tabla}';");
                var ex = Assert.ThrowsException<IntegridadComprometidaException>(() => new SelladoDirecto().Modificar(tabla, id.Value), tabla);
                Assert.AreEqual(tabla, ex.Tabla);
                Assert.AreEqual("v2:" + new string('0', 64), Dvv(tabla), tabla);
                probadas++;
            }
            Assert.IsTrue(probadas >= 12, "Tablas probadas: " + probadas);
        });

        [TestMethod]
        public void TodasLasTablasConDvhPropio_RechazanLaEscrituraConElDvvAlterado() => Ejecutar(() =>
        {
            foreach (var tabla in DigitoVerificadorFila.TablasDvhPropio)
            {
                Sql($"UPDATE DigitoVerificador SET DVV = REPLICATE('0', 64) WHERE Tabla = '{tabla}';");
                Assert.AreEqual(tabla, Assert.ThrowsException<IntegridadComprometidaException>(
                    () => VerificadorIntegridad.EscribirProtegido(() => { }, tabla), tabla).Tabla);
            }
        });

        // Las altas de las tablas de registro siguen andando: agregan la fila al DVV que
        // habia y, si estaba mal, sigue mal. Asi la bitacora registra lo que pasa.
        [TestMethod]
        public void LasAltasDeLaBitacora_SeAceptanYLaDiferenciaSeSigueInformando() => Ejecutar(() =>
        {
            var antes = Contar("EventoBitacora");
            Sql("UPDATE DigitoVerificador SET DVV = 'v2:' + REPLICATE('0', 64) WHERE Tabla = 'EventoBitacora';");
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Prueba", "Evento durante el problema", SeveridadBitacora.Info);
            Assert.AreEqual(antes + 1, Contar("EventoBitacora"));
            Assert.IsTrue(Informa("EventoBitacora"));
        });

        // El webmaster aprueba el estado actual con el recalculo: despues se puede
        // volver a escribir.
        [TestMethod]
        public void DespuesDelRecalculoDelWebmaster_SePuedeVolverAEscribir() => Ejecutar(() =>
        {
            FijarConfiguracion("PRUEBA_A", "1");
            FijarConfiguracion("PRUEBA_B", "1");
            Sql("DELETE FROM Configuracion WHERE Clave = 'PRUEBA_A';");
            Assert.ThrowsException<IntegridadComprometidaException>(() => FijarConfiguracion("PRUEBA_B", "2"));

            OperarComo("webmaster");
            Assert.AreEqual(ResultadoRecalculo.Realizado, VerificadorIntegridad.RecalcularTodo());
            Assert.IsFalse(Informa("Configuracion"));
            FijarConfiguracion("PRUEBA_B", "2");
            Assert.AreEqual("2", Valor("PRUEBA_B"));
        });

        // ---- Tablas con DVH propio ----

        [TestMethod]
        public void TablaConDvhPropio_ConElDvvAlterado_RechazaLaEscritura() => Ejecutar(() =>
        {
            Sql("UPDATE DigitoVerificador SET DVV = REPLICATE('0', 64) WHERE Tabla = 'Vehiculo';");
            var id = (int)Sql("SELECT TOP 1 Id FROM Vehiculo ORDER BY Id");
            var valor = Sql($"SELECT ValorAsegurado FROM Vehiculo WHERE Id = {id}");

            Assert.ThrowsException<IntegridadComprometidaException>(() =>
                VerificadorIntegridad.EscribirProtegido(() =>
                {
                    Sql($"UPDATE Vehiculo SET ValorAsegurado = ValorAsegurado + 1 WHERE Id = {id}");
                    VerificadorIntegridad.SellarVehiculo(id);
                }, VerificadorIntegridad.TablaVehiculo));

            Assert.AreEqual(new string('0', 64), Dvv("Vehiculo"));
            Assert.AreEqual(valor, Sql($"SELECT ValorAsegurado FROM Vehiculo WHERE Id = {id}"));
            Assert.IsTrue(Informa("Vehiculo"));
        });

        [TestMethod]
        public void UnVinculoDePatenteBorradoPorSql_NoLoTapaUnBloqueo() => Ejecutar(() =>
        {
            // Sacarle por SQL un rol a alguien y despues hacer algo que reselle Usuario:
            // el bloqueo manual escribe Usuario; el vinculo borrado es de UsuarioComponente.
            // Se altera el DVV de Usuario (como si se hubiera borrado una fila).
            Sql("UPDATE DigitoVerificador SET DVV = REPLICATE('1', 64) WHERE Tabla = 'Usuario';");
            OperarComo("webmaster");
            var id = (int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'operador'");

            Assert.ThrowsException<IntegridadComprometidaException>(() => new BO_Usuario().BloquearManual(id, "Prueba"));
            Assert.IsFalse((bool)Sql($"SELECT Bloqueado FROM Usuario WHERE Id = {id}"));
            Assert.AreEqual(new string('1', 64), Dvv("Usuario"));
        });

        // ---- Lo que no tiene que cortarse ----

        [TestMethod]
        public void ConUsuarioAlterado_ElLoginFallidoNoRompe() => Ejecutar(() =>
        {
            Sql("UPDATE DigitoVerificador SET DVV = REPLICATE('1', 64) WHERE Tabla = 'Usuario';");
            for (var i = 0; i < 4; i++)
                Assert.IsFalse(new BO_Usuario().IniciarSesion("webmaster", "mal" + i).Exito);
            Assert.AreEqual(new string('1', 64), Dvv("Usuario"));
        });

        [TestMethod]
        public void ConSesionActivaAlterada_LaSesionSeValidaIgual() => Ejecutar(() =>
        {
            var inicio = new DateTime(2026, 12, 22, 10, 0, 0);
            BO_SesionActiva.Ahora = () => inicio;
            DesdeIp("10.0.0.5");
            var token = Guid.NewGuid().ToString("N");
            var id = new BO_SesionActiva().Abrir((int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'webmaster'"), token, "Firefox");
            Sql("UPDATE DigitoVerificador SET DVV = 'v2:' + REPLICATE('2', 64) WHERE Tabla = 'SesionActiva';");

            // Pasados dos minutos se intentaria grabar el ultimo acceso: se rechaza, pero
            // el webmaster sigue adentro para poder restaurar.
            BO_SesionActiva.Ahora = () => inicio.AddMinutes(2);
            Assert.IsTrue(new BO_SesionActiva().Validar(id, token));
            Assert.AreEqual("v2:" + new string('2', 64), Dvv("SesionActiva"));
        });
    }
}
