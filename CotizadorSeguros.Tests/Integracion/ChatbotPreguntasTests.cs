using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Preguntas del asistente: las de fabrica se encuentran con otras palabras, las
    // originales responden lo mismo, docs/asistente-preguntas.md esta al dia y las bases
    // que ya existian reciben las que les faltan.
    [TestClass]
    public class ChatbotPreguntasTests
    {
        private const string Tabla = "ChatbotRespuesta";
        private const int Originales = 20;   // las que habia antes de esta ampliacion

        // Formas de preguntar que no son iguales al texto de la pregunta.
        private static readonly string[,] FormasDePreguntar =
        {
            { "ESTADOS_COTIZACION", "que quiere decir cotizacion convertida" },
            { "ESTADOS_COTIZACION", "en qué estado está mi cotización" },
            { "ESTADOS_COTIZACION", "what does a converted quote mean" },
            { "ESTADOS_POLIZA", "cuales son los estados de las polizas" },
            { "ESTADOS_POLIZA", "what are the policy statuses" },
            { "QUE_ES_POLIZA", "que significa poliza" },
            { "QUE_ES_POLIZA", "la definicion de póliza" },
            { "QUE_ES_POLIZA", "what does policy mean" },
            { "QUE_ES_PRIMA", "que significa prima" },
            { "QUE_ES_PRIMA", "qué quiere decir la prima" },
            { "QUE_ES_PRIMA", "what does premium mean" },
            { "QUE_ES_ENDOSO", "que significa endoso" },
            { "QUE_ES_ENDOSO", "qué son los endosos" },
            { "QUE_ES_ENDOSO", "what does endorsement mean" },
            { "COBERTURAS", "que incluye terceros completos" },
            { "COBERTURAS", "diferencia entre todo riesgo plata y premium" },
            { "COBERTURAS", "que cubre la rc basica" },
            { "COBERTURAS", "what does third party cover" },
            { "FACTORES_PRECIO", "de qué depende el precio" },
            { "FACTORES_PRECIO", "por que sube el precio" },
            { "FACTORES_PRECIO", "por qué salió tan caro" },
            { "FACTORES_PRECIO", "what affects the price" },
            { "FORMAS_PAGO", "se puede pagar en cuotas" },
            { "FORMAS_PAGO", "como se paga el seguro" },
            { "FORMAS_PAGO", "can I pay monthly" },
            { "PRODUCTOS", "que tipos de seguros ofrecen" },
            { "PRODUCTOS", "qué seguros están disponibles" },
            { "PRODUCTOS", "which insurance products do you offer" },
            { "VIGENCIA", "cuántos meses dura el seguro" },
            { "VIGENCIA", "cual es el plazo de vigencia" },
            { "VIGENCIA", "how many months does the term last" },
            { "COTIZACION_VALIDEZ", "cuando vence la cotizacion" },
            { "COTIZACION_VALIDEZ", "cuantos dias vale el presupuesto" },
            { "COTIZACION_VALIDEZ", "how many days until the quote expires" },
            { "VEHICULO_ASEGURADO", "dice que el auto ya está asegurado en otra póliza" },
            { "VEHICULO_ASEGURADO", "el vehiculo ya esta asegurado" },
            { "VEHICULO_ASEGURADO", "the car is already insured" },
            { "EDAD_CLIENTE", "el cliente es muy joven para cotizar" },
            { "EDAD_CLIENTE", "cual es la edad maxima" },
            { "EDAD_CLIENTE", "what is the age limit" },
            { "DESCUENTO_MAXIMO", "hay un tope de descuentos" },
            { "DESCUENTO_MAXIMO", "se pueden acumular descuentos" },
            { "DESCUENTO_MAXIMO", "is there a limit on discounts" },
            { "BUSCAR", "donde están los filtros" },
            { "BUSCAR", "quiero buscar algo en la lista" },
            { "BUSCAR", "how can I filter results" },
            { "HISTORIAL_POLIZA", "donde están las versiones anteriores de la póliza" },
            { "HISTORIAL_POLIZA", "ver los cambios de una póliza" },
            { "HISTORIAL_POLIZA", "see previous versions of a policy" },
            { "DESHACER_ENDOSO", "me equivoqué en un endoso y quiero revertirlo" },
            { "DESHACER_ENDOSO", "revertir el ultimo cambio de endoso" },
            { "DESHACER_ENDOSO", "revert an endorsement I made by mistake" },
            { "VEHICULO_BAJA", "quiero eliminar un auto" },
            { "VEHICULO_BAJA", "borrar un vehículo cargado por error" },
            { "VEHICULO_BAJA", "delete a car" },
            { "FLOTA_VEHICULO", "sumar un vehiculo a la flota" },
            { "FLOTA_VEHICULO", "sacar un auto de la flota" },
            { "FLOTA_VEHICULO", "remove a vehicle from the fleet" },
            { "RENAPER_NO_ENCUENTRA", "el dni no aparece en renaper" },
            { "RENAPER_NO_ENCUENTRA", "no figura el documento en el padron" },
            { "RENAPER_NO_ENCUENTRA", "renaper did not find the document" },
            { "COTIZAR_SIN_VEHICULOS", "no me aparecen los autos para cotizar" },
            { "COTIZAR_SIN_VEHICULOS", "al cotizar falta el vehiculo" },
            { "COTIZAR_SIN_VEHICULOS", "vehicles are missing when quoting" },
            { "CLAVE_OLVIDADA", "no me acuerdo la clave" },
            { "CLAVE_OLVIDADA", "contraseña olvidada" },
            { "CLAVE_OLVIDADA", "reset" },
            { "CLAVE_OLVIDADA", "perdí mi contraseña" },
            { "CLAVE_OLVIDADA", "I can't remember my password" },
            { "CLAVE_REQUISITOS", "cuantos caracteres lleva la clave" },
            { "CLAVE_REQUISITOS", "qué largo mínimo tiene la contraseña" },
            { "CLAVE_REQUISITOS", "password rules" },
            { "CLAVE_OBLIGATORIA", "me obliga a poner otra clave en el primer ingreso" },
            { "CLAVE_OBLIGATORIA", "por qué me pide una clave nueva al entrar" },
            { "CLAVE_OBLIGATORIA", "password change is mandatory at first login" },
            { "MIS_SESIONES", "dejé la sesión abierta en otra computadora" },
            { "MIS_SESIONES", "cerrar las demás sesiones" },
            { "MIS_SESIONES", "see my open sessions on other devices" },
            { "SESION_CERRADA", "el sistema me sacó solo" },
            { "SESION_CERRADA", "se me cierra la sesion a cada rato" },
            { "SESION_CERRADA", "sesión cerrada" },
            { "SESION_CERRADA", "I was logged out" },
            { "MODO_OSCURO", "quiero la pantalla en negro, tema oscuro" },
            { "MODO_OSCURO", "cambiar los colores a modo noche" },
            { "MODO_OSCURO", "switch to dark theme" },
            { "REPORTAR_PROBLEMA", "algo no funciona" },
            { "REPORTAR_PROBLEMA", "me da un error" },
            { "REPORTAR_PROBLEMA", "hay una falla" },
            { "REPORTAR_PROBLEMA", "something is broken" },
            { "SISTEMA_NO_DISPONIBLE", "el sistema está en mantenimiento" },
            { "SISTEMA_NO_DISPONIBLE", "esta caido el servicio" },
            { "SISTEMA_NO_DISPONIBLE", "the system is down" },
            { "DOBLE_FACTOR", "para qué es el código QR" },
            { "DOBLE_FACTOR", "activar la verificacion en dos pasos" },
            { "DOBLE_FACTOR", "configure the authenticator app" },
            { "DOBLE_FACTOR_PERDIDO", "me robaron el celular con el código" },
            { "DOBLE_FACTOR_PERDIDO", "cambié de teléfono y perdí el doble factor" },
            { "DOBLE_FACTOR_PERDIDO", "my phone was stolen" },
            { "ASISTENTE_EDITAR", "modificar lo que contesta el asistente, una respuesta" },
            { "ASISTENTE_EDITAR", "agregar respuestas al chatbot" },
            { "ASISTENTE_EDITAR", "change a chatbot answer" },
            { "PRODUCTO_ALTA", "crear un producto nuevo" },
            { "PRODUCTO_ALTA", "dar de alta un producto" },
            { "PRODUCTO_ALTA", "create a new product" },
            { "COBERTURA_ALTA", "crear una cobertura nueva" },
            { "COBERTURA_ALTA", "agregar un tipo de cobertura" },
            { "COBERTURA_ALTA", "create a new coverage" },
            { "FACTOR_ALTA", "cambiar el multiplicador de un factor de riesgo" },
            { "FACTOR_ALTA", "crear un factor nuevo" },
            { "FACTOR_ALTA", "create a new risk factor" },
            { "REPORTES", "bajar las estadísticas a excel" },
            { "REPORTES", "donde están los informes" },
            { "REPORTES", "download statistics to excel" },
            { "IDIOMA_ALTA", "traducir el sistema a otro idioma" },
            { "IDIOMA_ALTA", "corregir una traducción" },
            { "IDIOMA_ALTA", "add a new language to translate" },
            { "USUARIO_BLOQUEAR", "quiero desbloquear a un usuario" },
            { "USUARIO_BLOQUEAR", "bloquear la entrada de un usuario" },
            { "USUARIO_BLOQUEAR", "unlock a user" },
            { "INTENTOS_LOGIN", "ver los ingresos fallidos" },
            { "INTENTOS_LOGIN", "quién intentó entrar, intentos fallidos" },
            { "INTENTOS_LOGIN", "show failed logins" },
            { "IP_LEVANTAR", "desbloquear una ip" },
            { "IP_LEVANTAR", "hay una direccion ip bloqueada" },
            { "IP_LEVANTAR", "unblock an ip address" },
            { "INCIDENCIA_GESTIONAR", "asignar un responsable a una incidencia" },
            { "INCIDENCIA_GESTIONAR", "resolver una incidencia" },
            { "INCIDENCIA_GESTIONAR", "resolve an incident" },
            { "BACKUP_RESTAURAR", "que datos pierdo si restauro" },
            { "BACKUP_RESTAURAR", "que se pierde al restaurar una copia" },
            { "BACKUP_RESTAURAR", "what do I lose if I restore a backup" },
            { "INTEGRIDAD", "cuando conviene recalcular el dígito verificador" },
            { "INTEGRIDAD", "hay una diferencia de integridad" },
            { "INTEGRIDAD", "integrity check found a difference" },
            { "CONFIGURACION", "modificar los parametros de seguridad" },
            { "CONFIGURACION", "cambiar los valores de configuración" },
            { "CONFIGURACION", "change the settings values" },
            { "SINIESTRO_DENUNCIAR", "tuve un choque" },
            { "SINIESTRO_DENUNCIAR", "al cliente le robaron el auto" },
            { "SINIESTRO_DENUNCIAR", "quiero hacer una denuncia" },
            { "SINIESTRO_DENUNCIAR", "the customer had an accident" },
            { "SINIESTRO_ESTADOS", "en que estado esta el siniestro" },
            { "SINIESTRO_ESTADOS", "qué pasa con un siniestro rechazado" },
            { "SINIESTRO_ESTADOS", "what does an approved claim mean" },
            { "CUOTA_PAGAR", "como registro un pago" },
            { "CUOTA_PAGAR", "el cliente quiere pagar la cuota vencida" },
            { "CUOTA_PAGAR", "cobrar una cuota" },
            { "CUOTA_PAGAR", "record a payment" },
            { "CUOTA_MORA", "que pasa si el cliente no paga" },
            { "CUOTA_MORA", "la poliza esta en mora" },
            { "CUOTA_MORA", "el cliente está atrasado con los pagos" },
            { "CUOTA_MORA", "what happens if the customer is late" },
            { "CORREO_PRUEBA", "probar el envio de mails" },
            { "CORREO_PRUEBA", "anda el servidor de correo" },
            { "CORREO_PRUEBA", "test the mail server" },
            // fin de FormasDePreguntar
        };

        // Lo que respondia el asistente cuando solo tenia las 20 originales.
        private static readonly string[,] ComoAntes =
        {
            { "ENDOSO", "endoso" }, { "ENDOSO", "cambiar la cobertura de una póliza" }, { "ENDOSO", "cobertura" },
            { "EMITIR_POLIZA", "como emito una poliza" }, { "EMITIR_POLIZA", "póliza" }, { "EMITIR_POLIZA", "emisión de pólizas" },
            { "COTIZAR", "quiero hacer una cotización" }, { "COTIZAR", "cotizar un auto" }, { "COTIZAR", "presupuesto" }, { "COTIZAR", "prima" },
            { "CANCELAR_POLIZA", "anular póliza" }, { "CANCELAR_POLIZA", "cancel policy" },
            { "RENOVAR", "renovación de póliza" }, { "SUSPENDER", "reactivar póliza" },
            { "PDF_POLIZA", "imprimir la póliza" }, { "PDF_POLIZA", "quiero descargar la póliza en pdf" },
            { "CLIENTE_ALTA", "alta de cliente" }, { "CLIENTE_ALTA", "add a customer" },
            { "CLIENTE_VALIDADO", "renaper" }, { "CLIENTE_VALIDADO", "validar cliente" }, { "CLIENTE_VALIDADO", "dni" },
            { "VEHICULO", "agregar auto a un cliente" }, { "VEHICULO", "agregar vehículo" }, { "VEHICULO", "add vehicle" }, { "VEHICULO", "moto" },
            { "XML", "importar xml" }, { "XML", "exportar clientes" },
            { "CLAVE", "contraseña" }, { "CLAVE", "cambiar mi clave" }, { "CLAVE", "change password" },
            { "IDIOMA", "cambiar el idioma a inglés" }, { "IDIOMA", "idioma" },
            { "BLOQUEO", "mi cuenta está bloqueada" }, { "BLOQUEO", "desbloquear" }, { "BLOQUEO", "account locked" },
            { "BITACORA", "ver la auditoría" }, { "BITACORA", "eventos" },
            { "BACKUP", "hacer un respaldo" }, { "BACKUP", "restaurar" }, { "BACKUP", "backup" },
            { "USUARIO_ALTA", "crear usuario" }, { "PERMISOS", "asignar patente a un usuario" },
            { "DESCUENTO", "cargar un descuento" }, { "SALUDO", "hola" },
        };

        private static string Fabrica(string clave) => TraduccionesSemilla.TextoDeFabrica(clave, "es");

        private static string SinDiferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        // Eventos con ese comienzo (la descripcion va cifrada: se lee con la BO).
        private static int EnBitacora(string modulo, SeveridadBitacora severidad, string comienzo) =>
            BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = modulo }).Eventos
                .Count(e => e.Severidad == severidad && e.Descripcion.StartsWith(comienzo, StringComparison.Ordinal));

        private static void Responde(BO_Chatbot bo, string codigo, string mensaje, List<string> fallas)
        {
            var r = bo.Responder(mensaje, c => true);
            if (r.Texto != Fabrica("CHATBOT_R_" + codigo)) fallas.Add($"\"{mensaje}\" (se esperaba {codigo}): {r.Texto}");
        }

        [TestMethod]
        public void Asistente_CadaPreguntaNueva_SeEncuentraConOtrasPalabras() => Ejecutar(() =>
        {
            var bo = new BO_Chatbot();
            var fallas = new List<string>();
            for (var i = 0; i < FormasDePreguntar.GetLength(0); i++)
                Responde(bo, FormasDePreguntar[i, 0], FormasDePreguntar[i, 1], fallas);
            Assert.AreEqual("", string.Join("\n", fallas));

            // Ninguna pregunta nueva sin su forma alternativa, y ninguna igual al texto.
            for (var i = Originales; i < DatosSemilla.RespuestasChatbot.GetLength(0); i++)
            {
                var codigo = DatosSemilla.RespuestasChatbot[i, 0];
                var formas = Enumerable.Range(0, FormasDePreguntar.GetLength(0))
                    .Where(f => FormasDePreguntar[f, 0] == codigo).Select(f => BO_Chatbot.Normalizar(FormasDePreguntar[f, 1])).ToList();
                Assert.IsTrue(formas.Count > 0, "sin forma alternativa: " + codigo);
                foreach (var idioma in new[] { "es", "en" })
                    Assert.IsFalse(formas.Contains(BO_Chatbot.Normalizar(TraduccionesSemilla.TextoDeFabrica("CHATBOT_P_" + codigo, idioma))), codigo);
            }
        });

        [TestMethod]
        public void Asistente_LasVeinteOriginales_RespondenLoMismo() => Ejecutar(() =>
        {
            var bo = new BO_Chatbot();
            var fallas = new List<string>();
            for (var i = 0; i < ComoAntes.GetLength(0); i++) Responde(bo, ComoAntes[i, 0], ComoAntes[i, 1], fallas);
            Assert.AreEqual("", string.Join("\n", fallas));
            var probadas = Enumerable.Range(0, ComoAntes.GetLength(0)).Select(i => ComoAntes[i, 0]).Distinct().Count();
            Assert.AreEqual(Originales, probadas, "todas las originales se prueban");
        });

        // "Que es X" explica el concepto a todos; "como hago X" sigue pidiendo la patente.
        [TestMethod]
        public void Asistente_QueEsUnEndoso_LoExplicaAlOperador_PeroNoComoHacerlo() => Ejecutar(() =>
        {
            OperarComo("operador");
            var bo = new BO_Chatbot();
            foreach (var m in new[] { "¿Qué es un endoso?", "que significa endoso", "What is an endorsement?" })
                Assert.AreEqual(Fabrica("CHATBOT_R_QUE_ES_ENDOSO"), bo.Responder(m, BO_Usuario.ActorTienePatente).Texto, m);
            foreach (var m in new[] { "endoso", "¿Cómo hago un endoso?" })
                Assert.AreEqual(TipoRespuestaChatbot.SinPermiso, bo.Responder(m, BO_Usuario.ActorTienePatente).Tipo, m);
        });

        // Texto plano (el navegador las muestra con textContent) y dentro de los limites del ABM.
        [TestMethod]
        public void Asistente_LosTextosSonPlanosYEntranEnElABM()
        {
            for (var i = 0; i < DatosSemilla.RespuestasChatbot.GetLength(0); i++)
            {
                var codigo = DatosSemilla.RespuestasChatbot[i, 0];
                Assert.IsTrue(DatosSemilla.RespuestasChatbot[i, 1].Length <= DAL_ChatbotRespuesta.MaxLargoPalabras, codigo);
                foreach (var idioma in new[] { "es", "en" })
                    foreach (var clave in new[] { "CHATBOT_P_" + codigo, "CHATBOT_R_" + codigo })
                    {
                        var texto = TraduccionesSemilla.TextoDeFabrica(clave, idioma);
                        Assert.IsNotNull(texto, clave + " " + idioma);
                        Assert.IsTrue(texto.Length <= BO_Chatbot.MaxLargoTexto, clave + " " + idioma + ": " + texto.Length);
                        Assert.IsFalse(texto.IndexOfAny(new[] { '<', '>', '&' }) >= 0, clave + " " + idioma + " tiene HTML");
                    }
            }
        }

        // El aviso de sistema no disponible no cuenta que hay un control de integridad.
        [TestMethod]
        public void Asistente_SistemaNoDisponible_NoRevelaElMotivo()
        {
            foreach (var idioma in new[] { "es", "en" })
            {
                var texto = BO_Chatbot.Normalizar(TraduccionesSemilla.TextoDeFabrica("CHATBOT_R_SISTEMA_NO_DISPONIBLE", idioma));
                foreach (var palabra in new[] { "integr", "digito", "verificador", "digit", "tamper", "adulter", "tabla", "table", "backup" })
                    Assert.IsFalse(texto.Contains(palabra), idioma + ": " + palabra);
            }
        }

        // ---- docs/asistente-preguntas.md ----

        private static string RutaDocumento()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CotizadorSeguros.sln"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "No se encontro la carpeta de la solucion");
            return Path.Combine(dir.FullName, "docs", "asistente-preguntas.md");
        }

        // El documento y la semilla dicen lo mismo, en los dos sentidos y columna por columna.
        [TestMethod]
        public void Asistente_ElDocumentoYLaSemillaCoinciden() => Ejecutar(() =>
        {
            var lineas = File.ReadAllLines(RutaDocumento());
            var filas = lineas.Where(l => l.StartsWith("| `", StringComparison.Ordinal)).OrderBy(l => l, StringComparer.Ordinal).ToList();

            var roles = new[] { "Operador", "Supervisor", "Administrador", "Webmaster" };
            var ven = roles.ToDictionary(r => r, r => 0);
            var esperadas = new List<string>();
            var total = DatosSemilla.RespuestasChatbot.GetLength(0);
            for (var i = 0; i < total; i++)
            {
                string codigo = DatosSemilla.RespuestasChatbot[i, 0], patente = DatosSemilla.RespuestasChatbot[i, 2];
                var conAcceso = roles.Where(r => patente == null || Contar($@"FamiliaHijo fh
                    JOIN Componente f ON f.Id = fh.FamiliaId JOIN Componente p ON p.Id = fh.HijoId
                    WHERE f.Nombre = '{r}' AND p.Codigo = '{patente}'") > 0).ToList();
                foreach (var r in conAcceso) ven[r]++;
                esperadas.Add($"| `{codigo}` | {TraduccionesSemilla.TextoDeFabrica("CHATBOT_P_" + codigo, "es")} | " +
                    $"{TraduccionesSemilla.TextoDeFabrica("CHATBOT_P_" + codigo, "en")} | {DatosSemilla.RespuestasChatbot[i, 1]} | " +
                    $"{(patente == null ? "todos" : "`" + patente + "`")} | {(patente == null ? "Todos" : string.Join(", ", conAcceso))} |");
            }
            Assert.AreEqual("", string.Join("\n", esperadas.Except(filas)), "en la semilla y no en el documento");
            Assert.AreEqual("", string.Join("\n", filas.Except(esperadas)), "en el documento y no en la semilla");
            Assert.AreEqual(total, filas.Count, "filas repetidas");

            foreach (var r in roles) CollectionAssert.Contains(lineas, $"| {r} | {ven[r]} |");
            CollectionAssert.Contains(lineas, $"| **Total programadas** | **{total}** |");
        });

        // ---- Bases que ya existian ----

        // Deja la tabla como en una base anterior: solo las originales, bien sellada.
        private static void DejarSoloLasOriginales()
        {
            Sql("DELETE FROM ChatbotRespuesta WHERE Pregunta NOT IN (" + string.Join(",", Enumerable.Range(0, Originales)
                .Select(i => "'CHATBOT_P_" + DatosSemilla.RespuestasChatbot[i, 0] + "'")) + ")");
            var dal = new DAL_DigitoVerificador();
            dal.ActualizarDVV(Tabla, DigitoVerificadorFila.DvvEncadenado(dal.ListarFilas(Tabla).Select(f => f.DvhGuardado)), true);
            Assert.AreEqual(Originales, Contar(Tabla));
            Assert.AreEqual("", SinDiferencias());
        }

        [TestMethod]
        public void Asistente_BaseExistente_AgregaLasQueFaltan_SinPisarLasEditadas() => Ejecutar(() =>
        {
            DejarSoloLasOriginales();
            // El administrador cambio una, desactivo otra y agrego una propia.
            OperarComo("admin");
            var bo = new BO_Chatbot();
            var cotizar = bo.Listar().Single(x => x.Pregunta == "CHATBOT_P_COTIZAR");
            cotizar.PalabrasClave = "cotizar, tarifa";
            bo.Guardar(cotizar, null, new Dictionary<string, TextoChatbot>
                { { "es", new TextoChatbot { Pregunta = "¿Cotizo?", Respuesta = "Respuesta editada." } } });
            var renovar = bo.Listar().Single(x => x.Pregunta == "CHATBOT_P_RENOVAR");
            renovar.Activo = false;
            bo.Guardar(renovar, null, new Dictionary<string, TextoChatbot> { { "es", bo.TextosDe(renovar, "es") } });
            var propia = bo.Guardar(new ChatbotRespuesta { PalabrasClave = "estacionamiento" }, "PROPIA",
                new Dictionary<string, TextoChatbot> { { "es", new TextoChatbot { Pregunta = "p", Respuesta = "Hay lugar." } } });

            var registros = EnBitacora("Chatbot", SeveridadBitacora.Info, "Se agregaron");   // la siembra inicial
            DatosSemilla.SembrarChatbot();

            var total = DatosSemilla.RespuestasChatbot.GetLength(0) + 1;
            Assert.AreEqual(total, Contar(Tabla));
            Assert.AreEqual("", SinDiferencias());
            var guardada = bo.ObtenerPorId(cotizar.Id);
            Assert.AreEqual("cotizar, tarifa", guardada.PalabrasClave);
            Assert.AreEqual("Respuesta editada.", bo.TextosDe(guardada, "es").Respuesta);
            Assert.IsFalse(bo.ObtenerPorId(renovar.Id).Activo, "la desactivada sigue desactivada");
            Assert.AreEqual("estacionamiento", bo.ObtenerPorId(propia).PalabrasClave);
            Assert.AreEqual(Fabrica("CHATBOT_R_QUE_ES_PRIMA"), bo.Responder("¿qué es la prima?", c => true).Texto);
            Assert.AreEqual(registros + 1, EnBitacora("Chatbot", SeveridadBitacora.Info, "Se agregaron"));

            // Otra vez: no cambia nada ni vuelve a registrarlo.
            var dvv = new DAL_DigitoVerificador().ObtenerDVV(Tabla);
            DatosSemilla.SembrarChatbot();
            Assert.AreEqual(total, Contar(Tabla));
            Assert.AreEqual(dvv, new DAL_DigitoVerificador().ObtenerDVV(Tabla));
            Assert.AreEqual(registros + 1, EnBitacora("Chatbot", SeveridadBitacora.Info, "Se agregaron"));
        });

        // Si la tabla fue tocada por fuera no se agrega ni se sella nada: la diferencia
        // tiene que seguir a la vista.
        private static void NoAgregaNiSella(string adulteracion)
        {
            Sql(adulteracion);
            var filas = Contar(Tabla);
            var dvv = new DAL_DigitoVerificador().ObtenerDVV(Tabla);
            var antes = SinDiferencias();
            Assert.AreNotEqual("", antes, adulteracion);

            DatosSemilla.SembrarChatbot();

            Assert.AreEqual(filas, Contar(Tabla), adulteracion);
            Assert.AreEqual(dvv, new DAL_DigitoVerificador().ObtenerDVV(Tabla), adulteracion);
            Assert.AreEqual(antes, SinDiferencias(), adulteracion);
            Assert.AreEqual(1, EnBitacora("Integridad", SeveridadBitacora.Critical, "Asistente:"), adulteracion);
        }

        [TestMethod]
        public void Asistente_FilaAdulterada_NoAgregaNiSella() => Ejecutar(() =>
        {
            DejarSoloLasOriginales();
            NoAgregaNiSella("UPDATE ChatbotRespuesta SET PatenteRequerida = NULL WHERE Pregunta = 'CHATBOT_P_ENDOSO'");
        });

        [TestMethod]
        public void Asistente_FilaBorrada_NoAgregaNiSella() => Ejecutar(() =>
        {
            DejarSoloLasOriginales();
            NoAgregaNiSella("DELETE FROM ChatbotRespuesta WHERE Pregunta = 'CHATBOT_P_ENDOSO'");
        });

        [TestMethod]
        public void Asistente_TablaVaciada_NoAgregaNiSella() => Ejecutar(() =>
            NoAgregaNiSella("DELETE FROM ChatbotRespuesta"));

        [TestMethod]
        public void Asistente_SinDvv_NoAgregaNiSella() => Ejecutar(() =>
        {
            DejarSoloLasOriginales();
            NoAgregaNiSella("DELETE FROM DigitoVerificador WHERE Tabla = 'ChatbotRespuesta'");
        });
    }
}
