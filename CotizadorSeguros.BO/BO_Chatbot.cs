using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Asistente de ayuda (RF-04). No usa servicios externos: busca la respuesta por
    // palabras clave. Solo devuelve textos fijos (traducciones): nunca datos de
    // clientes, polizas ni usuarios.
    //  - El mensaje y las palabras clave se normalizan (minusculas, sin acentos ni
    //    signos) y se comparan por raiz (los primeros 5 caracteres de cada palabra),
    //    asi "cotizo" encuentra "cotizar" y "polizas", "poliza".
    //  - Gana la respuesta con mas palabras clave encontradas; por debajo del puntaje
    //    minimo no se entiende la pregunta y se ofrecen 3 sugerencias.
    //  - "Que es X" suma la palabra clave "definicion" (la tienen las de conceptos), para
    //    distinguirla de "como hago X".
    //  - Si la ganadora pide una patente que el usuario no tiene, se dice solo que
    //    la funcion no esta disponible para su rol.
    public class BO_Chatbot
    {
        public const string PatenteAbmChatbot = CodigoPatente.AbmChatbot;
        public const int MaxLargoMensaje = 300;
        public const int MaxMensajesPorMinuto = 20;
        public const int PuntajeMinimo = 1;
        public const int CantidadSugerencias = 3;
        private const int LargoRaiz = 5;

        private readonly DAL_ChatbotRespuesta _dal = new DAL_ChatbotRespuesta();

        // Palabras que no ayudan a elegir una respuesta (es / en).
        private static readonly HashSet<string> Vacias = new HashSet<string>(StringComparer.Ordinal)
        {
            "como", "que", "donde", "cuando", "cual", "quien", "por", "para", "con", "sin", "una", "uno", "unos", "unas",
            "los", "las", "del", "al", "el", "la", "lo", "le", "les", "de", "en", "un", "y", "o", "a", "se", "me", "mi", "mis",
            "tu", "su", "sus", "es", "son", "hay", "hago", "puedo", "quiero", "necesito", "tengo", "hacer", "esta", "este",
            "how", "do", "does", "can", "the", "an", "to", "of", "in", "on", "for", "my", "is", "are", "what", "where",
            "when", "which", "who", "i", "you", "it", "with", "want", "need", "and", "or"
        };

        // ---- Responder ----

        // tienePatente: el control de la sesion (SesionSeguridad.TienePatente).
        public RespuestaChatbot Responder(string mensaje, Func<string, bool> tienePatente)
        {
            if (tienePatente == null) throw new ArgumentNullException(nameof(tienePatente));
            var activas = _dal.Listar(incluirInactivas: false);
            var palabras = Palabras(mensaje);

            ChatbotRespuesta mejor = null;
            var mejorPuntaje = 0;
            foreach (var r in activas)
            {
                var puntaje = Puntaje(palabras, r.PalabrasClave);
                if (puntaje > mejorPuntaje) { mejor = r; mejorPuntaje = puntaje; }   // empate: la de menor Id
            }

            if (mejor == null || mejorPuntaje < PuntajeMinimo)
                return new RespuestaChatbot
                {
                    Tipo = TipoRespuestaChatbot.NoEntendida,
                    Texto = Textos.T("CHATBOT_NO_ENTENDI"),
                    Sugerencias = activas.Where(r => Puede(r, tienePatente)).Take(CantidadSugerencias)
                                         .Select(r => Textos.T(r.Pregunta)).ToList()
                };

            if (!Puede(mejor, tienePatente))
                return new RespuestaChatbot { Tipo = TipoRespuestaChatbot.SinPermiso, Texto = Textos.T("CHATBOT_SIN_PERMISO") };

            return new RespuestaChatbot
            {
                Tipo = TipoRespuestaChatbot.Respuesta,
                Texto = Textos.T(mejor.Respuesta),
                RespuestaId = mejor.Id
            };
        }

        // Las preguntas que el usuario puede hacer (para el saludo del asistente).
        public List<string> Sugerencias(Func<string, bool> tienePatente) =>
            _dal.Listar(incluirInactivas: false).Where(r => Puede(r, tienePatente))
                .Take(CantidadSugerencias).Select(r => Textos.T(r.Pregunta)).ToList();

        private static bool Puede(ChatbotRespuesta r, Func<string, bool> tienePatente) =>
            string.IsNullOrEmpty(r.PatenteRequerida) || tienePatente(r.PatenteRequerida);

        // Cuantas palabras clave de la respuesta aparecen en el mensaje.
        internal static int Puntaje(ICollection<string> palabrasMensaje, string palabrasClave)
        {
            if (palabrasMensaje.Count == 0 || string.IsNullOrEmpty(palabrasClave)) return 0;
            var raices = new HashSet<string>(palabrasMensaje.Select(Raiz));
            return ListaClaves(palabrasClave).Select(Raiz).Distinct().Count(raices.Contains);
        }

        // Palabras significativas del texto: normalizadas y sin las vacias. "Que es X" o
        // "what is X" suman la palabra "definicion": sin ella quedaria solo "X" y no se
        // distinguiria de "como hago X".
        internal static List<string> Palabras(string texto)
        {
            var normalizado = Normalizar(texto);
            var palabras = normalizado.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                                      .Where(p => !Vacias.Contains(p)).ToList();
            if (PideDefinicion.IsMatch(normalizado)) palabras.Add(ClaveDefinicion);
            return palabras;
        }

        internal const string ClaveDefinicion = "definicion";
        private static readonly Regex PideDefinicion = new Regex(
            @"\b(que (es|son|significan?|quiere decir)|significado|what (is|are)|what does .*mean|meaning)\b",
            RegexOptions.CultureInvariant);

        internal static IEnumerable<string> ListaClaves(string palabrasClave) =>
            Normalizar((palabrasClave ?? "").Replace(',', ' ')).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        private static string Raiz(string palabra) => palabra.Length <= LargoRaiz ? palabra : palabra.Substring(0, LargoRaiz);

        // Minusculas, sin acentos (la n con tilde queda como n) y solo letras y digitos.
        public static string Normalizar(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            var descompuesto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (var c in descompuesto)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }
            return string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        // ---- Limite de mensajes por sesion ----
        // "enviados" son los momentos de los mensajes aceptados de la sesion (lo guarda
        // el endpoint en la sesion). Descarta los de hace mas de un minuto y, si queda
        // lugar, registra este.
        public static bool PermitirMensaje(List<DateTime> enviados, DateTime ahora)
        {
            if (enviados == null) throw new ArgumentNullException(nameof(enviados));
            return Ajax.LimiteFrecuencia.Permitir(enviados, ahora, MaxMensajesPorMinuto);
        }

        // Mensaje valido: no vacio, no mas largo que el maximo y sin caracteres de control.
        public static bool MensajeValido(string mensaje) =>
            !string.IsNullOrWhiteSpace(mensaje) && mensaje.Length <= MaxLargoMensaje
            && !mensaje.Any(c => char.IsControl(c) && c != '\n' && c != '\r' && c != '\t');

        // ---- Administracion (Chatbot.aspx, patente ABM_CHATBOT) ----

        public const string PrefijoClave = "CHATBOT_";
        public const string ModuloTraduccion = "CHATBOT";

        public List<ChatbotRespuesta> Listar()
        {
            BO_Usuario.ExigirPatente(PatenteAbmChatbot);
            return _dal.Listar(incluirInactivas: true);
        }

        public ChatbotRespuesta ObtenerPorId(int id)
        {
            BO_Usuario.ExigirPatente(PatenteAbmChatbot);
            return _dal.ObtenerPorId(id);
        }

        // Textos de la respuesta en un idioma (el guardado o, si falta, el de fabrica).
        public TextoChatbot TextosDe(ChatbotRespuesta r, string codigoIdioma)
        {
            BO_Usuario.ExigirPatente(PatenteAbmChatbot);
            return new TextoChatbot { Pregunta = TextoEn(r.Pregunta, codigoIdioma), Respuesta = TextoEn(r.Respuesta, codigoIdioma) };
        }

        private static string TextoEn(string clave, string codigoIdioma)
        {
            var idioma = BO_Idioma.ListarActivos().FirstOrDefault(i => string.Equals(i.Codigo, codigoIdioma, StringComparison.OrdinalIgnoreCase));
            string texto = null;
            if (idioma != null) BO_Idioma.Diccionario(idioma.Id).TryGetValue(clave, out texto);
            return texto ?? TraduccionesSemilla.TextoDeFabrica(clave, codigoIdioma) ?? "";
        }

        // Alta o modificacion. "textos" tiene el texto por codigo de idioma ("es", "en");
        // el espanol es obligatorio. En el alta, "codigo" arma las claves de traduccion.
        public int Guardar(ChatbotRespuesta r, string codigo, IDictionary<string, TextoChatbot> textos)
        {
            BO_Usuario.ExigirPatente(PatenteAbmChatbot);
            if (r == null) throw new ArgumentNullException(nameof(r));
            r.PalabrasClave = string.Join(", ", ListaClaves(r.PalabrasClave).Distinct());
            r.PatenteRequerida = string.IsNullOrWhiteSpace(r.PatenteRequerida) ? null : r.PatenteRequerida.Trim().ToUpperInvariant();
            Validar(r, textos);

            var nueva = r.Id == 0;
            if (nueva)
            {
                var cod = Normalizar(codigo).Replace(' ', '_').ToUpperInvariant();
                if (cod.Length == 0 || cod.Length > 40) throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_CODIGO"));
                r.Pregunta = PrefijoClave + "P_" + cod;
                r.Respuesta = PrefijoClave + "R_" + cod;
                if (_dal.Listar(true).Any(x => x.Pregunta == r.Pregunta))
                    throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_CODIGO_EXISTE", cod));
            }
            else
            {
                var guardada = _dal.ObtenerPorId(r.Id) ?? throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_NO_EXISTE"));
                r.Pregunta = guardada.Pregunta;     // las claves no cambian
                r.Respuesta = guardada.Respuesta;
            }

            var dalTraduccion = new DAL_Traduccion();
            var idiomas = BO_Idioma.ListarActivos();
            using (var uow = new UnidadDeTrabajo())
            {
                if (nueva) _dal.Alta(r); else _dal.Modificar(r);
                foreach (var idioma in idiomas)
                {
                    TextoChatbot t;
                    var pendiente = !textos.TryGetValue(idioma.Codigo, out t) || t == null
                                    || string.IsNullOrWhiteSpace(t.Pregunta) || string.IsNullOrWhiteSpace(t.Respuesta);
                    if (pendiente && !nueva) continue;                 // ese idioma no se edito
                    if (pendiente) t = textos["es"];                   // idioma sin texto: el espanol, marcado pendiente
                    var marca = pendiente ? Traduccion.MarcaPendiente : "";
                    GuardarTraduccion(dalTraduccion, idioma.Id, r.Pregunta, t.Pregunta.Trim() + marca);
                    GuardarTraduccion(dalTraduccion, idioma.Id, r.Respuesta, t.Respuesta.Trim() + marca);
                }
                uow.Confirmar();
            }
            foreach (var idioma in idiomas) BO_Idioma.InvalidarCache(idioma.Id);

            var accion = nueva ? "Alta" : "Modificacion";
            BO_Bitacora.Log(nueva ? TipoEventoBitacora.Alta : TipoEventoBitacora.Modificacion, "Chatbot",
                $"{accion} ChatbotRespuesta #{r.Id} [{r.Pregunta}] activa={(r.Activo ? 1 : 0)} patente={r.PatenteRequerida ?? "-"}");
            return r.Id;
        }

        private static void GuardarTraduccion(DAL_Traduccion dal, int idiomaId, string clave, string texto)
        {
            var actual = dal.Obtener(idiomaId, clave);
            if (actual == null)
                dal.Alta(new Traduccion(idiomaId, clave, texto, ModuloTraduccion) { CreadoPor = Auditoria.UsuarioActual() });
            else if (actual.Texto != texto)
            {
                actual.Texto = texto;
                actual.FechaModificacion = DateTime.Now;
                actual.ModificadoPor = Auditoria.UsuarioActual();
                dal.Modificar(actual);
            }
        }

        private static void Validar(ChatbotRespuesta r, IDictionary<string, TextoChatbot> textos)
        {
            if (!ListaClaves(r.PalabrasClave).Any()) throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_PALABRAS"));
            if (r.PalabrasClave.Length > DAL_ChatbotRespuesta.MaxLargoPalabras)
                throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_PALABRAS_LARGO", DAL_ChatbotRespuesta.MaxLargoPalabras));
            if (r.PatenteRequerida != null && new DAL_Patente().ObtenerPorCodigo(r.PatenteRequerida) == null)
                throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_PATENTE"));

            if (textos == null || !textos.TryGetValue("es", out var es) || es == null
                || string.IsNullOrWhiteSpace(es.Pregunta) || string.IsNullOrWhiteSpace(es.Respuesta))
                throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_TEXTO_ES"));
            foreach (var t in textos.Values.Where(x => x != null))
            {
                if ((t.Pregunta ?? "").Trim().Length > MaxLargoTexto || (t.Respuesta ?? "").Trim().Length > MaxLargoTexto)
                    throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_TEXTO_LARGO", MaxLargoTexto));
                if (ValidacionTexto.TieneCaracteresInvalidos(t.Pregunta, true) || ValidacionTexto.TieneCaracteresInvalidos(t.Respuesta, true))
                    throw new ExcepcionNegocio(Textos.T("ERR_CHATBOT_TEXTO_INVALIDO"));
            }
        }

        // Traduccion.Texto admite 500; se deja lugar para la marca de pendiente.
        public const int MaxLargoTexto = 490;
    }
}
