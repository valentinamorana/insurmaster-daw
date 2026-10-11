using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Sujeto del patron Observer para el idioma (IObservable<Idioma>).
    //
    // Las paginas y el master se suscriben al iniciar el request; cuando el
    // usuario cambia el idioma, CambiarIdioma avisa a todos con OnNext y cada
    // observer vuelve a traducir sus controles. Es el mismo esquema que el
    // IdiomaBLL del sistema de escritorio, con una diferencia: en web una
    // pagina vive un solo request, asi que la lista de observers no puede ser
    // un singleton de proceso (mezclaria pantallas de distintos usuarios y no
    // se liberaria nunca). Hay una instancia por request, guardada en
    // HttpContext.Items.
    //
    // El idioma en uso es de la sesion (cada usuario elige el suyo); la cookie
    // lo recuerda entre sesiones y EsDefecto define con cual se arranca.
    public sealed class SujetoIdioma : IObservable<Idioma>
    {
        public const string ClaveItems = "SujetoIdioma";
        public const string ClaveSesion = "IdiomaId";
        public const string NombreCookie = "idioma";

        // Para codigo que corre sin request (Application_Start, tests).
        private static readonly SujetoIdioma _sinContexto = new SujetoIdioma();

        private readonly List<IObserver<Idioma>> _observers = new List<IObserver<Idioma>>();
        private Idioma _actual;

        private SujetoIdioma() { }

        public static SujetoIdioma Actual
        {
            get
            {
                var ctx = HttpContext.Current;
                if (ctx == null) return _sinContexto;

                var sujeto = ctx.Items[ClaveItems] as SujetoIdioma;
                if (sujeto == null)
                {
                    sujeto = new SujetoIdioma();
                    ctx.Items[ClaveItems] = sujeto;
                }
                return sujeto;
            }
        }

        // Descarta el sujeto del request. Application_Error lo llama antes del
        // Server.Transfer a ErrorPage: el mismo HttpContext sigue vivo y los
        // observers registrados son los de la pagina que acaba de fallar.
        public static void Reiniciar()
        {
            HttpContext.Current?.Items.Remove(ClaveItems);
        }

        // ---- Idioma actual ----

        public Idioma IdiomaActual
        {
            get
            {
                if (_actual == null) _actual = Resolver();
                return _actual;
            }
        }

        private static Idioma Resolver()
        {
            try
            {
                var activos = BO_Idioma.ListarActivos();
                var elegido = LeerSesion() ?? LeerCookie();
                Idioma idioma = null;
                if (elegido.HasValue) idioma = activos.FirstOrDefault(i => i.Id == elegido.Value);
                return idioma
                    ?? activos.FirstOrDefault(i => i.EsDefecto)
                    ?? activos.FirstOrDefault();
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[SujetoIdioma.Resolver] " + ex.Message);
                return null;
            }
        }

        // Devuelve true si el idioma cambio (y por lo tanto se notifico).
        public bool CambiarIdioma(int idiomaId)
        {
            var actual = IdiomaActual;
            if (actual != null && actual.Id == idiomaId) return false;

            var nuevo = BO_Idioma.ListarActivos().FirstOrDefault(i => i.Id == idiomaId);
            if (nuevo == null) return false;

            GuardarSesion(idiomaId);
            GuardarCookie(idiomaId);
            _actual = nuevo;
            Notificar();
            return true;
        }

        // ---- Observer ----

        public IDisposable Subscribe(IObserver<Idioma> observer)
        {
            if (observer == null) throw new ArgumentNullException(nameof(observer));
            if (!_observers.Contains(observer)) _observers.Add(observer);
            return new DesuscriptorIdioma(_observers, observer);
        }

        public void Notificar()
        {
            var idioma = IdiomaActual;
            if (idioma == null) return;

            // Snapshot: un observer puede desuscribirse (o suscribir otro) en su OnNext.
            foreach (var observer in _observers.ToArray())
            {
                try
                {
                    observer.OnNext(idioma);
                }
                catch (Exception ex)
                {
                    Trace.TraceError("[SujetoIdioma.Notificar] " + observer.GetType().Name + ": " + ex);
                    try { observer.OnError(ex); } catch { /* el observer ya fallo una vez */ }
                }
            }
        }

        // ---- Traduccion ----

        // Idioma actual -> idioma defecto -> texto de fabrica (TraduccionesSemilla)
        // -> la misma clave. Nunca lanza: una pantalla con una clave sin traducir
        // tiene que renderizar igual. La semilla cubre el codigo que corre sin
        // base o sin request (tests, arranque): un mensaje de la BO sale legible.
        public string Traducir(string clave)
        {
            if (TryTraducir(clave, out var texto)) return texto;
            return TraduccionesSemilla.TextoDeFabrica(clave, _actual?.Codigo) ?? clave;
        }

        // Traduccion con argumentos {0}, {1}... Si el texto (editado desde el ABM)
        // tiene un formato roto se devuelve sin reemplazar en vez de lanzar.
        public string Traducir(string clave, params object[] args)
        {
            var texto = Traducir(clave);
            if (args == null || args.Length == 0) return texto;
            try { return string.Format(texto, args); }
            catch (FormatException) { return texto; }
        }

        // Nombre visible de un codigo de catalogo (FORMAPAGO_CONTADO, TIPOVEHICULO_SUV...).
        // El codigo sigue siendo el dato; solo cambia lo que se muestra. Sin
        // traduccion se muestra el codigo tal cual.
        public string TraducirCodigo(string prefijo, object codigo)
        {
            var texto = (codigo ?? "").ToString().Trim();
            if (texto.Length == 0) return "";
            var clave = prefijo + texto.ToUpperInvariant();
            var traducido = Traducir(clave);
            return traducido == clave ? texto : traducido;
        }

        // Nombre visible de un valor de enum: clave TIPO_VALOR en mayusculas
        // (ESTADOPOLIZA_VIGENTE). Algunos valores reutilizan la clave que ya
        // tenia su pantalla (ver _aliasEnum). Sin traduccion, el nombre del valor.
        public string TraducirEnum(object valor)
        {
            if (valor == null) return "";
            if (!(valor is Enum)) return valor.ToString();
            var clave = ClaveEnum((Enum)valor);
            var traducido = Traducir(clave);
            return traducido == clave ? valor.ToString() : traducido;
        }

        // Textos que el propio sistema genero y quedaron guardados en un idioma
        // (motivos de endoso: "Emision", "Suspender poliza: falta de pago"...).
        // Se reconocen contra las plantillas de fabrica de cada idioma y se
        // vuelven a armar en el idioma actual. Lo que escribio un usuario no
        // coincide con ninguna plantilla y se muestra tal cual.
        public string TraducirTextoSistema(string texto, string prefijoClaves)
        {
            if (string.IsNullOrWhiteSpace(texto)) return texto;
            foreach (var plantilla in Plantillas(prefijoClaves))
            {
                var m = plantilla.Patron.Match(texto.Trim());
                if (!m.Success) continue;
                var args = m.Groups.Cast<Group>().Skip(1)
                    .Select(g => (object)TraducirTextoSistema(g.Value, prefijoClaves)).ToArray();
                return Traducir(plantilla.Clave, args);
            }
            return texto;
        }

        private sealed class Plantilla
        {
            public string Clave;
            public Regex Patron;
            public int Fijos;
        }

        private static readonly Dictionary<string, List<Plantilla>> _plantillas = new Dictionary<string, List<Plantilla>>();

        private static List<Plantilla> Plantillas(string prefijo)
        {
            lock (_plantillas)
            {
                if (_plantillas.TryGetValue(prefijo, out var lista)) return lista;
                lista = new List<Plantilla>();
                foreach (var e in TraduccionesSemilla.Entradas.Where(e => e.Clave.StartsWith(prefijo, StringComparison.Ordinal)))
                {
                    foreach (var codigo in new[] { TraduccionesSemilla.CodigoEspanol, TraduccionesSemilla.CodigoIngles })
                    {
                        var texto = e.Texto(codigo);
                        if (string.IsNullOrEmpty(texto)) continue;
                        var patron = "^" + Regex.Replace(Regex.Escape(texto), @"\\{\d+}", "(.+)") + "$";
                        lista.Add(new Plantilla
                        {
                            Clave = e.Clave,
                            Patron = new Regex(patron, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
                            Fijos = Regex.Replace(texto, @"\{\d+\}", "").Length
                        });
                    }
                }
                // La plantilla mas especifica primero: "Suspender poliza: {0}" antes que "Reversion de {0}".
                lista = lista.OrderByDescending(p => p.Fijos).ToList();
                _plantillas[prefijo] = lista;
                return lista;
            }
        }

        // Las familias y patentes de fabrica son parte del sistema (no las cargo un
        // usuario), asi que su nombre se muestra en el idioma actual. Las creadas
        // desde el ABM se muestran con el nombre que les pusieron.
        public string NombreComponente(Componente c)
        {
            if (c == null) return "";
            if (!c.EsSistema) return c.Nombre;
            var clave = c.EsFamilia
                ? "FAMILIA_" + (c.Nombre ?? "").Trim().ToUpperInvariant()
                : "PATENTE_" + (c.Codigo ?? "").Trim().ToUpperInvariant();
            var traducido = Traducir(clave);
            return traducido == clave ? c.Nombre : traducido;
        }

        public static string ClaveEnum(Enum valor)
        {
            var clave = (valor.GetType().Name + "_" + valor).ToUpperInvariant();
            return _aliasEnum.TryGetValue(clave, out var alias) ? alias : clave;
        }

        private static readonly Dictionary<string, string> _aliasEnum = new Dictionary<string, string>
        {
            { "CATEGORIACOBERTURA_RESPONSABILIDADCIVIL", "COBERTURAS_LBL_RC" },
            { "CATEGORIACOBERTURA_TERCEROSCOMPLETOS", "COBERTURAS_LBL_TERCEROS" },
            { "CATEGORIACOBERTURA_TODORIESGO", "COBERTURAS_LBL_TODO_RIESGO" },
            { "TIPODESCUENTO_PORCENTAJE", "DESCUENTOS_LBL_PORCENTAJE" },
            { "TIPODESCUENTO_MONTOFIJO", "DESCUENTOS_LBL_MONTO_FIJO" },
            { "TIPODESCUENTO_ESCALONADO", "DESCUENTOS_LBL_ESCALONADO" }
        };

        public bool TryTraducir(string clave, out string texto)
        {
            texto = null;
            if (string.IsNullOrEmpty(clave)) return false;
            try
            {
                var idioma = IdiomaActual;
                if (idioma != null && BO_Idioma.Diccionario(idioma.Id).TryGetValue(clave, out texto)) return true;

                var defecto = BO_Idioma.ObtenerDefectoCacheado();
                if (defecto != null && (idioma == null || defecto.Id != idioma.Id) &&
                    BO_Idioma.Diccionario(defecto.Id).TryGetValue(clave, out texto)) return true;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[SujetoIdioma.Traducir] " + ex.Message);
            }
            return false;
        }

        // ---- Sesion y cookie ----

        // HttpContext.Session lanza si se la toca antes de que corra el modulo de
        // sesion; Handler != null indica que ya esta disponible (ver SesionSeguridad).
        private static System.Web.SessionState.HttpSessionState Sesion()
        {
            var ctx = HttpContext.Current;
            if (ctx?.Handler == null) return null;
            return ctx.Session;
        }

        private static int? LeerSesion() => Sesion()?[ClaveSesion] as int?;

        private static void GuardarSesion(int idiomaId)
        {
            var sesion = Sesion();
            if (sesion != null) sesion[ClaveSesion] = idiomaId;
        }

        private static int? LeerCookie()
        {
            var cookie = HttpContext.Current?.Request.Cookies[NombreCookie];
            return cookie != null && int.TryParse(cookie.Value, out var id) ? (int?)id : null;
        }

        private static void GuardarCookie(int idiomaId)
        {
            var ctx = HttpContext.Current;
            if (ctx == null) return;
            ctx.Response.Cookies.Add(new HttpCookie(NombreCookie, idiomaId.ToString())
            {
                Expires = DateTime.Now.AddYears(1),
                HttpOnly = true
            });
        }
    }

    // Lo que devuelve Subscribe: al disponerlo, el observer deja de recibir avisos.
    internal sealed class DesuscriptorIdioma : IDisposable
    {
        private readonly List<IObserver<Idioma>> _observers;
        private IObserver<Idioma> _observer;

        public DesuscriptorIdioma(List<IObserver<Idioma>> observers, IObserver<Idioma> observer)
        {
            _observers = observers;
            _observer = observer;
        }

        public void Dispose()
        {
            if (_observer == null) return;
            _observers.Remove(_observer);
            _observer = null;
        }
    }
}
