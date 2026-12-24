using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using CotizadorSeguros.BO.Correo;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Recuperacion de contrasena por correo (RF-07).
    //  - El pedido contesta SIEMPRE lo mismo y tarda lo mismo, exista o no el usuario:
    //    no sirve para averiguar que usuarios o correos hay.
    //  - Token de 32 bytes de RNGCryptoServiceProvider, de un solo uso, con vencimiento
    //    configurable (RECUPERACION_MINUTOS, 30 por defecto). En la base solo su SHA-256.
    //  - Hasta 3 pedidos por usuario por hora; desde una IP bloqueada (RF-03) no se envia nada.
    //  - La bitacora registra el pedido, el envio y el cambio; nunca el token.
    public class BO_RecuperacionClave
    {
        public const string ClaveMinutos = "RECUPERACION_MINUTOS";
        public const int MinutosPorDefecto = 30, MinutosMinimo = 5, MinutosMaximo = 1440;
        public const int MaxPedidosPorHora = 3;
        public const int MaxLargoIngreso = 254;
        private const string Modulo = "Auth";

        private static readonly DAL_RecuperacionClave _dal = new DAL_RecuperacionClave();
        private static readonly DAL_Usuario _dalUsuario = new DAL_Usuario();

        // Reloj y tiempo minimo de respuesta (las pruebas los cambian).
        internal static Func<DateTime> Ahora = () => DateTime.Now;
        internal static TimeSpan DuracionMinima = TimeSpan.FromMilliseconds(1500);

        public static int MinutosVencimiento() => BO_Configuracion.Entero(ClaveMinutos);

        // urlRestablecer: la direccion de RestablecerClave.aspx; el token se agrega al final.
        // Devuelve el mensaje para mostrar, que es siempre el mismo.
        public string Solicitar(string usuarioOEmail, string urlRestablecer)
        {
            var reloj = Stopwatch.StartNew();
            try { Procesar((usuarioOEmail ?? "").Trim(), urlRestablecer); }
            catch (Exception ex)
            {
                // Ni un error cambia la respuesta (seria otra forma de distinguir casos).
                Trace.TraceError("BO_RecuperacionClave.Solicitar fallo: " + ex);
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, Modulo, "Recuperación de contraseña: error al procesar el pedido (" + ex.GetType().Name + ")", SeveridadBitacora.Error);
            }
            // En un ciclo: Sleep trunca a milisegundos y puede despertar un instante antes.
            for (var resto = DuracionMinima - reloj.Elapsed; resto > TimeSpan.Zero; resto = DuracionMinima - reloj.Elapsed)
                Thread.Sleep(Math.Max(1, (int)Math.Ceiling(resto.TotalMilliseconds)));
            return Textos.T("RECUPERAR_MSG_ENVIADO");
        }

        private void Procesar(string ingreso, string urlRestablecer)
        {
            var ip = ContextoUsuario.IpCliente;
            if (ingreso.Length == 0 || ingreso.Length > MaxLargoIngreso) return;

            if (DetectorActividadSospechosa.IpBloqueada(ip))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, Modulo, $"Recuperación de contraseña rechazada: IP {ip ?? "-"} bloqueada", SeveridadBitacora.Warning);
                return;
            }

            var u = Buscar(ingreso);
            if (u == null || !u.Activo || string.IsNullOrWhiteSpace(u.Email))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, Modulo,
                    $"Recuperación de contraseña pedida para un usuario inexistente, inactivo o sin correo (IP {ip ?? "-"})", SeveridadBitacora.Warning);
                // Mismo trabajo que el camino real: generar y hashear un token.
                Hash(NuevoToken());
                return;
            }

            // Al segundo: la columna DATETIME redondea a 1/300 s y el vencimiento guardado
            // quedaria unos milisegundos despues de lo calculado.
            var ahora = AlSegundo(Ahora());
            if (_dal.ContarDesde(u.Id, ahora.AddHours(-1)) >= MaxPedidosPorHora)
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, Modulo,
                    $"Recuperación de contraseña rechazada para {u.NombreUsuario}: más de {MaxPedidosPorHora} pedidos en una hora (IP {ip ?? "-"})", SeveridadBitacora.Warning);
                return;
            }

            var minutos = MinutosVencimiento();
            var token = NuevoToken();
            _dal.Alta(u.Id, Hash(token), ahora, ahora.AddMinutes(minutos));
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, Modulo, $"Recuperación de contraseña pedida para {u.NombreUsuario} (IP {ip ?? "-"})", SeveridadBitacora.Info);

            var link = urlRestablecer + (urlRestablecer.Contains("?") ? "&" : "?") + "t=" + token;
            ServicioCorreo.Actual.Enviar(new MensajeCorreo
            {
                Para = u.Email,
                Asunto = Textos.T("RECUPERAR_CORREO_ASUNTO"),
                Cuerpo = Textos.T("RECUPERAR_CORREO_CUERPO", u.NombreUsuario, link, minutos)
            });
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, Modulo, $"Correo de recuperación de contraseña enviado a {u.NombreUsuario}", SeveridadBitacora.Info);
        }

        // Por nombre de usuario o por correo (sin distinguir mayusculas). El correo esta
        // cifrado: se compara descifrado entre los usuarios activos.
        private static Usuario Buscar(string ingreso)
        {
            var u = _dalUsuario.ObtenerPorNombre(ingreso);
            if (u != null) return u;
            if (!ingreso.Contains("@")) return null;
            return _dalUsuario.Listar().FirstOrDefault(x => string.Equals(x.Email?.Trim(), ingreso, StringComparison.OrdinalIgnoreCase));
        }

        // Si el link sirve todavia (para mostrar o no el formulario). No lo consume.
        public bool TokenVigente(string token)
        {
            if (!FormatoValido(token)) return false;
            var r = _dal.ObtenerPorHash(Hash(token));
            return r != null && r.VigenteEn(Ahora());
        }

        public void Restablecer(string token, string passwordNueva)
        {
            var invalido = new ExcepcionNegocio(Textos.T("ERR_RECUPERAR_TOKEN"));
            if (!FormatoValido(token)) throw invalido;
            var ahora = Ahora();
            var r = _dal.ObtenerPorHash(Hash(token));
            if (r == null || !r.VigenteEn(ahora))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, Modulo,
                    $"Restablecimiento de contraseña rechazado: link {(r == null ? "inexistente" : r.Usado ? "ya usado" : "vencido")} (IP {ContextoUsuario.IpCliente ?? "-"})", SeveridadBitacora.Warning);
                throw invalido;
            }
            var u = _dalUsuario.ObtenerPorId(r.UsuarioId);
            if (u == null || !u.Activo) throw invalido;

            // La politica se controla antes de consumir el link: si no la cumple, se puede reintentar.
            BO_Usuario.ValidarNuevaPorRecuperacion(u, passwordNueva);

            bool desbloqueo;
            using (var uow = new UnidadDeTrabajo())
            {
                // Mismo orden de locks que el resto: primero Usuario.
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaUsuario);
                if (!_dal.MarcarUsado(r.Id, ahora)) throw invalido;
                _dal.InvalidarPendientes(u.Id, ahora);
                desbloqueo = new BO_Usuario().GuardarPorRecuperacion(u, passwordNueva);
                uow.Confirmar();
            }
            // Las sesiones abiertas del usuario se cierran (cambio el sello: SesionSeguridad)
            // y quedan cerradas en SesionActiva (M-06).
            VersionSeguridad.Marcar();
            BO_SesionActiva.CerrarTodas(u.Id, MotivoCierreSesion.CambioClave);
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, Modulo,
                $"Contraseña de {u.NombreUsuario} restablecida por recuperación" + (desbloqueo ? "; se levantó su bloqueo automático" : "")
                + (u.BloqueoManual ? "; sigue con bloqueo manual" : ""), SeveridadBitacora.Warning);
        }

        private static DateTime AlSegundo(DateTime d) => d.AddTicks(-(d.Ticks % TimeSpan.TicksPerSecond));

        // ---- Token ----

        private const int BytesToken = 32;

        internal static string NuevoToken()
        {
            var bytes = new byte[BytesToken];
            using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(bytes);
            // Base64 apto para URL, sin relleno: 43 caracteres.
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        internal static bool FormatoValido(string token) =>
            !string.IsNullOrEmpty(token) && token.Length == 43
            && token.All(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_');

        internal static string Hash(string token)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(token ?? ""));
                var sb = new StringBuilder(64);
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
