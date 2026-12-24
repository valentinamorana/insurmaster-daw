using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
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
                BO_IntentoLogin.Registrar(nombreUsuario, null, MotivoIntentoLogin.CredencialesVacias);
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_REQUERIDOS"));
            }

            // RF-03: una IP bloqueada por actividad sospechosa no llega a buscar al
            // usuario. Mismo mensaje generico y mismo costo (hash de relleno) que un
            // usuario inexistente: no se delata ni el bloqueo ni si el usuario existe.
            if (DetectorActividadSospechosa.IpBloqueada(IpCliente.Normalizar(ContextoUsuario.IpCliente)))
            {
                Hashing.VerificarDeRelleno(password);
                BO_Bitacora.LogLoginFail(nombreUsuario, "ip bloqueada");
                BO_IntentoLogin.Registrar(nombreUsuario, null, MotivoIntentoLogin.IpBloqueada);
                return LoginFallido();
            }

            // Un unico mensaje para usuario inexistente, inactivo, bloqueado o
            // contrasena incorrecta. Antes cada caso tenia el suyo ("Usuario
            // inactivo", "Usuario bloqueado...") y el login anonimo servia para
            // averiguar que nombres de usuario existen. El motivo real queda en la
            // bitacora. En esos casos igual se calcula un hash de relleno, para que
            // el tiempo de respuesta tampoco lo delate.
            // Un nombre que no puede existir (mas de 50, caracteres de control) se
            // rechaza igual que uno inexistente. Antes "admin" + NUL entraba como admin.
            var u = nombreUsuario.Length > 50 || nombreUsuario != nombreUsuario.Trim()
                    || ValidacionTexto.TieneCaracteresInvalidos(nombreUsuario, false)
                ? null : _dal.ObtenerPorNombre(nombreUsuario);
            // La intercalacion de la base ignora muchos caracteres al comparar
            // ("admin" + "ș" encontraba a admin): el nombre tiene que ser el mismo.
            if (u != null && !string.Equals(u.NombreUsuario, nombreUsuario, StringComparison.OrdinalIgnoreCase)) u = null;
            if (u == null || !u.Activo)
            {
                Hashing.VerificarDeRelleno(password);
                BO_Bitacora.LogLoginFail(nombreUsuario, u == null ? "usuario no existe" : "usuario inactivo");
                BO_IntentoLogin.Registrar(nombreUsuario, u?.Id,
                    u == null ? MotivoIntentoLogin.UsuarioInexistente : MotivoIntentoLogin.UsuarioInactivo);
                return LoginFallido();
            }

            // La fila del propio usuario se controla siempre, sin esperar a la
            // verificacion global (que se reutiliza 60 s): un hash de contrasena
            // cambiado por SQL no entra, ni siquiera con la excepcion del webmaster.
            // Va antes de cualquier escritura (desbloqueo automatico, contador,
            // bloqueo): no se escribe ni se vuelve a sellar una fila manipulada.
            // Se contesta "no disponible" con cualquier contrasena: si solo lo veia
            // quien daba la correcta, el mensaje servia para probar claves sin
            // limite (esta rama no suma intentos fallidos).
            if (!DvhUsuarioCoincide(u))
            {
                Hashing.VerificarDeRelleno(password);
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Login rechazado: el registro del usuario {u.NombreUsuario} fue alterado fuera del sistema (DVH)",
                    SeveridadBitacora.Critical);
                BO_IntentoLogin.Registrar(nombreUsuario, u.Id, MotivoIntentoLogin.FilaAlterada);
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_NO_DISPONIBLE"));
            }

            if (u.Bloqueado && BloqueoAdministrativoVencido(u))
            {
                if (CambiarBloqueo(u.Id, bloqueado: false))
                {
                    u.Bloqueado = false;
                    u.IntentosFallidos = 0;
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Auth",
                        $"Bloqueo de {u.NombreUsuario} levantado automáticamente a los {MinutosBloqueoAdministrativo} minutos (cuenta de administración)",
                        SeveridadBitacora.Warning);
                }
            }

            // Cuenta bloqueada: ni se evalua la contrasena. Si se contestara distinto
            // con la contrasena correcta, el bloqueo no frenaria nada: se podria
            // seguir probando claves y reconocer la buena por el mensaje.
            if (u.Bloqueado)
            {
                Hashing.VerificarDeRelleno(password);
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario bloqueado");
                BO_IntentoLogin.Registrar(nombreUsuario, u.Id, MotivoIntentoLogin.UsuarioBloqueado);
                return LoginFallido();
            }

            // Reserva atomica del intento ANTES de evaluar la contrasena (ver
            // DAL_Usuario.RegistrarIntento): con pedidos en paralelo cada uno recibe
            // un numero distinto y, entre todos, nunca se evaluan mas de
            // MaxIntentosFallidos contrasenas antes del bloqueo. IntentosFallidos no
            // integra el DVH, asi que no hace falta tocar DVH/DVV por esto.
            var maxIntentos = MaxIntentosFallidos;
            var intento = _dal.RegistrarIntento(u.Id);
            if (!intento.HasValue || intento.Value > maxIntentos)
            {
                Hashing.VerificarDeRelleno(password);
                // Si el bloqueo del intento que llego al limite fallo, se reintenta aca.
                if (intento.HasValue) IntentarBloquear(u);
                BO_Bitacora.LogLoginFail(nombreUsuario, "usuario bloqueado");
                BO_IntentoLogin.Registrar(nombreUsuario, u.Id, MotivoIntentoLogin.UsuarioBloqueado);
                return LoginFallido();
            }

            if (!Hashing.Verificar(password, u.PasswordHash))
            {
                // Tercer intento fallido: se bloquea. Bloqueado SI integra el DVH:
                // CambiarBloqueo sella la fila y el DVV en la misma transaccion.
                if (intento.Value >= maxIntentos) IntentarBloquear(u);
                BO_Bitacora.LogLoginFail(nombreUsuario, "contraseña incorrecta (intento " + intento.Value + ")");
                BO_IntentoLogin.Registrar(nombreUsuario, u.Id, MotivoIntentoLogin.ContrasenaIncorrecta, intento.Value);
                return LoginFallido();
            }

            // Contrasena correcta: el intento reservado no cuenta como fallido.
            // Con la integridad comprometida solo entra el webmaster, para restaurar.
            // Pero el arbol de seguridad puede ser justamente lo adulterado (un
            // INSERT en UsuarioComponente hacia la familia Webmaster): por eso aca
            // WEBMASTER se calcula solo con vinculos y componentes cuyo DVH coincide.
            var diferencias = VerificadorIntegridad.VerificarSiVencida();
            if (diferencias.Count > 0 && !VerificadorIntegridad.TienePatenteConfiable(u.Id, PatenteWebmaster))
            {
                _dal.ActualizarAcceso(u.Id, 0, u.UltimoAcceso);
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Login bloqueado por integridad comprometida ({diferencias.Count} dif). Usuario={u.NombreUsuario}",
                    SeveridadBitacora.Critical);
                BO_IntentoLogin.Registrar(nombreUsuario, u.Id, MotivoIntentoLogin.IntegridadComprometida);
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_NO_DISPONIBLE"));
            }

            // M-02: quien tiene WEBMASTER o ABM_USUARIO necesita ademas el codigo de su
            // app (o darlo de alta). Todavia no hay sesion: la crea el segundo paso.
            var paso = new BO_DobleFactor().PasoPendiente(u);
            if (paso != PasoAcceso.Ninguno)
            {
                // La contrasena fue correcta: el intento reservado no cuenta, pero los
                // fallos anteriores tampoco se borran. Si se reiniciaran aca, volver a
                // poner la contrasena daria intentos de codigo sin limite.
                _dal.ActualizarAcceso(u.Id, Math.Max(0, intento.Value - 1), u.UltimoAcceso);
                ActualizarHashSiEsLegado(u, password);
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Auth",
                    $"Contraseña correcta de {u.NombreUsuario}: falta el segundo paso ({(paso == PasoAcceso.AltaDobleFactor ? "alta del doble factor" : "código")})",
                    SeveridadBitacora.Info);
                return ResultadoAcceso.Pendiente(u, paso);
            }

            // IntentosFallidos y UltimoAcceso no integran el DVH: no hace falta
            // recalcular DVH/DVV en el login exitoso.
            u.IntentosFallidos = 0;
            u.UltimoAcceso = DateTime.Now;
            _dal.ActualizarAcceso(u.Id, u.IntentosFallidos, u.UltimoAcceso);

            ActualizarHashSiEsLegado(u, password);

            BO_Bitacora.LogLoginOk(u.NombreUsuario, u.Id);
            BO_IntentoLogin.Registrar(nombreUsuario, u.Id, MotivoIntentoLogin.Exitoso);
            return ResultadoAcceso.Exitoso(u);
        }

        // ---- Segundo paso del login (M-02) ----

        // Codigo de la app o de recuperacion, despues de la contrasena correcta.
        public ResultadoAcceso CompletarDobleFactor(int usuarioId, string codigo) =>
            SegundoPaso(usuarioId, codigo, PasoAcceso.CodigoDobleFactor, null, false, out _, null);

        // Alta del doble factor: el primer codigo confirma el secreto. Si es valido,
        // devuelve los codigos de recuperacion (se muestran una sola vez).
        // claveEmergencia: la del webmaster fuera del servidor (ver BO_DobleFactor.Canal).
        // secreto: el de BO_DobleFactor.PrepararAlta (lo guarda la sesion del servidor).
        public ResultadoAcceso ConfirmarAltaDobleFactor(int usuarioId, string secreto, string codigo, out List<string> codigosRecuperacion,
                                                        string claveEmergencia = null) =>
            SegundoPaso(usuarioId, codigo, PasoAcceso.AltaDobleFactor, claveEmergencia, false, out codigosRecuperacion, secreto);

        // Webmaster fuera del servidor: antes de ver el QR tiene que dar la clave de
        // emergencia. Una clave incorrecta cuenta como intento fallido, igual que un
        // codigo. Exito = puede seguir con el alta (todavia no hay sesion).
        public ResultadoAcceso AutorizarAltaDobleFactor(int usuarioId, string claveEmergencia) =>
            SegundoPaso(usuarioId, null, PasoAcceso.AltaDobleFactor, claveEmergencia, true, out _, null);

        // Mismas reglas que la contrasena: cada codigo incorrecto suma un intento
        // fallido (motivo CodigoDobleFactorIncorrecto) y al llegar al limite la cuenta
        // se bloquea. La sesion la crea quien llama, solo si esto devuelve Exito.
        private ResultadoAcceso SegundoPaso(int usuarioId, string codigo, PasoAcceso esperado, string claveEmergencia,
                                            bool soloAutorizar, out List<string> codigosRecuperacion, string secretoAlta)
        {
            codigosRecuperacion = null;
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null || !u.Activo || !DvhUsuarioCoincide(u) || u.Bloqueado)
            {
                BO_Bitacora.LogLoginFail(u?.NombreUsuario ?? "#" + usuarioId, "segundo paso sobre una cuenta no disponible");
                BO_IntentoLogin.Registrar(u?.NombreUsuario, u?.Id,
                    u != null && u.Bloqueado ? MotivoIntentoLogin.UsuarioBloqueado : MotivoIntentoLogin.UsuarioInactivo);
                return LoginFallido();
            }

            var dobleFactor = new BO_DobleFactor();
            if (dobleFactor.PasoPendiente(u) != esperado)
                return ResultadoAcceso.Fallido(Textos.T("ERR_DOBLEFACTOR_NO_PENDIENTE"));

            // La integridad pudo romperse entre los dos pasos: misma regla que con la contrasena.
            var diferencias = VerificadorIntegridad.VerificarSiVencida();
            if (diferencias.Count > 0 && !VerificadorIntegridad.TienePatenteConfiable(u.Id, PatenteWebmaster))
            {
                BO_IntentoLogin.Registrar(u.NombreUsuario, u.Id, MotivoIntentoLogin.IntegridadComprometida);
                return ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_NO_DISPONIBLE"));
            }

            var maxIntentos = MaxIntentosFallidos;
            var intento = _dal.RegistrarIntento(u.Id);
            if (!intento.HasValue || intento.Value > maxIntentos)
            {
                if (intento.HasValue) IntentarBloquear(u);
                BO_Bitacora.LogLoginFail(u.NombreUsuario, "usuario bloqueado");
                BO_IntentoLogin.Registrar(u.NombreUsuario, u.Id, MotivoIntentoLogin.UsuarioBloqueado);
                return LoginFallido();
            }

            // Alta del webmaster: desde el servidor o con la clave de emergencia.
            var canal = esperado == PasoAcceso.AltaDobleFactor ? BO_DobleFactor.Canal(u, claveEmergencia) : BO_DobleFactor.CanalAlta.NoRestringida;
            if (canal == BO_DobleFactor.CanalAlta.Denegada)
            {
                if (intento.Value >= maxIntentos) IntentarBloquear(u);
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Alta de doble factor del webmaster {u.NombreUsuario} rechazada: no es un pedido del servidor y la clave de emergencia " +
                    (BO_DobleFactor.ClaveEmergenciaConfigurada ? "no coincide" : "no está configurada") + " (intento " + intento.Value + ")",
                    SeveridadBitacora.Critical);
                BO_IntentoLogin.Registrar(u.NombreUsuario, u.Id, MotivoIntentoLogin.CodigoDobleFactorIncorrecto, intento.Value);
                return intento.Value >= maxIntentos ? LoginFallido() : ResultadoAcceso.Fallido(Textos.T("ERR_DOBLEFACTOR_ALTA_WEBMASTER"));
            }
            if (soloAutorizar)
            {
                // La clave fue correcta: el intento reservado no cuenta (los anteriores si).
                _dal.ActualizarAcceso(u.Id, Math.Max(0, intento.Value - 1), u.UltimoAcceso);
                return ResultadoAcceso.Pendiente(u, PasoAcceso.AltaDobleFactor);
            }

            bool valido;
            var deRecuperacion = false;
            if (esperado == PasoAcceso.AltaDobleFactor)
            {
                codigosRecuperacion = dobleFactor.ConfirmarAlta(u.Id, secretoAlta, codigo);
                valido = codigosRecuperacion != null;
            }
            else valido = dobleFactor.VerificarCodigo(u.Id, codigo, out deRecuperacion);

            if (!valido)
            {
                if (intento.Value >= maxIntentos) IntentarBloquear(u);
                BO_Bitacora.LogLoginFail(u.NombreUsuario, "código de doble factor incorrecto (intento " + intento.Value + ")");
                BO_IntentoLogin.Registrar(u.NombreUsuario, u.Id, MotivoIntentoLogin.CodigoDobleFactorIncorrecto, intento.Value);
                return intento.Value >= maxIntentos ? LoginFallido() : ResultadoAcceso.Fallido(Textos.T("ERR_DOBLEFACTOR_CODIGO"));
            }

            u.IntentosFallidos = 0;
            u.UltimoAcceso = DateTime.Now;
            _dal.ActualizarAcceso(u.Id, u.IntentosFallidos, u.UltimoAcceso);
            if (esperado == PasoAcceso.AltaDobleFactor)
                BO_Bitacora.Log(TipoEventoBitacora.Modificacion, ModuloSeguridad,
                    $"{u.NombreUsuario} dio de alta el doble factor y recibió {codigosRecuperacion.Count} códigos de recuperación",
                    SeveridadBitacora.Info);
            if (canal == BO_DobleFactor.CanalAlta.Localhost || canal == BO_DobleFactor.CanalAlta.ClaveEmergencia)
            {
                var alteradas = diferencias.Any(d => d.Tabla == DAL_DobleFactor.TablaDobleFactor || d.Tabla == DAL_DobleFactor.TablaCodigos);
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, ModuloSeguridad,
                    $"Alta de doble factor del webmaster {u.NombreUsuario} " +
                    (canal == BO_DobleFactor.CanalAlta.Localhost ? "desde el servidor (localhost)" : "con la clave de emergencia") +
                    (alteradas ? ". Las tablas del doble factor estaban alteradas: revisar en Mantenimiento" : ""),
                    SeveridadBitacora.Critical);
            }
            if (deRecuperacion)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Auth",
                    $"{u.NombreUsuario} entró con un código de recuperación (quedan {dobleFactor.CodigosRecuperacionRestantes(u.Id)})",
                    SeveridadBitacora.Warning);
            BO_Bitacora.LogLoginOk(u.NombreUsuario, u.Id);
            BO_IntentoLogin.Registrar(u.NombreUsuario, u.Id, MotivoIntentoLogin.Exitoso);
            return ResultadoAcceso.Exitoso(u);
        }

        // Intentos fallidos que bloquean la cuenta: 3 por defecto (requisito de la
        // catedra); el webmaster lo puede cambiar entre 2 y 10 (RF-09).
        internal static int MaxIntentosFallidos => BO_Configuracion.IntentosBloqueo;

        // Con la integridad comprometida, a quien no es webmaster se le contesta "no
        // disponible" aunque la contrasena sea correcta. Si el login fallido siguiera
        // diciendo "usuario o contrasena invalidos", el cambio de mensaje delataria
        // cual clave era la correcta.
        private static ResultadoAcceso LoginFallido() =>
            IntegridadComprometida()
                ? ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_NO_DISPONIBLE"))
                : ResultadoAcceso.Fallido(Textos.T("ERR_LOGIN_FALLIDO", MaxIntentosFallidos));

        private static bool IntegridadComprometida()
        {
            // Sincronica, como en el login correcto: con el resultado cacheado los dos
            // caminos podian contestar distinto durante el refresco.
            try { return VerificadorIntegridad.VerificarSiVencida().Count > 0; }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException) { return false; }
        }

        private static bool DvhUsuarioCoincide(Usuario u) =>
            !string.IsNullOrEmpty(u.DVH) && string.Equals(u.DVH, VerificadorIntegridad.CalcularDVH(u), StringComparison.Ordinal);

        // El bloqueo no puede tumbar el login: si falla (timeout del lock de
        // integridad), el proximo intento llega por encima del limite y lo reintenta.
        private void IntentarBloquear(Usuario u)
        {
            // Solo si el contador sigue en el limite: un login correcto simultaneo lo
            // reseteo y no corresponde bloquear (doble envio del formulario).
            try { EscribirSobreFilaSana(u.Id, () => _dal.CambiarBloqueo(u.Id, true, MaxIntentosFallidos)); }
            catch (Exception ex) when (ex is SqlException || ex is IntegridadComprometidaException) { Trace.TraceError("[Login] no se pudo bloquear a " + u.NombreUsuario + ": " + ex.Message); }
        }

        // Cambia Bloqueado (integra el DVH) y sella la fila + DVV en una transaccion
        // serializada por tabla. Antes del cambio se relee la fila con el lock tomado
        // y se controla su DVH: sellar despues de escribir "aprobaria" cualquier
        // manipulacion hecha sobre esa fila entre la lectura del login y ahora.
        private bool CambiarBloqueo(int usuarioId, bool bloqueado) =>
            EscribirSobreFilaSana(usuarioId, () => _dal.CambiarBloqueo(usuarioId, bloqueado));

        private bool EscribirSobreFilaSana(int usuarioId, Func<bool> escritura)
        {
            return VerificadorIntegridad.EscribirProtegido(() =>
            {
                var actual = _dal.ObtenerPorId(usuarioId);
                if (actual == null || !DvhUsuarioCoincide(actual)) return false;
                if (!escritura()) return false;
                VerificadorIntegridad.SellarUsuario(usuarioId);
                return true;
            }, VerificadorIntegridad.TablaUsuario);
        }

        // Re-hash a PBKDF2 de una contrasena guardada con el SHA-256 legado (o con
        // menos iteraciones), en el primer login exitoso: es el unico momento en
        // que se tiene la contrasena en claro. PasswordHash integra el DVH, asi que
        // se sella la fila. Si falla no corta el ingreso: se reintenta en el proximo.
        private void ActualizarHashSiEsLegado(Usuario u, string password)
        {
            if (!Hashing.NecesitaRehash(u.PasswordHash)) return;
            try
            {
                var anterior = u.PasswordHash;
                var nuevo = Hashing.Calcular(password);
                if (!EscribirSobreFilaSana(u.Id, () => _dal.ActualizarPasswordHash(u.Id, anterior, nuevo))) return;
                u.PasswordHash = nuevo;
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Auth",
                    $"Contraseña de {u.NombreUsuario} re-hasheada a PBKDF2 (formato legado)",
                    SeveridadBitacora.Info);
            }
            catch (Exception ex) when (ex is SqlException || ex is IntegridadComprometidaException)
            {
                Trace.TraceWarning("[Login] no se pudo re-hashear la contrasena de " + u.NombreUsuario + ": " + ex.Message);
            }
        }

        // Tres intentos fallidos bloquean la cuenta y solo la desbloquea quien
        // administra usuarios. Pero el login es anonimo: cualquiera puede bloquear
        // a proposito al webmaster y a los administradores, y ahi no queda nadie
        // que desbloquee (ni que restaure si la integridad se rompe). Por eso el
        // bloqueo de las cuentas que administran (WEBMASTER / ABM_USUARIO) vence
        // solo; el del resto sigue necesitando a un administrador.
        // Es corto a proposito: alcanza para frenar la fuerza bruta (3 claves cada 2
        // minutos) y un bloqueo provocado deja afuera al administrador poco tiempo.
        internal const int MinutosBloqueoAdministrativo = 2;

        private static bool BloqueoAdministrativoVencido(Usuario u)
        {
            // Un bloqueo manual del webmaster no vence: es una decision de seguridad,
            // no la consecuencia de errar la clave (que es lo que cualquiera puede
            // provocar desde el login anonimo). Lo levanta solo el webmaster.
            if (u.BloqueoManual) return false;
            // El bloqueo es la ultima escritura sobre la fila (DAL_Usuario.CambiarBloqueo
            // sella FechaModificacion): los intentos posteriores ya no la tocan.
            var desde = u.FechaModificacion ?? u.FechaCreacion;
            if ((DateTime.Now - desde).TotalMinutes < MinutosBloqueoAdministrativo) return false;
            // Si es cuenta de administracion se mira con el arbol confiable (solo
            // filas con DVH en regla): un vinculo a ABM_USUARIO agregado por SQL no
            // tiene que servir para saltear el bloqueo.
            return VerificadorIntegridad.TienePatenteConfiable(u.Id, PatenteWebmaster)
                || VerificadorIntegridad.TienePatenteConfiable(u.Id, CodigoPatente.AbmUsuario);
        }

        // Cada usuario cambia su propia contrasena (antes solo podia hacerlo un
        // administrador desde el ABM). Pide la actual para que una sesion
        // abierta y desatendida no alcance para quedarse con la cuenta.
        // sesionActualId: la sesion desde la que se cambia (M-06), que sigue abierta;
        // las demas sesiones del usuario se cierran.
        public void CambiarPasswordPropia(int usuarioId, string passwordActual, string passwordNueva, int? sesionActualId = null)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null || !u.Activo) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            if (string.IsNullOrEmpty(passwordActual) || !Hashing.Verificar(passwordActual, u.PasswordHash))
            {
                BO_Bitacora.Log(TipoEventoBitacora.LoginFail, "Auth",
                    $"Cambio de contraseña rechazado para {u.NombreUsuario}: contraseña actual incorrecta",
                    SeveridadBitacora.Warning);
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_ACTUAL"));
            }
            ValidarPoliticaPassword(passwordNueva);
            if (Hashing.Verificar(passwordNueva, u.PasswordHash))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_IGUAL"));

            u.PasswordHash = Hashing.Calcular(passwordNueva);
            var eraObligatorio = u.DebeCambiarClave;
            u.DebeCambiarClave = false;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            GuardarProtegido(u);
            // Las demas sesiones abiertas de este usuario se cierran (ver SesionSeguridad).
            VersionSeguridad.Marcar();
            BO_SesionActiva.CerrarTodas(u.Id, MotivoCierreSesion.CambioClave, sesionActualId);
            BO_Bitacora.LogModificacion("Usuario", $"Usuario #{u.Id} {u.NombreUsuario} cambió su contraseña"
                + (eraObligatorio ? " (cambio obligatorio del primer ingreso)" : ""));
        }

        // A-01: los usuarios de demo (solo en Debug) pueden saltear el cambio obligatorio.
        // Cuenta como resuelto: no se vuelve a pedir. En Release no se puede nunca.
        public static bool PuedeSaltearCambioClave(string nombreUsuario) => DatosSemilla.EsUsuarioDemo(nombreUsuario);

        public void SaltearCambioClave(int usuarioId)
        {
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null || !u.Activo) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            if (Auditoria.UsuarioActual() != usuarioId || !PuedeSaltearCambioClave(u.NombreUsuario))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_SALTEAR_CAMBIO"));
            if (!u.DebeCambiarClave) return;
            u.DebeCambiarClave = false;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            GuardarProtegido(u);
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, "Usuario",
                $"Usuario #{u.Id} {u.NombreUsuario} salteó el cambio obligatorio de contraseña (usuario de demo, versión de desarrollo)",
                SeveridadBitacora.Warning);
        }

        // RF-07: contrasena nueva desde un link de recuperacion. La valida quien llama
        // (ValidarNuevaPorRecuperacion) antes de consumir el token; esto escribe dentro
        // de la UnidadDeTrabajo de quien llama, con el lock de Usuario ya tomado.
        // Vuelve a cero los intentos fallidos y levanta el bloqueo solo si fue
        // automatico: uno manual del webmaster sigue. Cambiar el hash cambia el sello
        // de la sesion: las sesiones abiertas del usuario se cierran (SesionSeguridad).
        internal static void ValidarNuevaPorRecuperacion(Usuario u, string passwordNueva)
        {
            ValidarPoliticaPassword(passwordNueva);
            if (Hashing.Verificar(passwordNueva, u.PasswordHash))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_IGUAL"));
        }

        internal bool GuardarPorRecuperacion(Usuario u, string passwordNueva)
        {
            u.PasswordHash = Hashing.Calcular(passwordNueva);
            u.DebeCambiarClave = false;   // la eligio el propio usuario
            u.IntentosFallidos = 0;
            var desbloquea = u.Bloqueado && !u.BloqueoManual;
            if (desbloquea) u.Bloqueado = false;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            GuardarProtegido(u, incluirAcceso: true);
            return desbloquea;
        }

        // Para las reglas de negocio que dependen de quien opera (aprobaciones).
        // Sin usuario identificado se DENIEGA. Antes devolvia true "para la semilla
        // y los procesos sin sesion": cualquier camino que llegara a la BO sin
        // sesion (un servicio, un hilo de fondo, un error de la GUI) aprobaba solo.
        // Hoy no hay llamadores legitimos sin sesion: la semilla (DatosSemilla)
        // cotiza sin clientes con aprobacion especial ni descuentos que la pidan, y
        // los procesos de fondo (BackupProgramado, verificacion de integridad) no
        // pasan por aca.
        internal static bool ActorTienePatente(string codigo)
        {
            var actorId = Auditoria.UsuarioActual();
            if (!actorId.HasValue) return false;
            var actor = new DAL_Usuario().ObtenerPorId(actorId.Value);
            return actor != null && actor.Activo && actor.TienePatente(codigo);
        }

        public void CerrarSesion()
        {
            var idUsuario = Auditoria.UsuarioActual();
            var nombre = ContextoUsuario.NombreUsuario;
            if (idUsuario.HasValue)
                BO_Bitacora.Log(TipoEventoBitacora.Logout, "Auth", "Logout de " + (nombre ?? "?"));
        }

        // El alta crea al usuario y le deja el arbol de seguridad armado en la
        // misma transaccion: un usuario sin componentes no puede hacer nada, asi
        // que no tiene sentido dejarlo a medio configurar si algo falla.
        public int Alta(string nombreUsuario, string email, string password, IEnumerable<int> componentesIds)
        {
            ExigirAbmUsuario();
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_REQUERIDO"));
            if (!RxNombreUsuario.IsMatch(nombreUsuario)) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_FORMATO"));
            ValidarEmail(email);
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
                PasswordHash = Hashing.Calcular(password),
                // A-01: la eligio el administrador, el usuario la cambia al entrar.
                DebeCambiarClave = true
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
            u.DebeCambiarClave = true;
            u.Bloqueado = false;
            u.IntentosFallidos = 0;
            u.Activo = true;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);

            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaUsuario, VerificadorIntegridad.TablaUsuarioComponente);
                _dal.Reactivar(u.Id);
                _dal.Actualizar(u, incluirAcceso: true);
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
                $"Reactivación Usuario #{u.Id} {u.NombreUsuario} ({email}) con [{DescribirComponentes(componentes)}]");
            return u.Id;
        }

        // La edicion es una sola operacion: datos, contrasena (opcional) y arbol
        // de seguridad viajan juntos. Partida en tres llamadas, un rechazo tardio
        // -como el del ultimo administrador- dejaba el usuario a medio actualizar.
        public void Modificar(int usuarioId, string email, string passwordNueva, IEnumerable<int> componentesIds,
            string versionLeida = null)
        {
            ExigirAbmUsuario();
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            Concurrencia.Exigir(u, versionLeida);
            ValidarQuePuedeGestionar(u);

            ValidarEmail(email);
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
                // Se relee con el lock tomado (otro administrador pudo editar el mismo
                // usuario). Bloqueado/IntentosFallidos no se escriben: son del login.
                var actual = _dal.ObtenerPorId(usuarioId) ?? throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
                // Tambien la version, con el lock tomado: dos guardados casi
                // simultaneos pasaban los dos el control de arriba.
                Concurrencia.Exigir(actual, versionLeida);
                actual.Email = u.Email;
                // Sin contrasena nueva no se toca: el hash leido antes del lock podria
                // pisar un cambio de contrasena hecho en paralelo.
                if (cambiaPassword) actual.PasswordHash = u.PasswordHash;
                // A-01: una contrasena puesta por otro se cambia en el proximo ingreso. La
                // propia, cambiada desde el ABM, no.
                if (cambiaPassword) actual.DebeCambiarClave = usuarioId != Auditoria.UsuarioActual();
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

            // Siempre: un cambio de contrasena tambien cierra las sesiones abiertas.
            VersionSeguridad.Marcar();
            if (cambiaPassword) BO_SesionActiva.CerrarTodas(usuarioId, MotivoCierreSesion.CambioClave);

            BO_Bitacora.LogModificacion("Usuario",
                $"Modificación Usuario #{usuarioId} {u.NombreUsuario} ({email})"
                + (cambiaPassword ? " + cambio de contraseña" : "")
                + $" con [{DescribirComponentes(componentes)}]");
        }

        public void Desbloquear(int usuarioId)
        {
            ExigirAbmUsuario();
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null) return;
            // Desbloquear no pide ser webmaster aunque el bloqueado lo sea: no
            // cambia su contrasena ni sus permisos, solo le devuelve el acceso que
            // un tercero le quito errando la clave tres veces.
            // Un bloqueo MANUAL del webmaster es otra cosa: una medida de seguridad.
            // Si quien administra usuarios pudiera levantarlo, la separacion de
            // funciones admin / webmaster no serviria. Lo levanta el webmaster desde
            // SeguridadUsuarios.aspx.
            if (u.BloqueoManual) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_BLOQUEO_MANUAL"));
            u.Bloqueado = false;
            u.IntentosFallidos = 0;
            Auditoria.AsignarModificacion(u);
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            GuardarProtegido(u, incluirAcceso: true);
            BO_Bitacora.LogModificacion("Usuario", $"Desbloqueo de Usuario #{usuarioId} {u.NombreUsuario}");
        }

        // La pagina ya lo controla; la BO lo repite (defensa en profundidad).
        private static void ExigirAbmUsuario() => ExigirPatente(CodigoPatente.AbmUsuario);

        internal static void ExigirPatente(string codigo)
        {
            if (!ActorTienePatente(codigo)) throw new ExcepcionNegocio(Textos.T("ERR_SIN_PERMISO"));
        }

        // ---- Bloqueo y desbloqueo manual (RF-01) ----
        // Es una accion de seguridad, no de gestion de usuarios: la hace el webmaster
        // con BLOQUEAR_USUARIO. ABM_USUARIO no alcanza (y el webmaster no tiene
        // ABM_USUARIO): separacion de funciones.
        public const string PatenteBloquearUsuario = CodigoPatente.BloquearUsuario;
        public const int MaxLargoMotivoBloqueo = 200;

        public List<Usuario> ListarParaSeguridad()
        {
            ExigirPatente(PatenteBloquearUsuario);
            return _dal.Listar(cargarComponentes: true);
        }

        public void BloquearManual(int usuarioId, string motivo)
        {
            ExigirPatente(PatenteBloquearUsuario);
            var motivoValido = ValidarMotivoBloqueo(motivo);
            var actorId = Auditoria.UsuarioActual();
            if (actorId == usuarioId) throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_BLOQUEO_PROPIO"));

            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null || !u.Activo) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            if (u.BloqueoManual) throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_YA_BLOQUEADO"));

            // La regla del ultimo webmaster se controla con el lock de Usuario tomado:
            // dos webmasters que se bloquean entre si al mismo tiempo no pasan los dos.
            var hecho = EscribirSobreFilaSana(usuarioId, () =>
            {
                ValidarQueNoSeaElUltimoWebmasterActivo(usuarioId);
                return _dal.CambiarBloqueoManual(usuarioId, true, actorId);
            });
            if (!hecho) throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_BLOQUEO_NO_APLICADO"));

            // Cierra las sesiones abiertas del bloqueado en su proximo pedido (ver
            // SesionSeguridad.UsuarioVigente) y las marca cerradas en SesionActiva (M-06).
            VersionSeguridad.Marcar();
            var cerradas = BO_SesionActiva.CerrarTodas(usuarioId, MotivoCierreSesion.Bloqueo);
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, ModuloSeguridad,
                $"Bloqueo manual de Usuario #{u.Id} {u.NombreUsuario} por {NombreActor()}. Motivo: {motivoValido}. Sesiones cerradas: {cerradas}",
                SeveridadBitacora.Warning);
        }

        public void DesbloquearManual(int usuarioId)
        {
            ExigirPatente(PatenteBloquearUsuario);
            var u = _dal.ObtenerPorId(usuarioId);
            if (u == null || !u.Activo) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            if (!u.Bloqueado) throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_NO_BLOQUEADO"));

            var actorId = Auditoria.UsuarioActual();
            if (!EscribirSobreFilaSana(usuarioId, () => _dal.CambiarBloqueoManual(usuarioId, false, actorId)))
                throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_BLOQUEO_NO_APLICADO"));

            VersionSeguridad.Marcar();
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, ModuloSeguridad,
                $"Desbloqueo de Usuario #{u.Id} {u.NombreUsuario} por {NombreActor()}" +
                (u.BloqueoManual ? " (bloqueo manual)" : " (bloqueo por intentos fallidos)") +
                ". Intentos fallidos reiniciados.",
                SeveridadBitacora.Warning);
        }

        internal const string ModuloSeguridad = "Seguridad";

        private static string NombreActor() => ContextoUsuario.NombreUsuario ?? ("#" + Auditoria.UsuarioActual());

        // Obligatorio, sin caracteres de control y hasta MaxLargoMotivoBloqueo. La GUI
        // valida lo mismo; esto es lo que vale.
        internal static string ValidarMotivoBloqueo(string motivo)
        {
            var limpio = (motivo ?? "").Trim();
            if (limpio.Length == 0) throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_MOTIVO_REQUERIDO"));
            if (limpio.Length > MaxLargoMotivoBloqueo || ValidacionTexto.TieneCaracteresInvalidos(limpio, true))
                throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_MOTIVO_LARGO", MaxLargoMotivoBloqueo));
            return limpio;
        }

        // No se puede bloquear al ultimo usuario activo y no bloqueado con WEBMASTER:
        // nadie podria restaurar, recalcular ni desbloquearlo.
        private void ValidarQueNoSeaElUltimoWebmasterActivo(int usuarioId)
        {
            var objetivo = _dal.ObtenerPorId(usuarioId);
            if (objetivo == null || !objetivo.TienePatente(PatenteWebmaster) || objetivo.Bloqueado) return;
            var otros = _dal.Listar(cargarComponentes: true)
                            .Any(o => o.Id != usuarioId && o.Activo && !o.Bloqueado && o.TienePatente(PatenteWebmaster));
            if (!otros) throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_ULTIMO_WEBMASTER"));
        }

        public void Baja(int id)
        {
            ExigirAbmUsuario();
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
            BO_SesionActiva.CerrarTodas(id, MotivoCierreSesion.Baja);
            BO_Bitacora.LogBaja("Usuario", $"Baja Usuario #{id} {u.NombreUsuario}");
        }

        // Guarda la fila del usuario (cambio que afecta el DVH) con su DVH y el DVV en
        // una transaccion serializada por tabla (VerificadorIntegridad.EscribirProtegido).
        // El DVH se recalcula sobre lo guardado: u se leyo antes de tomar el lock.
        private void GuardarProtegido(Usuario u, bool incluirAcceso = false)
        {
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                _dal.Actualizar(u, incluirAcceso);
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

            foreach (var patenteCritica in new[] { CodigoPatente.AbmUsuario, PatenteWebmaster })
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
        internal const string PatenteWebmaster = CodigoPatente.Webmaster;

        // Sin usuario identificado se deniega (mismo criterio que ActorTienePatente).
        // Lo usan el ABM de usuarios y de familias, que siempre corren con sesion;
        // la semilla escribe el arbol de seguridad directo por la DAL.
        internal static bool ActorEsWebmaster() => ActorTienePatente(PatenteWebmaster);

        // Para las operaciones que solo hace el webmaster y que sirven para salir
        // de una integridad comprometida (restaurar, recalcular) o que la afectan
        // (backup manual, intervalo del backup): WEBMASTER se calcula solo con la
        // fila del usuario, los vinculos y los componentes cuyo DVH coincide (ver
        // VerificadorIntegridad.TienePatenteConfiable). Asi un vinculo agregado
        // por SQL no habilita a "aceptar" su propio ascenso. Sin sesion, false.
        internal static bool ActorEsWebmasterConfiable()
        {
            var actorId = Auditoria.UsuarioActual();
            return actorId.HasValue && VerificadorIntegridad.TienePatenteConfiable(actorId.Value, PatenteWebmaster);
        }

        // Lo mismo para la GUI (pantalla de mantenimiento): decide si se muestran
        // las acciones de webmaster sin confiar en el arbol cacheado en la sesion.
        public static bool EsWebmasterConfiable(int usuarioId) =>
            VerificadorIntegridad.TienePatenteConfiable(usuarioId, PatenteWebmaster);

        // Rechazo comun de las operaciones de webmaster en la BO (defensa en
        // profundidad: la GUI ya lo controla, pero la BO no depende de eso).
        internal static void ExigirWebmasterConfiable(string operacion)
        {
            if (ActorEsWebmasterConfiable()) return;
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Auth",
                $"Operación de webmaster rechazada ({operacion}): el usuario no tiene WEBMASTER verificado",
                SeveridadBitacora.Warning);
            throw new ExcepcionNegocio(Textos.T("ERR_SOLO_WEBMASTER"));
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

        private static readonly System.Text.RegularExpressions.Regex RxNombreUsuario =
            new System.Text.RegularExpressions.Regex(@"^(?=.*[A-Za-z0-9])[A-Za-z0-9._-]{3,50}\z");
        private static readonly System.Text.RegularExpressions.Regex RxEmail =
            new System.Text.RegularExpressions.Regex(@"^(?!.*\.\.)[A-Za-z0-9._%+-]{1,64}@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$");

        // El email es opcional; si viene, con formato y hasta 150 caracteres.
        private static void ValidarEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return;
            if (email.Length > 150 || !RxEmail.IsMatch(email.Trim()))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_EMAIL"));
        }

        internal static void ValidarPoliticaPassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_LARGO"));
            // Sin tope se aceptaban 100.000 caracteres; los de control (NUL) contaban
            // como "caracter especial".
            if (password.Length > 128 || ValidacionTexto.TieneCaracteresInvalidos(password, false))
                throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_CONTRASENA_MAX"));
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
