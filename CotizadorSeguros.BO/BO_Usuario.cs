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
        private readonly DAL_Patente _dalPatente = new DAL_Patente();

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

            // La fila del propio usuario se controla siempre, sin esperar a la
            // verificacion global (que se reutiliza 60 s): un hash de contrasena
            // cambiado por SQL no entra, ni siquiera con la excepcion del webmaster.
            if (!string.Equals(u.DVH, VerificadorIntegridad.CalcularDVH(u), StringComparison.Ordinal))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Login rechazado: el registro del usuario {u.NombreUsuario} fue alterado fuera del sistema (DVH)",
                    SeveridadBitacora.Critical);
                return ResultadoAcceso.Fallido("El sistema no está disponible en este momento. Intentá más tarde.");
            }

            var diferencias = VerificadorIntegridad.VerificarSiVencida();
            if (diferencias.Count > 0 && !u.TienePatente("WEBMASTER"))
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

        // El alta crea al usuario y le deja el arbol de seguridad armado en la
        // misma transaccion: un usuario sin componentes no puede hacer nada, asi
        // que no tiene sentido dejarlo a medio configurar si algo falla.
        public int Alta(string nombreUsuario, string email, string password, IEnumerable<int> componentesIds)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ExcepcionNegocio("Usuario requerido");
            ValidarPoliticaPassword(password);
            if (_dal.Existe(nombreUsuario)) throw new ExcepcionNegocio("Usuario ya existe");

            var componentes = ValidarComponentes(componentesIds);
            ValidarAsignacionWebmaster(componentes);

            var u = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Email = email,
                PasswordHash = Hashing.Calcular(password)
            };
            Auditoria.AsignarCreacion(u);

            using (var uow = new UnidadDeTrabajo())
            {
                var id = _dal.Alta(u);
                u.DVH = VerificadorIntegridad.CalcularDVH(u);
                _dal.ActualizarDVH(id, u.DVH);
                foreach (var componenteId in componentes.Select(c => c.Id))
                    AsignarVinculo(id, componenteId);

                VerificadorIntegridad.RecalcularDVVUsuario();
                VerificadorIntegridad.RecalcularDVVUsuarioComponente();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.LogAlta("Usuario",
                $"Alta Usuario #{u.Id} {nombreUsuario} ({email}) con [{DescribirComponentes(componentes)}]");
            return u.Id;
        }

        // La edicion es una sola operacion: datos, contrasena (opcional) y arbol
        // de seguridad viajan juntos. Partida en tres llamadas, un rechazo tardio
        // -como el del ultimo administrador- dejaba el usuario a medio actualizar.
        public void Modificar(int usuarioId, string email, string passwordNueva, IEnumerable<int> componentesIds)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) throw new ExcepcionNegocio("Usuario no existe");
            ValidarQuePuedeGestionar(u);

            var cambiaPassword = !string.IsNullOrWhiteSpace(passwordNueva);
            if (cambiaPassword) ValidarPoliticaPassword(passwordNueva);

            var componentes = ValidarComponentes(componentesIds);
            var deseados = componentes.Select(c => c.Id).ToList();
            var actuales = u.Componentes.Select(c => c.Id).ToList();
            var agregados = deseados.Except(actuales).ToList();
            var quitados = actuales.Except(deseados).ToList();
            ValidarAsignacionWebmaster(componentes.Where(c => agregados.Contains(c.Id)));
            if (quitados.Count > 0) ValidarQueNoSeaElUltimoAdministrador(usuarioId, deseados);

            u.Email = email;
            if (cambiaPassword) u.PasswordHash = Hashing.Calcular(passwordNueva);
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);

            using (var uow = new UnidadDeTrabajo())
            {
                _dal.Actualizar(u);
                foreach (var componenteId in quitados) _dal.QuitarComponente(usuarioId, componenteId);
                foreach (var componenteId in agregados) AsignarVinculo(usuarioId, componenteId);
                VerificadorIntegridad.RecalcularDVVUsuario();
                VerificadorIntegridad.RecalcularDVVUsuarioComponente();
                uow.Confirmar();
            }

            if (agregados.Count > 0 || quitados.Count > 0) VersionSeguridad.Marcar();

            BO_Bitacora.LogModificacion("Usuario",
                $"Modificacion Usuario #{usuarioId} {u.NombreUsuario} ({email})"
                + (cambiaPassword ? " + cambio de contrasena" : "")
                + $" con [{DescribirComponentes(componentes)}]");
        }

        public void Desbloquear(int usuarioId)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) return;
            ValidarQuePuedeGestionar(u);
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
            if (id == Auditoria.UsuarioActual())
                throw new ExcepcionNegocio("No podes darte de baja a vos mismo.");
            ValidarQuePuedeGestionar(u);
            ValidarQueNoSeaElUltimoAdministrador(id, new List<int>());

            u.Activo = false;
            u.DVH = VerificadorIntegridad.CalcularDVH(u);

            using (var uow = new UnidadDeTrabajo())
            {
                _dal.QuitarTodosLosComponentes(id);
                _dal.Baja(id, Auditoria.UsuarioActual(), u.DVH);
                VerificadorIntegridad.RecalcularDVVUsuario();
                VerificadorIntegridad.RecalcularDVVUsuarioComponente();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.LogBaja("Usuario", $"Baja Usuario #{id} {u.NombreUsuario}");
        }

        // ---- Asignacion de componentes ----

        private void AsignarVinculo(int usuarioId, int componenteId)
        {
            var vinculo = new UsuarioComponente { UsuarioId = usuarioId, ComponenteId = componenteId };
            _dal.AsignarComponente(usuarioId, componenteId, VerificadorIntegridad.CalcularDVH(vinculo));
        }

        private List<Componente> ValidarComponentes(IEnumerable<int> componentesIds)
        {
            var ids = (componentesIds ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (ids.Count == 0)
                throw new ExcepcionNegocio("Asignale al menos una familia o patente.");

            var arbol = _dalPatente.ListarTodos();
            var componentes = new List<Componente>();
            foreach (var id in ids)
            {
                var componente = arbol.FirstOrDefault(c => c.Id == id);
                if (componente == null)
                    throw new ExcepcionNegocio("Alguno de los componentes seleccionados ya no esta disponible.");
                componentes.Add(componente);
            }
            return componentes;
        }

        // Ultima red de seguridad del ABM: si esta operacion deja al sistema sin
        // nadie que pueda administrar usuarios, no queda forma de volver atras
        // desde la aplicacion.
        // Lo mismo vale para WEBMASTER: sin ningun webmaster nadie puede restaurar
        // ni recalcular la integridad, y el sistema queda en mantenimiento para siempre.
        private void ValidarQueNoSeaElUltimoAdministrador(int usuarioId, List<int> componentesQueQuedan)
        {
            var arbol = _dalPatente.ListarTodos();
            var objetivo = _dal.ObtenerPorId(usuarioId);
            var otros = _dal.Listar(cargarComponentes: true)
                            .Where(o => o.Id != usuarioId && o.Activo && !o.Bloqueado)
                            .ToList();

            foreach (var patenteCritica in new[] { "ABM_USUARIO", PatenteWebmaster })
            {
                // Solo importa si hoy la tiene: perderla no puede dejar al sistema sin ella.
                if (objetivo == null || !objetivo.TienePatente(patenteCritica)) continue;

                var seguiraTeniendola = componentesQueQuedan
                    .Select(id => arbol.FirstOrDefault(c => c.Id == id))
                    .Any(c => c != null && c.TienePatente(patenteCritica));
                if (seguiraTeniendola) continue;

                if (!otros.Exists(o => o.TienePatente(patenteCritica)))
                    throw new ExcepcionNegocio(patenteCritica == PatenteWebmaster
                        ? "Es el unico webmaster: asignale la familia Webmaster a otro usuario antes."
                        : "Es el unico usuario que puede administrar usuarios: asignale la patente a otro antes.");
            }
        }

        // ---- Separacion de funciones admin / webmaster ----
        // ABM_USUARIO alcanza para gestionar usuarios comunes, pero no para tocar
        // al webmaster ni repartir su patente: si no, un admin podria cambiarle la
        // contrasena o darse WEBMASTER, y con eso entrar con la integridad
        // comprometida y "Aceptar cambios" sobre datos manipulados.
        internal const string PatenteWebmaster = "WEBMASTER";

        internal static bool ActorEsWebmaster()
        {
            var actorId = Auditoria.UsuarioActual();
            if (!actorId.HasValue) return true;   // semilla / procesos sin sesion
            var actor = new DAL_Usuario().ObtenerPorId(actorId.Value);
            return actor != null && actor.Activo && actor.TienePatente(PatenteWebmaster);
        }

        private static void ValidarQuePuedeGestionar(Usuario objetivo)
        {
            if (objetivo.TienePatente(PatenteWebmaster) && !ActorEsWebmaster())
                throw new ExcepcionNegocio("Solo un webmaster puede modificar a otro webmaster.");
        }

        private static void ValidarAsignacionWebmaster(IEnumerable<Componente> componentes)
        {
            if (componentes.Any(c => c.TienePatente(PatenteWebmaster)) && !ActorEsWebmaster())
                throw new ExcepcionNegocio("Solo un webmaster puede asignar la familia o la patente Webmaster.");
        }

        private static string DescribirComponentes(List<Componente> componentes)
        {
            return string.Join(", ", componentes.Select(c => c.EsFamilia ? c.Nombre : c.Codigo));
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

        public List<Usuario> Listar() => _dal.Listar(cargarComponentes: true);
        public Usuario ObtenerPorId(int id) => _dal.ObtenerPorId(id);
    }
}
