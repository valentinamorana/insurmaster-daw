using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Usuario
    {
        private readonly DAL_Usuario _dal = new DAL_Usuario();

        public ResultadoAcceso IniciarSesion(string nombreUsuario, string password)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(password))
            {
                BO_Bitacora.LogLoginFail(nombreUsuario ?? "(vacio)", "credenciales vacias");
                return ResultadoAcceso.Fallido("Usuario y contrasena requeridos");
            }

            var u = _dal.ObtenerPorNombre(nombreUsuario);
            if (u == null)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario no existe");
                return ResultadoAcceso.Fallido("Usuario o contrasena invalidos");
            }

            if (!u.Activo)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario inactivo");
                return ResultadoAcceso.Fallido("Usuario inactivo");
            }
            if (u.Bloqueado)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario bloqueado");
                return ResultadoAcceso.Fallido("Usuario bloqueado por demasiados intentos");
            }

            var diferencias = VerificadorIntegridad.Verificar();
            if (diferencias.Count > 0 && !TienePermiso(u, "WEBMASTER"))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Login bloqueado por integridad comprometida ({diferencias.Count} dif). Usuario={u.NombreUsuario}",
                    SeveridadBitacora.Critical);
                return ResultadoAcceso.Fallido("El sistema no está disponible en este momento. Intentá más tarde.");
            }

            if (!Hashing.Verificar(password, u.PasswordHash))
            {
                u.IntentosFallidos++;
                if (u.IntentosFallidos >= 3 && !u.Bloqueado)
                {
                    // El bloqueo SI integra el DVH: al activarlo recalculamos la integridad.
                    u.Bloqueado = true;
                    u.DVH = VerificadorIntegridad.CalcularDVH(u);
                    _dal.Actualizar(u);
                    VerificadorIntegridad.RecalcularDVVUsuario();
                }
                else
                {
                    // IntentosFallidos ya no integra el DVH: persistimos el contador
                    // sin recalcular la integridad en cada intento fallido.
                    _dal.Actualizar(u);
                }
                BO_Bitacora.LogLoginFail(nombreUsuario, "contrasena incorrecta (intento " + u.IntentosFallidos + ")");
                return ResultadoAcceso.Fallido("Usuario o contrasena invalidos");
            }

            // IntentosFallidos y UltimoAcceso no integran el DVH: no hace falta
            // recalcular DVH/DVV en el login exitoso.
            u.IntentosFallidos = 0;
            u.UltimoAcceso = DateTime.Now;
            _dal.Actualizar(u);

            BO_Bitacora.LogLoginOk(u.NombreUsuario, u.Id);
            return ResultadoAcceso.Exitoso(u);
        }

        public void CerrarSesion()
        {
            var idUsuario = Auditoria.UsuarioActual();
            var nombre = HttpContext.Current?.Session?["NombreUsuario"] as string;
            if (idUsuario.HasValue)
                BO_Bitacora.Log(TipoEventoBitacora.Logout, "Auth", "Logout de " + (nombre ?? "?"));
        }

        public int Alta(string nombreUsuario, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ExcepcionNegocio("Usuario requerido");
            ValidarPoliticaPassword(password);
            if (_dal.Existe(nombreUsuario)) throw new ExcepcionNegocio("Usuario ya existe");

            var u = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Email = email,
                PasswordHash = Hashing.Calcular(password)
            };
            Auditoria.AsignarCreacion(u);
            var id = _dal.Alta(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            _dal.ActualizarDVH(id, u.DVH);
            VerificadorIntegridad.RecalcularDVVUsuario();
            BO_Bitacora.LogAlta("Usuario", $"Alta Usuario #{id} {nombreUsuario} ({email})");
            return id;
        }

        public void CambiarPassword(int usuarioId, string passwordNueva)
        {
            ValidarPoliticaPassword(passwordNueva);
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) throw new ExcepcionNegocio("Usuario no existe");
            u.PasswordHash = Hashing.Calcular(passwordNueva);
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            _dal.Actualizar(u);
            VerificadorIntegridad.RecalcularDVVUsuario();
            BO_Bitacora.LogModificacion("Usuario", $"Cambio de password de Usuario #{usuarioId} {u.NombreUsuario}");
        }

        public void Desbloquear(int usuarioId)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) return;
            u.Bloqueado = false;
            u.IntentosFallidos = 0;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            _dal.Actualizar(u);
            VerificadorIntegridad.RecalcularDVVUsuario();
            BO_Bitacora.LogModificacion("Usuario", $"Desbloqueo de Usuario #{usuarioId} {u.NombreUsuario}");
        }

        public void Baja(int id)
        {
            var u = _dal.ObtenerPorId(id);
            if (u == null) return;
            u.Activo = false;
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            _dal.Baja(id, Auditoria.UsuarioActual(), u.DVH);
            VerificadorIntegridad.RecalcularDVVUsuario();
            BO_Bitacora.LogBaja("Usuario", $"Baja Usuario #{id} {u.NombreUsuario}");
        }

        private static void ValidarPoliticaPassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new ExcepcionNegocio("La contrasena debe tener al menos 8 caracteres.");
            bool may = false, min = false, num = false, esp = false;
            foreach (var c in password)
            {
                if (char.IsUpper(c)) may = true;
                else if (char.IsLower(c)) min = true;
                else if (char.IsDigit(c)) num = true;
                else esp = true;
            }
            if (!(may && min && num && esp))
                throw new ExcepcionNegocio("La contrasena debe incluir mayuscula, minuscula, numero y caracter especial.");
        }

        private static bool TienePermiso(Usuario u, string codigo)
        {
            if (u?.Permisos == null) return false;
            return u.Permisos.Any(c => c.TienePermiso(codigo));
        }

        public void AsignarComponente(int usuarioId, int componenteId)
        {
            _dal.AsignarComponente(usuarioId, componenteId);
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Usuario",
                $"Asignar Componente #{componenteId} a Usuario #{usuarioId}");
        }

        public void QuitarComponente(int usuarioId, int componenteId)
        {
            _dal.QuitarComponente(usuarioId, componenteId);
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Usuario",
                $"Quitar Componente #{componenteId} a Usuario #{usuarioId}");
        }
        public List<Usuario> Listar() => _dal.Listar();
        public Usuario ObtenerPorId(int id) => _dal.ObtenerPorId(id);
    }
}
