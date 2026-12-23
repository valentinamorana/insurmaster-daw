using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-09: configuracion del webmaster, validada por rango y registrada en la bitacora.
    [TestClass]
    public class ConfiguracionTests
    {
        private static int Eventos() => Contar("EventoBitacora WHERE Modulo = 'Configuracion'");

        private static Dictionary<string, string> Valores(params string[] claveValor)
        {
            var d = new Dictionary<string, string>();
            for (var i = 0; i < claveValor.Length; i += 2) d[claveValor[i]] = claveValor[i + 1];
            return d;
        }

        [TestMethod]
        public void RF09_SoloElWebmasterVeYCambiaLaConfiguracion() => Ejecutar(() =>
        {
            foreach (var usuario in new[] { "admin", "supervisor", "operador" })
            {
                OperarComo(usuario);
                Assert.ThrowsException<ExcepcionNegocio>(() => BO_Configuracion.Listar(), usuario);
                Assert.ThrowsException<ExcepcionNegocio>(() => BO_Configuracion.Guardar(Valores("SESION_MINUTOS", "30")), usuario);
            }
            OperarComo("webmaster");
            var lista = BO_Configuracion.Listar();
            CollectionAssert.AreEqual(new[]
            {
                "SESION_MINUTOS", "LOGIN_INTENTOS_BLOQUEO", "SEGURIDAD_IP_FALLOS", "SEGURIDAD_IP_USUARIOS",
                "SEGURIDAD_IP_VENTANA_MINUTOS", "SEGURIDAD_IP_BLOQUEO_MINUTOS", "RECUPERACION_MINUTOS", "SINIESTROS_ANIOS",
                "MORA_DIAS", "ALERTAS_CORREO"
            }, lista.Select(p => p.Clave).ToArray());
            Assert.AreEqual(20, lista[0].Valor);
            Assert.AreEqual(3, lista[1].Valor);
            Assert.IsTrue(lista.All(p => p.Minimo <= p.PorDefecto && p.PorDefecto <= p.Maximo));
        });

        [TestMethod]
        public void RF09_UnValorFueraDeRangoNoGuardaNada() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            var eventos = Eventos();
            foreach (var malo in new[] { "1", "11", "", "3.5", "-3", "abc", "99999999999" })
                Assert.ThrowsException<ExcepcionNegocio>(() =>
                    BO_Configuracion.Guardar(Valores("SESION_MINUTOS", "45", "LOGIN_INTENTOS_BLOQUEO", malo)), malo);
            Assert.ThrowsException<ExcepcionNegocio>(() => BO_Configuracion.Guardar(Valores("OTRA_CLAVE", "5")));

            // Ni el valor valido que venia junto con el invalido.
            Assert.AreEqual(20, BO_Configuracion.SesionMinutos);
            Assert.AreEqual(eventos, Eventos());
        });

        [TestMethod]
        public void RF09_CadaCambioQuedaEnLaBitacora_YLoQueNoCambioNo() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            var eventos = Eventos();
            var cambios = BO_Configuracion.Guardar(Valores(
                "SESION_MINUTOS", "45", "LOGIN_INTENTOS_BLOQUEO", "5", "SEGURIDAD_IP_FALLOS", "10", "RECUPERACION_MINUTOS", "60"));
            // SEGURIDAD_IP_FALLOS no estaba guardado (se usaba el 10 por defecto): guardarlo
            // tambien queda registrado, aclarando que antes no habia valor.
            CollectionAssert.AreEquivalent(new[] { "SESION_MINUTOS", "LOGIN_INTENTOS_BLOQUEO", "SEGURIDAD_IP_FALLOS", "RECUPERACION_MINUTOS" }, cambios);
            Assert.AreEqual(eventos + 4, Eventos());
            // La descripcion va cifrada en la tabla: se lee con la BO.
            var textos = BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = "Configuracion", TamanioPagina = 100 }).Eventos.Select(ev => ev.Descripcion).ToList();
            Assert.AreEqual(1, textos.Count(t => t.StartsWith("SEGURIDAD_IP_FALLOS: 10 -> 10 (guardado antes: sin valor)")));
            Assert.AreEqual(1, textos.Count(t => t.StartsWith("LOGIN_INTENTOS_BLOQUEO: 3 -> 5")));

            Assert.AreEqual(45, BO_Configuracion.SesionMinutos);
            Assert.AreEqual(5, BO_Configuracion.IntentosBloqueo);
            Assert.AreEqual(60, BO_RecuperacionClave.MinutosVencimiento());

            // Guardar lo mismo otra vez no registra nada.
            Assert.AreEqual(0, BO_Configuracion.Guardar(Valores("SESION_MINUTOS", "45")).Count);
            Assert.AreEqual(eventos + 4, Eventos());
        });

        [TestMethod]
        public void RF09_LosUmbralesDeActividadSospechosaSalenDeLaConfiguracion() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            BO_Configuracion.Guardar(Valores("SEGURIDAD_IP_FALLOS", "4", "SEGURIDAD_IP_USUARIOS", "2",
                                             "SEGURIDAD_IP_VENTANA_MINUTOS", "30", "SEGURIDAD_IP_BLOQUEO_MINUTOS", "60"));
            Assert.AreEqual(4, DetectorActividadSospechosa.FallosIp);
            Assert.AreEqual(2, DetectorActividadSospechosa.UsuariosIp);
            Assert.AreEqual(30, DetectorActividadSospechosa.VentanaMinutos);
            Assert.AreEqual(60, DetectorActividadSospechosa.BloqueoMinutos);
        });

        [TestMethod]
        public void RF09_ConCincoIntentosConfigurados_ElCuartoNoBloqueaYElQuintoSi() => Ejecutar(() =>
        {
            OperarComo("webmaster");
            BO_Configuracion.Guardar(Valores("LOGIN_INTENTOS_BLOQUEO", "5"));
            var clave = FijarClave("operador2");

            DesdeIp("192.0.2.10");
            ResultadoAcceso r = null;
            for (var i = 1; i <= 4; i++) r = new BO_Usuario().IniciarSesion("operador2", "mal" + i);
            StringAssert.Contains(r.MensajeError, " 5 ");
            Assert.AreEqual(false, (bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador2'"));

            new BO_Usuario().IniciarSesion("operador2", "mal5");
            Assert.AreEqual(true, (bool)Sql("SELECT Bloqueado FROM Usuario WHERE NombreUsuario = 'operador2'"));
            Assert.IsFalse(new BO_Usuario().IniciarSesion("operador2", clave).Exito);
        });

        // Un valor cambiado a mano en la base, fuera de rango, no apaga la proteccion:
        // se usa el valor por defecto.
        [TestMethod]
        public void RF09_UnValorAdulteradoFueraDeRangoUsaElValorPorDefecto() => Ejecutar(() =>
        {
            Sql(@"MERGE Configuracion AS t USING (SELECT 'LOGIN_INTENTOS_BLOQUEO' AS Clave) s ON t.Clave = s.Clave
                  WHEN MATCHED THEN UPDATE SET Valor = '1000'
                  WHEN NOT MATCHED THEN INSERT (Clave, Valor) VALUES ('LOGIN_INTENTOS_BLOQUEO', '1000');");
            Assert.AreEqual(3, BO_Configuracion.IntentosBloqueo);
            Sql("UPDATE Configuracion SET Valor = 'x' WHERE Clave = 'LOGIN_INTENTOS_BLOQUEO'");
            Assert.AreEqual(3, BO_Configuracion.IntentosBloqueo);
            Sql("UPDATE Configuracion SET Valor = '0' WHERE Clave = 'LOGIN_INTENTOS_BLOQUEO'");
            Assert.AreEqual(3, BO_Configuracion.IntentosBloqueo);

            // Y desde el 011 la tabla tiene DVH: el cambio por fuera de la app se detecta.
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "Configuracion"));
        });
    }
}
