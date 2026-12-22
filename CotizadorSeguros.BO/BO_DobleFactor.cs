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
        public const string PatenteAbmUsuario = "ABM_USUARIO";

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

        // ---- Alta ----

        // Secreto pendiente de confirmacion (el mismo si se recarga la pagina). Solo para
        // quien lo necesita y todavia no lo confirmo: la GUI lo llama en el paso
        // intermedio del login, cuando todavia no hay sesion.
        public DatosAltaDobleFactor PrepararAlta(int usuarioId)
        {
            var u = new DAL_Usuario().ObtenerPorId(usuarioId);
            if (u == null || !u.Activo || PasoPendiente(u) != PasoAcceso.AltaDobleFactor)
                throw new ExcepcionNegocio(Textos.T("ERR_DOBLEFACTOR_NO_PENDIENTE"));
            var secreto = _dal.CrearPendiente(usuarioId, Totp.Base32(Totp.GenerarSecreto()), AlSegundo(DateTime.Now))
                          ?? throw new ExcepcionNegocio(Textos.T("ERR_DOBLEFACTOR_NO_PENDIENTE"));
            return new DatosAltaDobleFactor
            {
                ClaveManual = Totp.EnGrupos(secreto),
                UriOtpAuth = Totp.UriOtpAuth(Emisor, u.NombreUsuario, secreto)
            };
        }

        // Confirma el alta con el primer codigo. Devuelve los codigos de recuperacion (en
        // claro, para mostrarlos una sola vez) o null si el codigo no es valido.
        internal List<string> ConfirmarAlta(int usuarioId, string codigo)
        {
            var df = _dal.Obtener(usuarioId);
            if (df == null || df.Confirmado || string.IsNullOrEmpty(df.Secreto)) return null;
            if (!Totp.Verificar(Totp.DesdeBase32(df.Secreto), codigo, AhoraUtc(), out var paso)) return null;

            var codigos = GenerarCodigosRecuperacion();
            if (!_dal.Confirmar(usuarioId, paso, AlSegundo(DateTime.Now), codigos.Select(c => Hashing.Calcular(Normalizar(c))).ToList()))
                return null;
            return codigos;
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
                        return _dal.MarcarCodigoUsado(c.Id, AlSegundo(DateTime.Now));
                return false;
            }

            return Totp.Verificar(Totp.DesdeBase32(df.Secreto), limpio, AhoraUtc(), out var paso)
                && _dal.RegistrarPaso(usuarioId, paso);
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
