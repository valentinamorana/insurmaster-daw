using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-04: asistente de ayuda por palabras clave.
    [TestClass]
    public class ChatbotTests
    {
        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        // Pregunta como el usuario indicado, con sus patentes reales.
        private static RespuestaChatbot Preguntar(string usuario, string mensaje)
        {
            OperarComo(usuario);
            return new BO_Chatbot().Responder(mensaje, BO_Usuario.ActorTienePatente);
        }

        private static string Fabrica(string clave) => TraduccionesSemilla.TextoDeFabrica(clave, "es");

        [TestMethod]
        public void RF04_OperadorPreguntaComoEmitirUnaPoliza_RecibeLosPasos() => Ejecutar(() =>
        {
            var r = Preguntar("operador", "¿cómo emito una póliza?");
            Assert.AreEqual(TipoRespuestaChatbot.Respuesta, r.Tipo);
            Assert.AreEqual(Fabrica("CHATBOT_R_EMITIR_POLIZA"), r.Texto);
            StringAssert.Contains(r.Texto, "Emitir");
        });

        [TestMethod]
        public void RF04_OperadorPreguntaPorEndosos_NoEstaDisponibleParaSuRol() => Ejecutar(() =>
        {
            var r = Preguntar("operador", "¿Cómo hago un endoso?");
            Assert.AreEqual(TipoRespuestaChatbot.SinPermiso, r.Tipo);
            Assert.AreEqual(Fabrica("CHATBOT_SIN_PERMISO"), r.Texto);
            Assert.AreEqual(0, r.Sugerencias.Count);
            Assert.IsNull(r.RespuestaId);

            // El supervisor si endosa: recibe la respuesta.
            var s = Preguntar("supervisor", "¿Cómo hago un endoso?");
            Assert.AreEqual(TipoRespuestaChatbot.Respuesta, s.Tipo);
            Assert.AreEqual(Fabrica("CHATBOT_R_ENDOSO"), s.Texto);
        });

        [TestMethod]
        public void RF04_SinAcentosMayusculasNiSignos_EncuentraIgual_YEnIngles() => Ejecutar(() =>
        {
            foreach (var m in new[] { "COMO EMITO UNA POLIZA", "¿¿Cómo   emito... una PÓLIZA??", "How do I issue a policy?" })
                Assert.AreEqual(Fabrica("CHATBOT_R_EMITIR_POLIZA"), Preguntar("operador", m).Texto, m);
        });

        [TestMethod]
        public void RF04_GanaLaRespuestaConMasPalabras() => Ejecutar(() =>
        {
            Assert.AreEqual(Fabrica("CHATBOT_R_CANCELAR_POLIZA"), Preguntar("supervisor", "¿Cómo cancelo una póliza?").Texto);
            Assert.AreEqual(Fabrica("CHATBOT_R_VEHICULO"), Preguntar("operador", "¿Cómo agrego un vehículo a un cliente?").Texto);
            Assert.AreEqual(Fabrica("CHATBOT_R_CLIENTE_VALIDADO"), Preguntar("operador", "¿Por qué un cliente queda sin validar?").Texto);
            Assert.AreEqual(Fabrica("CHATBOT_R_PERMISOS"), Preguntar("admin", "¿Cómo asigno permisos a un usuario?").Texto);
            Assert.AreEqual(Fabrica("CHATBOT_R_PDF_POLIZA"), Preguntar("operador", "quiero descargar la póliza en pdf").Texto);
        });

        // Cada pregunta de fabrica, hecha tal cual, encuentra su propia respuesta.
        [TestMethod]
        public void RF04_CadaPreguntaDeFabrica_EncuentraSuRespuesta() => Ejecutar(() =>
        {
            var bo = new BO_Chatbot();
            for (var i = 0; i < DatosSemilla.RespuestasChatbot.GetLength(0); i++)
            {
                var codigo = DatosSemilla.RespuestasChatbot[i, 0];
                foreach (var idioma in new[] { "es", "en" })
                {
                    var pregunta = TraduccionesSemilla.TextoDeFabrica("CHATBOT_P_" + codigo, idioma);
                    var r = bo.Responder(pregunta, c => true);
                    Assert.AreEqual(TraduccionesSemilla.TextoDeFabrica("CHATBOT_R_" + codigo, "es"), r.Texto, idioma + ": " + pregunta);
                }
            }
        });

        [TestMethod]
        public void RF04_NoEntendida_OfreceTresSugerenciasQueElRolPuedeVer() => Ejecutar(() =>
        {
            var r = Preguntar("webmaster", "zzz qwerty");
            Assert.AreEqual(TipoRespuestaChatbot.NoEntendida, r.Tipo);
            Assert.AreEqual(Fabrica("CHATBOT_NO_ENTENDI"), r.Texto);
            Assert.AreEqual(3, r.Sugerencias.Count);

            // El webmaster no cotiza ni emite: ninguna sugerencia es de esas funciones.
            var deOtrosRoles = Enumerable.Range(0, DatosSemilla.RespuestasChatbot.GetLength(0))
                .Where(i => DatosSemilla.RespuestasChatbot[i, 2] == "COTIZAR" || DatosSemilla.RespuestasChatbot[i, 2] == "EMITIR_POLIZA")
                .Select(i => Fabrica("CHATBOT_P_" + DatosSemilla.RespuestasChatbot[i, 0]));
            Assert.IsFalse(r.Sugerencias.Intersect(deOtrosRoles).Any());
        });

        // Solo textos fijos: el mensaje nunca vuelve en la respuesta ni trae datos.
        [TestMethod]
        public void RF04_NoDevuelveDatosDelSistema() => Ejecutar(() =>
        {
            foreach (var m in new[] { "31163703", "Perez Juan", "<script>alert(1)</script>", "' OR 1=1 --" })
            {
                var r = Preguntar("admin", m);
                Assert.AreEqual(TipoRespuestaChatbot.NoEntendida, r.Tipo, m);
                Assert.IsFalse(r.Texto.Contains(m) || r.Sugerencias.Any(s => s.Contains(m)), m);
            }
        });

        [TestMethod]
        public void RF04_LimiteDeMensajesPorMinuto()
        {
            var enviados = new List<DateTime>();
            var t0 = new DateTime(2026, 12, 21, 10, 0, 0);
            for (var i = 0; i < BO_Chatbot.MaxMensajesPorMinuto; i++)
                Assert.IsTrue(BO_Chatbot.PermitirMensaje(enviados, t0.AddSeconds(i)), "mensaje " + (i + 1));
            Assert.IsFalse(BO_Chatbot.PermitirMensaje(enviados, t0.AddSeconds(30)), "el 21 dentro del minuto");
            Assert.AreEqual(20, enviados.Count, "el rechazado no cuenta");
            // Pasado un minuto del primero, se libera un lugar.
            Assert.IsTrue(BO_Chatbot.PermitirMensaje(enviados, t0.AddSeconds(60.5)));
            Assert.IsFalse(BO_Chatbot.PermitirMensaje(enviados, t0.AddSeconds(60.6)));
        }

        [TestMethod]
        public void RF04_LargoDelMensaje()
        {
            Assert.IsTrue(BO_Chatbot.MensajeValido(new string('a', BO_Chatbot.MaxLargoMensaje)));
            Assert.IsFalse(BO_Chatbot.MensajeValido(new string('a', BO_Chatbot.MaxLargoMensaje + 1)));
            Assert.IsFalse(BO_Chatbot.MensajeValido("   "));
            Assert.IsFalse(BO_Chatbot.MensajeValido(null));
            Assert.IsFalse(BO_Chatbot.MensajeValido("hola\u0000"));
        }

        [TestMethod]
        public void RF04_LaRespuestaDesactivadaNoSeUsa() => Ejecutar(() =>
        {
            OperarComo("admin");
            var bo = new BO_Chatbot();
            var emitir = bo.Listar().Single(x => x.Pregunta == "CHATBOT_P_EMITIR_POLIZA");
            emitir.Activo = false;
            bo.Guardar(emitir, null, new Dictionary<string, TextoChatbot> { { "es", bo.TextosDe(emitir, "es") } });

            Assert.AreNotEqual(Fabrica("CHATBOT_R_EMITIR_POLIZA"), Preguntar("operador", "¿cómo emito una póliza?").Texto);
            SinDiferencias();
        });

        [TestMethod]
        public void RF04_ElAdministradorAgregaUnaRespuesta_EnLosDosIdiomas() => Ejecutar(() =>
        {
            OperarComo("admin");
            var bo = new BO_Chatbot();
            var id = bo.Guardar(new ChatbotRespuesta { PalabrasClave = "Siniestro, choque, accidente, crash", PatenteRequerida = "abm_cliente" },
                "siniestro", new Dictionary<string, TextoChatbot>
                {
                    { "es", new TextoChatbot { Pregunta = "¿Cómo informo un siniestro?", Respuesta = "Llamá al 0800 de la aseguradora." } },
                    { "en", new TextoChatbot { Pregunta = "How do I report a claim?", Respuesta = "Call the insurer's toll-free line." } }
                });

            var guardada = bo.ObtenerPorId(id);
            Assert.AreEqual("CHATBOT_P_SINIESTRO", guardada.Pregunta);
            Assert.AreEqual("ABM_CLIENTE", guardada.PatenteRequerida);
            Assert.AreEqual("siniestro, choque, accidente, crash", guardada.PalabrasClave);
            Assert.AreEqual("How do I report a claim?", bo.TextosDe(guardada, "en").Pregunta);
            Assert.AreEqual(2, Contar("Traduccion WHERE Clave = 'CHATBOT_R_SINIESTRO'"));

            Assert.AreEqual("Llamá al 0800 de la aseguradora.", Preguntar("operador", "tuve un choque").Texto);
            Assert.AreEqual(TipoRespuestaChatbot.SinPermiso, Preguntar("webmaster", "tuve un choque").Tipo);
            SinDiferencias();

            // Codigo repetido, patente inexistente y espanol faltante se rechazan.
            OperarComo("admin");
            var textos = new Dictionary<string, TextoChatbot> { { "es", new TextoChatbot { Pregunta = "p", Respuesta = "r" } } };
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Guardar(new ChatbotRespuesta { PalabrasClave = "x" }, "SINIESTRO", textos));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Guardar(new ChatbotRespuesta { PalabrasClave = "x", PatenteRequerida = "NO_EXISTE" }, "OTRO", textos));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Guardar(new ChatbotRespuesta { PalabrasClave = "x" }, "OTRO",
                new Dictionary<string, TextoChatbot> { { "en", new TextoChatbot { Pregunta = "p", Respuesta = "r" } } }));
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Guardar(new ChatbotRespuesta { PalabrasClave = " , " }, "OTRO", textos));
        });

        [TestMethod]
        public void RF04_SoloElAdministradorAdministraElAsistente() => Ejecutar(() =>
        {
            Assert.AreEqual("Administrador", (string)Sql(@"
                SELECT STRING_AGG(f.Nombre, ',') FROM FamiliaHijo fh
                JOIN Componente f ON f.Id = fh.FamiliaId
                JOIN Componente p ON p.Id = fh.HijoId
                WHERE p.Codigo = 'ABM_CHATBOT'"));
            foreach (var u in new[] { "operador", "supervisor", "webmaster" })
            {
                OperarComo(u);
                Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Chatbot().Listar(), u);
            }
            OperarComo("admin");
            Assert.AreEqual(DatosSemilla.RespuestasChatbot.GetLength(0), new BO_Chatbot().Listar().Count);
        });

        // La semilla: cada respuesta con sus textos en los dos idiomas y una patente
        // que existe; la tabla sellada y entre 15 y 20 preguntas frecuentes.
        [TestMethod]
        public void RF04_SemillaCompletaYSellada() => Ejecutar(() =>
        {
            var n = DatosSemilla.RespuestasChatbot.GetLength(0);
            Assert.IsTrue(n >= 15 && n <= 20, n.ToString());
            Assert.AreEqual(n, Contar("ChatbotRespuesta"));
            for (var i = 0; i < n; i++)
            {
                var codigo = DatosSemilla.RespuestasChatbot[i, 0];
                foreach (var idioma in new[] { "es", "en" })
                    foreach (var clave in new[] { "CHATBOT_P_" + codigo, "CHATBOT_R_" + codigo })
                        Assert.IsFalse(string.IsNullOrWhiteSpace(TraduccionesSemilla.TextoDeFabrica(clave, idioma)), clave + " " + idioma);
                var patente = DatosSemilla.RespuestasChatbot[i, 2];
                if (patente != null) Assert.AreEqual(1, Contar($"Componente WHERE Codigo = '{patente}'"), patente);
            }
            SinDiferencias();

            // Una fila adulterada la detecta la verificacion.
            Sql("UPDATE ChatbotRespuesta SET PatenteRequerida = NULL WHERE Pregunta = 'CHATBOT_P_ENDOSO'");
            Assert.IsTrue(VerificadorIntegridad.Verificar().Any(d => d.Tabla == "ChatbotRespuesta"));
        });
    }
}
