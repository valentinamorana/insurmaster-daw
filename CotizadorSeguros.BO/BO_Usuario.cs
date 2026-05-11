using System;
using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Usuario
    {
        private readonly DAL_Usuario _dal = new DAL_Usuario();

        public Usuario Login(string nombreUsuario, string password)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(password))
            {
                BO_Bitacora.LogLoginFail(nombreUsuario ?? "(vacio)", "credenciales vacias");
                throw new ExcepcionLogin("Usuario y contrasena requeridos");
            }

            var u = _dal.ObtenerPorNombre(nombreUsuario);
            if (u == null)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario no existe");
                throw new ExcepcionLogin("Usuario no existe");
            }
            if (!u.Activo)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario inactivo");
                throw new ExcepcionLogin("Usuario inactivo");
            }
            if (u.Bloqueado)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario bloqueado");
                throw new ExcepcionLogin("Usuario bloqueado por demasiados intentos");
            }

            if (!BCrypt.Net.BCrypt.Verify(password, u.PasswordHash))
            {
                u.IntentosFallidos++;
                if (u.IntentosFallidos >= 3) u.Bloqueado = true;
                _dal.Actualizar(u);
                BO_Bitacora.LogLoginFail(nombreUsuario, "contrasena incorrecta (intento " + u.IntentosFallidos + ")");
                throw new ExcepcionLogin("Contrasena incorrecta");
            }

            u.IntentosFallidos = 0;
            u.UltimoAcceso = DateTime.Now;
            _dal.Actualizar(u);

            Sesion.Instancia.Inicializar(u);
            BO_Bitacora.LogLoginOk(u.NombreUsuario, u.Id);
            return u;
        }

        public void Logout()
        {
            var idUsuario = Auditoria.UsuarioActual();
            var nombre = Sesion.Instancia?.UsuarioActual?.NombreUsuario;
            Sesion.Instancia.Limpiar();
            if (idUsuario.HasValue)
                BO_Bitacora.Log(TipoEventoBitacora.Logout, "Auth", "Logout de " + (nombre ?? "?"));
        }

        public int Alta(string nombreUsuario, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario) || password == null || password.Length < 6)
                throw new ExcepcionNegocio("Usuario invalido o password muy corta (>=6 caracteres)");
            if (_dal.Existe(nombreUsuario)) throw new ExcepcionNegocio("Usuario ya existe");

            var u = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password)
            };
            Auditoria.AsignarCreacion(u);
            var id = _dal.Alta(u);
            BO_Bitacora.LogAlta("Usuario", $"Alta Usuario #{id} {nombreUsuario} ({email})");
            return id;
        }

        public void CambiarPassword(int usuarioId, string passwordNueva)
        {
            if (passwordNueva == null || passwordNueva.Length < 6)
                throw new ExcepcionNegocio("Password debe tener al menos 6 caracteres");
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) throw new ExcepcionNegocio("Usuario no existe");
            u.PasswordHash = BCrypt.Net.BCrypt.HashPassword(passwordNueva);
            Auditoria.AsignarModificacion(u);
            _dal.Actualizar(u);
            BO_Bitacora.LogModificacion("Usuario", $"Cambio de password de Usuario #{usuarioId} {u.NombreUsuario}");
        }

        public void Desbloquear(int usuarioId)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) return;
            u.Bloqueado = false;
            u.IntentosFallidos = 0;
            Auditoria.AsignarModificacion(u);
            _dal.Actualizar(u);
            BO_Bitacora.LogModificacion("Usuario", $"Desbloqueo de Usuario #{usuarioId} {u.NombreUsuario}");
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
