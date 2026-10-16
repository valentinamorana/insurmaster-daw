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
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_REQUERIDOS"));
            }

            var u = _dal.ObtenerPorNombre(nombreUsuario);
            if (u == null)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario no existe");
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_INVALIDO"));
            }

            if (!u.Activo)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario inactivo");
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_INACTIVO"));
            }
            // La fila del propio usuario se controla siempre, sin esperar a la
            // verificacion global (que se reutiliza 60 s): un hash de contrasena
            // cambiado por SQL no entra, ni siquiera con la excepcion del webmaster.
            // Va antes del control de bloqueo: el desbloqueo automatico de abajo
            // vuelve a sellar la fila y no puede sellar una fila manipulada.
            if (!string.Equals(u.DVH, VerificadorIntegridad.CalcularDVH(u), StringComparison.Ordinal))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Login rechazado: el registro del usuario {u.NombreUsuario} fue alterado fuera del sistema (DVH)",
                    SeveridadBitacora.Critical);
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_NO_DISPONIBLE"));
            }

            if (u.Bloqueado && BloqueoAdministrativoVencido(u))
            {
                u.Bloqueado = false;
                u.IntentosFallidos = 0;
                u.DVH = VerificadorIntegridad.CalcularDVH(u);
                GuardarProtegido(u);
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Auth",
                    $"Bloqueo de {u.NombreUsuario} levantado automaticamente a los {MinutosBloqueoAdministrativo} minutos (cuenta de administracion)",
                    SeveridadBitacora.Warning);
            }
            if (u.Bloqueado)
            {
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario bloqueado");
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_BLOQUEADO"));
            }

            var diferencias = VerificadorIntegridad.VerificarSiVencida();
            if (diferencias.Count > 0 && !u.TienePatente("WEBMASTER"))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Login bloqueado por integridad comprometida ({diferencias.Count} dif). Usuario={u.NombreUsuario}",
                    SeveridadBitacora.Critical);
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_NO_DISPONIBLE"));
            }

            if (!Hashing.Verificar(password, u.PasswordHash))
            {
                u.IntentosFallidos++;
                if (u.IntentosFallidos >= 3 && !u.Bloqueado)
                {
                    // El bloqueo SI integra el DVH: al activarlo recalculamos la integridad.
                    u.Bloqueado = true;
                    u.DVH = VerificadorIntegridad.CalcularDVH(u);
                    GuardarProtegido(u);
                }
                else
                {
                    // IntentosFallidos ya no integra el DVH: persistimos el contador
                    // sin recalcular la integridad en cada intento fallido. Solo se
                    // escriben las columnas de acceso: con Actualizar se reescribian
                    // Email/PasswordHash/DVH con lo leido al empezar el login, y si un
                    // administrador habia cambiado al usuario entremedio se perdia su
                    // cambio y el DVV dejaba de cerrar.
                    _dal.ActualizarAcceso(u.Id, u.IntentosFallidos, u.UltimoAcceso);
                }
                BO_Bitacora.LogLoginFail(nombreUsuario, "contrasena incorrecta (intento " + u.IntentosFallidos + ")");
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_INVALIDO"));
            }

            // IntentosFallidos y UltimoAcceso no integran el DVH: no hace falta
            // recalcular DVH/DVV en el login exitoso.
            u.IntentosFallidos = 0;
            u.UltimoAcceso = DateTime.Now;
            _dal.ActualizarAcceso(u.Id, u.IntentosFallidos, u.UltimoAcceso);

            BO_Bitacora.LogLoginOk(u.NombreUsuario, u.Id);
            return ResultadoAcceso.Exitoso(u);
        }

        // Tres intentos fallidos bloquean la cuenta y solo la desbloquea quien
        // administra usuarios. Pero el login es anonimo: cualquiera puede bloquear
        // a proposito al webmaster y a los administradores, y ahi no queda nadie
        // que desbloquee (ni que restaure si la integridad se rompe). Por eso el
        // bloqueo de las cuentas que administran (WEBMASTER / ABM_USUARIO) vence
        // solo; el del resto sigue necesitando a un administrador.
        internal const int MinutosBloqueoAdministrativo = 15;

        private static bool BloqueoAdministrativoVencido(Usuario u)
        {
            if (!u.TienePatente(PatenteWebmaster) && !u.TienePatente("ABM_USUARIO")) return false;
            // El bloqueo es la ultima escritura sobre la fila (DAL_Usuario.Actualizar
            // sella FechaModificacion): los intentos posteriores ya no la tocan.
            var desde = u.FechaModificacion ?? u.FechaCreacion;
            return (DateTime.Now - desde).TotalMinutes >= MinutosBloqueoAdministrativo;
        }

        // Cada usuario cambia su propia contrasena (antes solo podia hacerlo un
        // administrador desde el ABM). Pide la actual para que una sesion
        // abierta y desatendida no alcance para quedarse con la cuenta.
        public void CambiarPasswordPropia(int usuarioId, string passwordActual, string passwordNueva)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null || !u.Activo) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            if (string.IsNullOrEmpty(passwordActual) || !Hashing.Verificar(passwordActual, u.PasswordHash))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Cambio de contrasena rechazado para {u.NombreUsuario}: contrasena actual incorrecta",
                    SeveridadBitacora.Warning);
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_ACTUAL"));
            }
            ValidarPoliticaPassword(passwordNueva);
            if (Hashing.Verificar(passwordNueva, u.PasswordHash))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_IGUAL"));

            u.PasswordHash = Hashing.Calcular(passwordNueva);
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            GuardarProtegido(u);
            BO_Bitacora.LogModificacion("Usuario", $"Usuario #{u.Id} {u.NombreUsuario} cambio su contrasena");
        }

        // Para las reglas de negocio que dependen de quien opera (aprobaciones).
        internal static bool ActorTienePatente(string codigo)
        {
            var actorId = Auditoria.UsuarioActual();
            if (!actorId.HasValue) return true;   // semilla / procesos sin sesion
            var actor = new DAL_Usuario().ObtenerPorId(actorId.Value);
            return actor != null && actor.Activo && actor.TienePatente(codigo);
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
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_REQUERIDO"));
            ValidarPoliticaPassword(password);
            var anterior = _dal.ObtenerPorNombre(nombreUsuario);
            if (anterior != null && anterior.Activo) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_EXISTE"));

            var componentes = ValidarComponentes(componentesIds);
            ValidarAsignacionWebmaster(componentes);

            // El nombre de un usuario dado de baja no quedaba disponible nunca mas
            // ("ya existe") y tampoco habia forma de volver a habilitarlo. El alta
            // sobre un nombre dado de baja lo reactiva con los datos nuevos; el
            // registro (y su historial en la bitacora) es el mismo.
            if (anterior != null) return Reactivar(anterior, email, password, componentes);

            var u = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Email = email,
                PasswordHash = Hashing.Calcular(password)
            };
            Auditoria.AsignarCreacion(u);

            using (var uow = new UnidadDeTrabajo())
            {
                // Locks de integridad de las tablas que se escriben, antes de la primera
                // escritura (ver VerificadorIntegridad.EscribirProtegido). Igual en
                // Reactivar, Modificar y Baja.
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaUsuario, VerificadorIntegridad.TablaUsuarioComponente);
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

        private int Reactivar(Usuario u, string email, string password, List<Componente> componentes)
        {
            u.Email = email;
            u.PasswordHash = Hashing.Calcular(password);
            u.Bloqueado = false;
            u.IntentosFallidos = 0;
            u.Activo = true;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);

            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaUsuario, VerificadorIntegridad.TablaUsuarioComponente);
                _dal.Reactivar(u.Id);
                _dal.Actualizar(u);
                _dal.QuitarTodosLosComponentes(u.Id);
                foreach (var componenteId in componentes.Select(c => c.Id))
                    AsignarVinculo(u.Id, componenteId);
                // DVH sobre la fila tal como quedo guardada, con el lock tomado.
                VerificadorIntegridad.SellarUsuario(u.Id);
                VerificadorIntegridad.RecalcularDVVUsuarioComponente();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.LogAlta("Usuario",
                $"Reactivacion Usuario #{u.Id} {u.NombreUsuario} ({email}) con [{DescribirComponentes(componentes)}]");
            return u.Id;
        }

        // La edicion es una sola operacion: datos, contrasena (opcional) y arbol
        // de seguridad viajan juntos. Partida en tres llamadas, un rechazo tardio
        // -como el del ultimo administrador- dejaba el usuario a medio actualizar.
        public void Modificar(int usuarioId, string email, string passwordNueva, IEnumerable<int> componentesIds)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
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
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaUsuario, VerificadorIntegridad.TablaUsuarioComponente);
                // Se relee con el lock tomado: un login fallido simultaneo pudo cambiar
                // Bloqueado/IntentosFallidos, y Actualizar escribe la fila entera.
                var actual = _dal.ObtenerPorId(usuarioId) ?? u;
                actual.Email = u.Email;
                // Sin contrasena nueva no se toca: el hash leido antes del lock podria
                // pisar un cambio de contrasena hecho en paralelo.
                if (cambiaPassword) actual.PasswordHash = u.PasswordHash;
                actual.FechaModificacion = u.FechaModificacion;
                actual.ModificadoPor = u.ModificadoPor;
                _dal.Actualizar(actual);
                // La diferencia de familias/patentes se recalcula sobre lo que hay ahora
                // (otro administrador pudo editar al mismo usuario mientras tanto).
                var vigentes = actual.Componentes.Select(c => c.Id).ToList();
                agregados = deseados.Except(vigentes).ToList();
                quitados = vigentes.Except(deseados).ToList();
                foreach (var componenteId in quitados) _dal.QuitarComponente(usuarioId, componenteId);
                foreach (var componenteId in agregados) AsignarVinculo(usuarioId, componenteId);
                VerificadorIntegridad.SellarUsuario(usuarioId);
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
            // Desbloquear no pide ser webmaster aunque el bloqueado lo sea: no
            // cambia su contrasena ni sus permisos, solo le devuelve el acceso que
            // un tercero le quito errando la clave tres veces.
            u.Bloqueado = false;
            u.IntentosFallidos = 0;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            GuardarProtegido(u);
            BO_Bitacora.LogModificacion("Usuario", $"Desbloqueo de Usuario #{usuarioId} {u.NombreUsuario}");
        }

        public void Baja(int id)
        {
            var u = _dal.ObtenerPorId(id);
            if (u == null) return;
            if (id == Auditoria.UsuarioActual())
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_BAJA_PROPIA"));
            ValidarQuePuedeGestionar(u);
            ValidarQueNoSeaElUltimoAdministrador(id, new List<int>());

            u.Activo = false;
            u.DVH = VerificadorIntegridad.CalcularDVH(u);

            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaUsuario, VerificadorIntegridad.TablaUsuarioComponente);
                _dal.QuitarTodosLosComponentes(id);
                _dal.Baja(id, Auditoria.UsuarioActual(), u.DVH);
                // DVH recalculado sobre la fila guardada (u se leyo antes del lock).
                VerificadorIntegridad.SellarUsuario(id);
                VerificadorIntegridad.RecalcularDVVUsuarioComponente();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
            BO_Bitacora.LogBaja("Usuario", $"Baja Usuario #{id} {u.NombreUsuario}");
        }

        // Guarda la fila del usuario (cambio que afecta el DVH) con su DVH y el DVV en
        // una transaccion serializada por tabla (VerificadorIntegridad.EscribirProtegido).
        // El DVH se recalcula sobre lo guardado: u se leyo antes de tomar el lock.
        private void GuardarProtegido(Usuario u)
        {
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Actualizar(u);
                VerificadorIntegridad.SellarUsuario(u.Id);
            }, VerificadorIntegridad.TablaUsuario);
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
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_SIN_COMPONENTES"));

            var arbol = _dalPatente.ListarTodos();
            var componentes = new List<Componente>();
            foreach (var id in ids)
            {
                var componente = arbol.FirstOrDefault(c => c.Id == id);
                if (componente == null)
                    throw new ExcepcionNegocio(Textos.T("ERR_COMPONENTE_NO_DISPONIBLE"));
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
                        ? Textos.T("ERR_USUARIO_ULTIMO_WEBMASTER")
                        : Textos.T("ERR_USUARIO_ULTIMO_ADMIN"));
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
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_SOLO_WEBMASTER_MODIFICA"));
        }

        private static void ValidarAsignacionWebmaster(IEnumerable<Componente> componentes)
        {
            if (componentes.Any(c => c.TienePatente(PatenteWebmaster)) && !ActorEsWebmaster())
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_SOLO_WEBMASTER_ASIGNA"));
        }

        private static string DescribirComponentes(List<Componente> componentes)
        {
            return string.Join(", ", componentes.Select(c => c.EsFamilia ? c.Nombre : c.Codigo));
        }

        private static void ValidarPoliticaPassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_LARGO"));
            bool may = false, min = false, num = false, esp = false;
            foreach (var c in password)
            {
                if (char.IsUpper(c)) may = true;
                else if (char.IsLower(c)) min = true;
                else if (char.IsDigit(c)) num = true;
                else esp = true;
            }
            if (!(may && min && num && esp))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_POLITICA"));
        }

        public List<Usuario> Listar() => _dal.Listar(cargarComponentes: true);
        public Usuario ObtenerPorId(int id) => _dal.ObtenerPorId(id);
    }
}
