using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web;
using System.Web.SessionState;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Unico lugar donde la GUI pregunta por permisos. Antes esta misma consulta
    // estaba copiada en PaginaSegura, Site.Master, Default y Mantenimiento, y
    // cada copia leia la sesion por su cuenta.
    //
    // Los componentes del usuario se cachean en la sesion para no ir a la base
    // en cada request, pero se revalidan contra VersionSeguridad: si el ABM toco
    // el arbol, la proxima pagina que el usuario abra ya lo ve. Sin eso, sacarle
    // una familia a alguien que esta logueado no tendria ningun efecto hasta que
    // cerrara sesion.
    public static class SesionSeguridad
    {
        private const string ClaveId = "IdUsuario";
        private const string ClaveNombre = "NombreUsuario";
        private const string ClaveComponentes = "Componentes";
        private const string ClaveVersion = "VersionSeguridad";

        // Fijacion de sesion: ASP.NET reutiliza el ASP.NET_SessionId que ya traia
        // el navegador, asi que quien logre plantarle uno a la victima compartiria
        // su sesion autenticada. Cada login genera ademas un token al azar que
        // viaja en una cookie propia y tiene que coincidir con el de la sesion.
        private const string ClaveToken = "TokenSesion";
        private const string CookieToken = "IM_Auth";

        public static int? IdUsuario => Sesion?[ClaveId] as int?;

        // Fila de SesionActiva de esta sesion (M-06): la abre Iniciar y la controla
        // cada pedido (SesionRegistrada). Si el webmaster la cierra, el usuario queda
        // afuera en su proximo pedido.
        private const string ClaveSesionActiva = "SesionActivaId";
        private const string ClaveCambioClave = "DebeCambiarClave";

        // A-01: la contrasena la eligio otro (semilla o administrador). Hasta cambiarla
        // (o saltearlo, solo un usuario de demo en Debug) no se puede usar el sistema:
        // PaginaSegura lleva a CambiarClave.aspx y los endpoints AJAX responden 403.
        public static bool DebeCambiarClave => Sesion?[ClaveCambioClave] as bool? == true;

        public static void ClaveCambiada()
        {
            var sesion = Sesion;
            if (sesion != null) sesion[ClaveCambioClave] = false;
        }
        private const int SinRegistro = 0;
        public static int? IdSesionActiva => Sesion?[ClaveSesionActiva] as int?;

        // Idioma elegido por el usuario. La clave es la que lee SujetoIdioma (BO);
        // se expone aca para que la GUI siga teniendo un unico punto de acceso.
        public static int? IdiomaId
        {
            get => Sesion?[SujetoIdioma.ClaveSesion] as int?;
            set { var s = Sesion; if (s != null) s[SujetoIdioma.ClaveSesion] = value; }
        }

        public static string NombreUsuario => Sesion?[ClaveNombre] as string;

        public static bool HaySesion => IdUsuario.HasValue && TokenValido() && SesionRegistrada() && UsuarioVigente();

        // La fila de SesionActiva sigue abierta? Se consulta una vez por pedido (el
        // resultado queda en HttpContext.Items). Con la base caida no se echa a nadie:
        // lo maneja la pagina, como en UsuarioVigente.
        private const string ClaveValidadaEnPedido = "IM_SesionActivaValidada";

        private static bool SesionRegistrada()
        {
            var contexto = HttpContext.Current;
            if (contexto?.Items[ClaveValidadaEnPedido] is bool yaValidada) return yaValidada;
            var sesion = Sesion;
            var id = IdSesionActiva;
            bool valida;
            if (sesion == null || !id.HasValue) valida = false;
            else if (id.Value == SinRegistro) valida = true;
            else
            {
                try { valida = new BO_SesionActiva().Validar(id.Value, sesion[ClaveToken] as string); }
                catch (System.Data.SqlClient.SqlException) { valida = true; }
            }
            if (!valida) sesion?.Clear();
            if (contexto != null) contexto.Items[ClaveValidadaEnPedido] = valida;
            return valida;
        }

        // Una sesion abierta vale mientras el usuario siga activo y con la misma
        // contrasena: si lo dan de baja o le cambian la clave, sus sesiones se cierran.
        // Se consulta la base solo cuando VersionSeguridad cambio, no en cada request.
        // El bloqueo por intentos fallidos NO cierra la sesion: lo provoca cualquiera
        // desde el login y serviria para echar al administrador. El bloqueo MANUAL del
        // webmaster si: es justamente para dejar afuera a esa cuenta. BO_Usuario marca
        // VersionSeguridad al bloquear, asi que se nota en el proximo pedido.
        private const string ClaveSello = "SelloUsuario";
        private const string ClaveVersionUsuario = "VersionUsuario";

        private static bool UsuarioVigente()
        {
            var sesion = Sesion;
            if (sesion == null) return false;
            var version = VersionSeguridad.Actual;
            if (sesion[ClaveVersionUsuario] as int? == version) return true;
            Usuario u;
            try { u = new BO_Usuario().ObtenerPorId(IdUsuario.Value); }
            catch (System.Data.SqlClient.SqlException) { return true; }   // base caida: lo maneja la pagina
            if (u == null || !u.Activo || (u.Bloqueado && u.BloqueoManual)
                || !string.Equals(sesion[ClaveSello] as string, Sello(u), StringComparison.Ordinal))
            {
                // Normalmente la BO ya la cerro (bloqueo, baja, cambio de contrasena); si
                // no, queda registrada como invalidada.
                var sesionId = IdSesionActiva;
                if (sesionId.HasValue) new BO_SesionActiva().CerrarPropia(sesionId.Value, MotivoCierreSesion.Invalidada);
                // Solo se limpia la sesion: escribir la cookie aca podria fallar si la
                // respuesta ya empezo a enviarse.
                sesion.Clear();
                return false;
            }
            sesion[ClaveVersionUsuario] = version;
            return true;
        }

        private static string Sello(Usuario u)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(u.PasswordHash ?? "")));
        }

        // Despues de cambiar la propia contrasena: esta sesion sigue, las otras no.
        public static void RenovarSello()
        {
            var sesion = Sesion;
            var id = IdUsuario;
            if (sesion == null || !id.HasValue) return;
            var version = VersionSeguridad.Actual;
            var u = new BO_Usuario().ObtenerPorId(id.Value);
            if (u == null) return;
            sesion[ClaveSello] = Sello(u);
            sesion[ClaveVersionUsuario] = version;
        }

        private static bool TokenValido()
        {
            var esperado = Sesion?[ClaveToken] as string;
            var recibido = HttpContext.Current?.Request.Cookies[CookieToken]?.Value;
            // En tiempo constante, como las contrasenas (auditoria A-14).
            return !string.IsNullOrEmpty(esperado) && Hashing.IgualesEnTiempoConstante(esperado, recibido);
        }

        public static void Iniciar(Usuario usuario)
        {
            var sesion = Sesion;
            if (sesion == null || usuario == null) return;

            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            var token = Convert.ToBase64String(bytes);

            // Si este navegador ya tenia una sesion abierta, queda cerrada.
            var anterior = IdSesionActiva;
            if (anterior.HasValue) new BO_SesionActiva().CerrarPropia(anterior.Value, MotivoCierreSesion.Logout);
            // Si no se puede registrar (base sin el script 012, por ejemplo despues de
            // restaurar un backup viejo) la sesion sigue solo en memoria, como antes, para
            // que el webmaster pueda entrar a Mantenimiento: la verificacion de integridad
            // ya informa la tabla que falta.
            int sesionId;
            try { sesionId = new BO_SesionActiva().Abrir(usuario.Id, token, HttpContext.Current?.Request.UserAgent); }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("[SesionActiva] no se registro la sesion: " + ex.Message);
                sesionId = SinRegistro;
            }

            sesion.Clear();
            sesion[ClaveToken] = token;
            sesion[ClaveSesionActiva] = sesionId;
            sesion[ClaveId] = usuario.Id;
            sesion[ClaveNombre] = usuario.NombreUsuario;
            sesion[ClaveSello] = Sello(usuario);
            sesion[ClaveVersionUsuario] = VersionSeguridad.Actual;
            sesion[ClaveCambioClave] = usuario.DebeCambiarClave;
            // Tiempo de inactividad de la sesion: lo configura el webmaster (RF-09) y se
            // aplica desde el proximo login.
            sesion.Timeout = BO_Configuracion.SesionMinutos;
            Guardar(usuario.Componentes);
            EscribirCookieToken(token, null);
        }

        public static void Cerrar(MotivoCierreSesion motivo = MotivoCierreSesion.Logout)
        {
            var sesionId = IdSesionActiva;
            if (sesionId.HasValue) new BO_SesionActiva().CerrarPropia(sesionId.Value, motivo);
            Sesion?.Clear();
            Sesion?.Abandon();
            EscribirCookieToken("", DateTime.UtcNow.AddDays(-1));
        }

        // Cierre de sesion pedido por el usuario: registra el logout en la bitacora
        // (antes de limpiar la sesion, que es de donde sale quien era) y la cierra.
        // Lo llaman los postbacks de "Salir" (Site.Master) y "Cerrar sesion"
        // (Mantenimiento); Logout.aspx por GET ya no cierra nada (CSRF).
        public static void Salir()
        {
            new BO_Usuario().CerrarSesion();
            Cerrar();
        }

        // ---- Segundo paso del login (M-02) ----
        // Despues de la contrasena correcta, si falta el codigo (o el alta del doble
        // factor), la sesion de ASP.NET solo guarda a quien le falta y hasta cuando: no
        // es una sesion iniciada (HaySesion sigue en false). La crea Iniciar cuando el
        // segundo paso es correcto.
        private const string ClaveSegundoPasoUsuario = "SegundoPasoUsuario";
        private const string ClaveSegundoPasoTipo = "SegundoPasoTipo";
        private const string ClaveSegundoPasoVence = "SegundoPasoVence";
        private const string ClaveSegundoPasoEmergencia = "SegundoPasoEmergencia";
        private const string ClaveSegundoPasoSecreto = "SegundoPasoSecreto";
        public static readonly TimeSpan VigenciaSegundoPaso = TimeSpan.FromMinutes(5);

        public static void IniciarSegundoPaso(int usuarioId, PasoAcceso paso)
        {
            var sesion = Sesion;
            if (sesion == null) return;
            sesion.Clear();
            sesion[ClaveSegundoPasoUsuario] = usuarioId;
            sesion[ClaveSegundoPasoTipo] = paso;
            sesion[ClaveSegundoPasoVence] = DateTime.UtcNow + VigenciaSegundoPaso;
        }

        // A quien le falta el segundo paso (null si no hay ninguno o ya vencio).
        public static int? UsuarioSegundoPaso(out PasoAcceso paso)
        {
            paso = PasoAcceso.Ninguno;
            var sesion = Sesion;
            var id = sesion?[ClaveSegundoPasoUsuario] as int?;
            var vence = sesion?[ClaveSegundoPasoVence] as DateTime?;
            if (!id.HasValue || !vence.HasValue || DateTime.UtcNow > vence.Value || !(sesion[ClaveSegundoPasoTipo] is PasoAcceso tipo))
            {
                TerminarSegundoPaso();
                return null;
            }
            paso = tipo;
            return id;
        }

        public static void TerminarSegundoPaso()
        {
            var sesion = Sesion;
            if (sesion == null) return;
            sesion.Remove(ClaveSegundoPasoUsuario);
            sesion.Remove(ClaveSegundoPasoTipo);
            sesion.Remove(ClaveSegundoPasoVence);
            sesion.Remove(ClaveSegundoPasoEmergencia);
            sesion.Remove(ClaveSegundoPasoSecreto);
        }

        // El secreto del alta, hasta que el primer codigo lo confirme (la base lo guarda
        // recien ahi). Queda en la sesion InProc, del lado del servidor.
        public static void GuardarSecretoAltaSegundoPaso(string secreto)
        {
            var sesion = Sesion;
            if (sesion != null && sesion[ClaveSegundoPasoUsuario] != null) sesion[ClaveSegundoPasoSecreto] = secreto;
        }

        public static string SecretoAltaSegundoPaso => Sesion?[ClaveSegundoPasoSecreto] as string;

        // La clave de emergencia del alta del webmaster (M-02), ya aceptada por la BO,
        // mientras dura el paso pendiente: la BO la vuelve a pedir al preparar y al
        // confirmar el alta. Se borra con el resto del paso (y Iniciar limpia la sesion).
        public static void GuardarClaveEmergenciaSegundoPaso(string clave)
        {
            var sesion = Sesion;
            if (sesion != null && sesion[ClaveSegundoPasoUsuario] != null) sesion[ClaveSegundoPasoEmergencia] = clave;
        }

        public static string ClaveEmergenciaSegundoPaso => Sesion?[ClaveSegundoPasoEmergencia] as string;

        // Fin de la sesion de ASP.NET por inactividad (Global.Session_End, sin pedido en
        // curso): la fila queda cerrada por vencimiento. Despues de un logout la sesion
        // ya esta vacia y no hace nada.
        public static void AlVencer(HttpSessionState sesion)
        {
            var sesionId = sesion?[ClaveSesionActiva] as int?;
            if (sesionId.HasValue) new BO_SesionActiva().CerrarPropia(sesionId.Value, MotivoCierreSesion.Vencimiento);
        }

        private static void EscribirCookieToken(string valor, DateTime? vence)
        {
            var contexto = HttpContext.Current;
            if (contexto == null) return;
            var cookie = new HttpCookie(CookieToken, valor)
            {
                HttpOnly = true,
                Secure = CookiesSeguras.Secure(contexto.Request),
                SameSite = SameSiteMode.Lax
            };
            if (vence.HasValue) cookie.Expires = vence.Value;
            contexto.Response.Cookies.Add(cookie);
        }

        public static bool TienePatente(string codigo)
        {
            if (string.IsNullOrEmpty(codigo)) return false;
            return Componentes.Exists(c => c.TienePatente(codigo));
        }

        public static List<Componente> Componentes
        {
            get
            {
                var sesion = Sesion;
                if (sesion == null) return new List<Componente>();

                var cacheados = sesion[ClaveComponentes] as List<Componente>;
                var version = sesion[ClaveVersion] as int?;
                if (cacheados != null && version == VersionSeguridad.Actual) return cacheados;

                var id = IdUsuario;
                if (!id.HasValue) return new List<Componente>();

                var usuario = new BO_Usuario().ObtenerPorId(id.Value);
                var frescos = usuario?.Componentes ?? new List<Componente>();
                Guardar(frescos);
                return frescos;
            }
        }

        private static void Guardar(List<Componente> componentes)
        {
            var sesion = Sesion;
            if (sesion == null) return;
            sesion[ClaveComponentes] = componentes ?? new List<Componente>();
            sesion[ClaveVersion] = VersionSeguridad.Actual;
        }

        // HttpContext.Session no es "puede venir null" y listo: LANZA HttpException
        // ("El estado de sesion no esta disponible en este contexto") si se la toca
        // antes de que corra el modulo de sesion — Application_Start, BeginRequest,
        // un request que no pide sesion. El ?. no alcanza, porque la excepcion sale
        // de la propiedad y no del contexto.
        //
        // Handler != null es la senal de que ASP.NET ya resolvio el handler del
        // request, y para ese momento la sesion existe. Es el mismo guard que usa
        // Auditoria.UsuarioActual().
        private static HttpSessionState Sesion
        {
            get
            {
                var contexto = HttpContext.Current;
                if (contexto?.Handler == null) return null;
                return contexto.Session;
            }
        }
    }

    // Implementacion web de IContextoUsuario (BO): la BO pregunta "quien opera" y
    // esto responde leyendo la sesion y el request, con el mismo guard de Handler
    // que SesionSeguridad. Se registra en Global.asax (Application_Start). Fuera de
    // un request (hilos de fondo, Application_Start) devuelve null, como antes.
    public sealed class ContextoUsuarioWeb : IContextoUsuario, IContextoPedido
    {
        // Local = la conexion viene de loopback y no la reenvio un proxy. Con el tunel
        // de Cloudflare la conexion tambien llega desde loopback, pero con
        // CF-Connecting-IP: eso no es un pedido local. Cualquier encabezado de reenvio
        // (aunque traiga basura) lo descarta.
        private static readonly string[] EncabezadosDeProxy =
            { BO.IpCliente.EncabezadoCloudflare, "X-Forwarded-For", "Forwarded", "X-Real-IP", "X-Forwarded-Host" };

        public bool EsPedidoLocal
        {
            get
            {
                var contexto = HttpContext.Current;
                if (contexto?.Handler == null) return false;
                var req = contexto.Request;
                var remota = req.ServerVariables["REMOTE_ADDR"];
                if (string.IsNullOrEmpty(remota) || !BO.IpCliente.EsLoopback(BO.IpCliente.Normalizar(remota))) return false;
                foreach (var encabezado in EncabezadosDeProxy)
                    if (req.Headers[encabezado] != null) return false;
                return true;
            }
        }

        public int? UsuarioId => SesionSeguridad.IdUsuario;

        public string NombreUsuario => SesionSeguridad.NombreUsuario;

        public string IpCliente
        {
            get
            {
                var contexto = HttpContext.Current;
                if (contexto?.Handler == null) return null;
                // La regla (CF-Connecting-IP solo detras de loopback) vive en BO.IpCliente.
                var req = contexto.Request;
                var remota = req.ServerVariables["REMOTE_ADDR"];
                if (string.IsNullOrEmpty(remota)) remota = req.UserHostAddress;
                return BO.IpCliente.Resolver(remota, req.Headers[BO.IpCliente.EncabezadoCloudflare]);
            }
        }
    }
}
