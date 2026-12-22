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

        // Idioma elegido por el usuario. La clave es la que lee SujetoIdioma (BO);
        // se expone aca para que la GUI siga teniendo un unico punto de acceso.
        public static int? IdiomaId
        {
            get => Sesion?[SujetoIdioma.ClaveSesion] as int?;
            set { var s = Sesion; if (s != null) s[SujetoIdioma.ClaveSesion] = value; }
        }

        public static string NombreUsuario => Sesion?[ClaveNombre] as string;

        public static bool HaySesion => IdUsuario.HasValue && TokenValido() && UsuarioVigente();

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
            return !string.IsNullOrEmpty(esperado) && string.Equals(esperado, recibido, StringComparison.Ordinal);
        }

        public static void Iniciar(Usuario usuario)
        {
            var sesion = Sesion;
            if (sesion == null || usuario == null) return;

            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            var token = Convert.ToBase64String(bytes);

            sesion.Clear();
            sesion[ClaveToken] = token;
            sesion[ClaveId] = usuario.Id;
            sesion[ClaveNombre] = usuario.NombreUsuario;
            sesion[ClaveSello] = Sello(usuario);
            sesion[ClaveVersionUsuario] = VersionSeguridad.Actual;
            // Tiempo de inactividad de la sesion: lo configura el webmaster (RF-09) y se
            // aplica desde el proximo login.
            sesion.Timeout = BO_Configuracion.SesionMinutos;
            Guardar(usuario.Componentes);
            EscribirCookieToken(token, null);
        }

        public static void Cerrar()
        {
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

        private static void EscribirCookieToken(string valor, DateTime? vence)
        {
            var contexto = HttpContext.Current;
            if (contexto == null) return;
            var cookie = new HttpCookie(CookieToken, valor)
            {
                HttpOnly = true,
                Secure = contexto.Request.IsSecureConnection,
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
    public sealed class ContextoUsuarioWeb : IContextoUsuario
    {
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
