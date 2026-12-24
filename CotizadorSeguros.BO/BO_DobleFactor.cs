using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CotizadorSeguros.BO.Seguridad;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Doble factor TOTP (M-02), obligatorio para quien tenga WEBMASTER o ABM_USUARIO.
    //  - Alta: en el primer login despues del cambio se genera el secreto y se muestra
    //    como QR (otpauth://) y como clave para cargar a mano. Se confirma con un codigo
    //    valido; ahi se generan 8 codigos de recuperacion de un solo uso, que se
    //    muestran una sola vez y se guardan hasheados (PBKDF2, como las contrasenas).
    //  - Login: despues de la contrasena correcta viene el codigo (BO_Usuario.
    //    CompletarDobleFactor). Los fallos cuentan como intentos (RF-02).
    //  - Reinicio: el webmaster lo borra (por ejemplo, si el usuario perdio el celular)
    //    y en el proximo login se vuelve a dar de alta.
    public class BO_DobleFactor
    {
        public const string Emisor = "InsurMaster";
        public const int CantidadCodigosRecuperacion = 8;
        public const string PatenteReinicio = BO_Usuario.PatenteWebmaster;
        public const string PatenteAbmUsuario = CodigoPatente.AbmUsuario;

        // Reloj en UTC (el TOTP se calcula sobre UTC). Lo cambian las pruebas.
        internal static Func<DateTime> AhoraUtc = () => DateTime.UtcNow;

        private readonly DAL_DobleFactor _dal = new DAL_DobleFactor();

        // Quien lo necesita: WEBMASTER o ABM_USUARIO, con el arbol cargado o con el
        // arbol confiable (el webmaster entra asi con la integridad comprometida).
        public static bool Requiere(Usuario u)
        {
            if (u == null) return false;
            return u.TienePatente(BO_Usuario.PatenteWebmaster) || u.TienePatente(PatenteAbmUsuario)
                || VerificadorIntegridad.TienePatenteConfiable(u.Id, BO_Usuario.PatenteWebmaster)
                || VerificadorIntegridad.TienePatenteConfiable(u.Id, PatenteAbmUsuario);
        }

        // Que le falta a un usuario que ya dio la contrasena correcta.
        internal PasoAcceso PasoPendiente(Usuario u)
        {
            if (!Requiere(u)) return PasoAcceso.Ninguno;
            var df = _dal.Obtener(u.Id);
            return df != null && df.Confirmado ? PasoAcceso.CodigoDobleFactor : PasoAcceso.AltaDobleFactor;
        }

        // ---- Alta del webmaster: solo desde el servidor o con la clave de emergencia ----
        // Al webmaster le falta el doble factor la primera vez, despues de que otro
        // webmaster se lo reinicia o si alguien lo borro por SQL. En cualquiera de esos
        // casos, quien tenga solo su contrasena no tiene que poder cargar su propio
        // celular desde cualquier lado. El alta se acepta si el pedido viene del propio
        // servidor (localhost, sin proxy) o con la clave de emergencia de la variable de
        // entorno; queda en la bitacora como Critical.
        public const string VariableClaveEmergencia = "INSURMASTER_2FA_CLAVE_EMERGENCIA";
        public const int MinLargoClaveEmergencia = 20;

        internal static Func<string> LeerClaveEmergencia = () => Environment.GetEnvironmentVariable(VariableClaveEmergencia);

        internal enum CanalAlta { NoRestringida, Localhost, ClaveEmergencia, Denegada }

        public static bool AltaRestringida(Usuario u) =>
            u != null && (u.TienePatente(BO_Usuario.PatenteWebmaster) || VerificadorIntegridad.TienePatenteConfiable(u.Id, BO_Usuario.PatenteWebmaster));

        // Una clave corta (o sin configurar) no habilita nada.
        public static bool ClaveEmergenciaConfigurada
        {
            get
            {
                var clave = LeerClaveEmergencia();
                return clave != null && clave.Trim().Length >= MinLargoClaveEmergencia;
            }
        }

        internal static CanalAlta Canal(Usuario u, string claveEmergencia)
        {
            if (!AltaRestringida(u)) return CanalAlta.NoRestringida;
            if (ContextoUsuario.EsPedidoLocal) return CanalAlta.Localhost;
            if (!ClaveEmergenciaConfigurada || string.IsNullOrEmpty(claveEmergencia)) return CanalAlta.Denegada;
            return Totp.IgualesEnTiempoConstante(LeerClaveEmergencia().Trim(), claveEmergencia.Trim())
                ? CanalAlta.ClaveEmergencia : CanalAlta.Denegada;
        }

        // Para la GUI: el alta de este usuario, desde este pedido, necesita la clave?
        public bool PideClaveEmergencia(int usuarioId)
        {
            var u = new DAL_Usuario().ObtenerPorId(usuarioId);
            return u != null && AltaRestringida(u) && !ContextoUsuario.EsPedidoLocal;
        }

        // ---- Alta ----

        // Secreto pendiente de confirmacion (el mismo si se recarga la pagina). Solo para
        // quien lo necesita y todavia no lo confirmo: la GUI lo llama en el paso
        // intermedio del login, cuando todavia no hay sesion.
        // claveEmergencia: solo para el webmaster fuera del servidor (ver Canal). La GUI
        // la pide antes con BO_Usuario.AutorizarAltaDobleFactor, que cuenta los intentos.
        // No escribe nada: el secreto lo guarda la sesion del servidor hasta que el primer
        // codigo lo confirme (secretoActual: el que ya tenia, para que el QR no cambie al
        // recargar la pagina).
        public DatosAltaDobleFactor PrepararAlta(int usuarioId, string claveEmergencia = null, string secretoActual = null)
        {
            var u = new DAL_Usuario().ObtenerPorId(usuarioId);
            if (u == null || !u.Activo || PasoPendiente(u) != PasoAcceso.AltaDobleFactor)
                throw new ExcepcionNegocio(Textos.T("ERR_DOBLEFACTOR_NO_PENDIENTE"));
            if (Canal(u, claveEmergencia) == CanalAlta.Denegada)
                throw new ExcepcionNegocio(Textos.T("ERR_DOBLEFACTOR_ALTA_WEBMASTER"));
            var secreto = SecretoValido(secretoActual) ? secretoActual : Totp.Base32(Totp.GenerarSecreto());
            return new DatosAltaDobleFactor
            {
                Secreto = secreto,
                ClaveManual = Totp.EnGrupos(secreto),
                UriOtpAuth = Totp.UriOtpAuth(Emisor, u.NombreUsuario, secreto)
            };
        }

        // Confirma el alta con el primer codigo. Devuelve los codigos de recuperacion (en
        // claro, para mostrarlos una sola vez) o null si el codigo no es valido.
        internal List<string> ConfirmarAlta(int usuarioId, string secreto, string codigo)
        {
            if (!SecretoValido(secreto)) return null;
            if (!Totp.Verificar(Totp.DesdeBase32(secreto), codigo, AhoraUtc(), out var paso)) return null;

            var codigos = GenerarCodigosRecuperacion();
            if (!_dal.CrearConfirmado(usuarioId, secreto, paso, AlSegundo(DateTime.Now), codigos.Select(c => Hashing.Calcular(Normalizar(c))).ToList()))
                return null;
            return codigos;
        }

        // 20 bytes en Base32 (lo que genera GenerarSecreto): uno corto o con basura no.
        private static bool SecretoValido(string secreto)
        {
            if (string.IsNullOrEmpty(secreto) || secreto.Length != 32) return false;
            try { return Totp.DesdeBase32(secreto).Length == 20; }
            catch (FormatException) { return false; }
        }

        // ---- Segundo paso del login ----

        // Codigo de la app (6 digitos) o de recuperacion (XXXX-XXXX). Un codigo de la app
        // no se acepta dos veces (ni uno de un periodo ya usado); uno de recuperacion se
        // marca usado.
        internal bool VerificarCodigo(int usuarioId, string codigo, out bool fueDeRecuperacion)
        {
            fueDeRecuperacion = false;
            var df = _dal.Obtener(usuarioId);
            if (df == null || !df.Confirmado || string.IsNullOrEmpty(df.Secreto)) return false;
            var limpio = (codigo ?? "").Trim();

            if (EsFormatoRecuperacion(limpio))
            {
                fueDeRecuperacion = true;
                var normalizado = Normalizar(limpio);
                foreach (var c in _dal.ListarCodigosSinUsar(usuarioId))
                    if (Hashing.Verificar(normalizado, c.CodigoHash))
                    {
                        // Si la tabla fue alterada no se puede marcar como usado: no se
                        // acepta (un codigo de recuperacion no tiene que servir dos veces).
                        try { return _dal.MarcarCodigoUsado(c.Id, AlSegundo(DateTime.Now)); }
                        catch (IntegridadComprometidaException) { return false; }
                    }
                return false;
            }

            if (!Totp.Verificar(Totp.DesdeBase32(df.Secreto), limpio, AhoraUtc(), out var paso)) return false;
            if (!PasoNoUsadoEnMemoria(usuarioId, paso)) return false;
            try { return _dal.RegistrarPaso(usuarioId, paso); }
            catch (IntegridadComprometidaException)
            {
                // UsuarioDobleFactor alterada: no se puede grabar el periodo usado (la
                // escritura taparia la diferencia). Solo llega aca el webmaster (el resto
                // queda afuera por la integridad); la proteccion contra reusar el codigo
                // queda en memoria hasta que se restaure.
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Auth",
                    $"Código de doble factor aceptado sin grabar el período usado (UsuarioDobleFactor alterada). Usuario #{usuarioId}",
                    SeveridadBitacora.Warning);
                return true;
            }
        }

        // Ultimo periodo aceptado por usuario, en memoria: respaldo de UltimoPaso para
        // cuando la tabla no se puede escribir. Se controla siempre (no cuesta nada).
        private static readonly Dictionary<int, long> _ultimoPasoEnMemoria = new Dictionary<int, long>();

        private static bool PasoNoUsadoEnMemoria(int usuarioId, long paso)
        {
            lock (_ultimoPasoEnMemoria)
            {
                if (_ultimoPasoEnMemoria.TryGetValue(usuarioId, out var ultimo) && paso <= ultimo) return false;
                _ultimoPasoEnMemoria[usuarioId] = paso;
                return true;
            }
        }

        public int CodigosRecuperacionRestantes(int usuarioId) => _dal.ListarCodigosSinUsar(usuarioId).Count;

        // ---- Reinicio (webmaster) ----

        public void Reiniciar(int usuarioId, string motivo)
        {
            BO_Usuario.ExigirPatente(PatenteReinicio);
            var motivoValido = BO_Usuario.ValidarMotivoBloqueo(motivo);
            var actor = Auditoria.UsuarioActual();
            // El propio no: con una sesion robada alcanzaria para reemplazar el celular.
            if (actor == usuarioId) throw new ExcepcionNegocio(Textos.T("ERR_DOBLEFACTOR_REINICIO_PROPIO"));
            var u = new DAL_Usuario().ObtenerPorId(usuarioId);
            if (u == null) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            if (!_dal.Eliminar(usuarioId)) throw new ExcepcionNegocio(Textos.T("ERR_DOBLEFACTOR_SIN_ALTA"));

            // Sus sesiones abiertas se cierran: entraron con el factor que ya no vale.
            var cerradas = BO_SesionActiva.CerrarTodas(usuarioId, MotivoCierreSesion.Forzado);
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, BO_Usuario.ModuloSeguridad,
                $"Doble factor de Usuario #{u.Id} {u.NombreUsuario} reiniciado por {ContextoUsuario.NombreUsuario ?? "#" + actor}. " +
                $"Motivo: {motivoValido}. Sesiones cerradas: {cerradas}", SeveridadBitacora.Warning);
        }

        // Para la pantalla del webmaster: quienes ya lo tienen confirmado.
        public HashSet<int> UsuariosConDobleFactor()
        {
            BO_Usuario.ExigirPatente(BO_Usuario.PatenteBloquearUsuario);
            return _dal.UsuariosConfirmados();
        }

        // ---- Codigos de recuperacion ----

        // Sin 0/O ni 1/I/L, para que se puedan copiar a mano sin confusion.
        private const string AlfabetoCodigos = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        internal static List<string> GenerarCodigosRecuperacion()
        {
            var codigos = new List<string>(CantidadCodigosRecuperacion);
            var bytes = new byte[8];
            using (var rng = RandomNumberGenerator.Create())
            {
                while (codigos.Count < CantidadCodigosRecuperacion)
                {
                    var sb = new StringBuilder(9);
                    for (var i = 0; i < 8; i++)
                    {
                        // Rechazo de los valores que sesgarian el modulo.
                        byte b;
                        do { rng.GetBytes(bytes, 0, 1); b = bytes[0]; } while (b >= 256 - 256 % AlfabetoCodigos.Length);
                        if (i == 4) sb.Append('-');
                        sb.Append(AlfabetoCodigos[b % AlfabetoCodigos.Length]);
                    }
                    var codigo = sb.ToString();
                    if (!codigos.Contains(codigo)) codigos.Add(codigo);
                }
            }
            return codigos;
        }

        internal static bool EsFormatoRecuperacion(string codigo)
        {
            var n = Normalizar(codigo);
            return n.Length == 8 && n.All(c => AlfabetoCodigos.IndexOf(c) >= 0);
        }

        // Sin guion ni espacios y en mayusculas: "abcd-2345" y "ABCD 2345" son el mismo.
        private static string Normalizar(string codigo) =>
            new string((codigo ?? "").Where(c => c != '-' && c != ' ').ToArray()).ToUpperInvariant();

        private static DateTime AlSegundo(DateTime d) => d.AddTicks(-(d.Ticks % TimeSpan.TicksPerSecond));
    }
}
