using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public static class DatosSemilla
    {
        public static void Inicializar()
        {
            // Antes que nada que lea Usuario: el SELECT de la DAL ya pide la columna.
            AsegurarColumnaCambioClave("Migracion");
            MigrarBaseExistente();
            AsegurarCotizacionUnicaPorPoliza();
            // Despues de AsegurarTabla (la marca vive en Configuracion) y antes de
            // sembrar polizas: en una base nueva las tablas estan vacias, se marca el
            // formato actual y la semilla ya sella con el. Global.asax verifica
            // recien despues de Inicializar, asi que no ve el formato viejo.
            MigrarFormatoDvhPoliza("Migracion");
            AsegurarChecksPoliza("Migracion");
            SincronizarEstadoPago("Migracion");
            SembrarAutenticacion();
            SembrarCatalogo();
            SembrarTransacciones();
            SembrarIdiomas();
            SembrarChatbot();
        }

        // -------- Migracion de una base existente (script 006) --------
        // Corre antes de sembrar para que lo que se siembre ya caiga sobre el esquema
        // nuevo. En una base creada con el DDL consolidado no hay nada pendiente.
        private static void MigrarBaseExistente()
        {
            var migracion = new DAL_MigracionCifrado();

            // Primero todo lo que escribe y despues la bitacora: escribir en la
            // bitacora sella EventoBitacora, y si eso pasara antes del baseline
            // pisaria su marca 'PENDIENTE' y las filas viejas quedarian sin DVH.
            // El baseline va primero: solo se hace con la migracion 006 en curso, y los
            // pasos siguientes son los que la dan por terminada.
            migracion.AmpliarColumnaDvv();
            // Tabla de parametros, sellada (011). Antes que todo lo que la recorre como
            // tabla sellada y que cualquier escritura en ella.
            var configuracion = new DAL_Configuracion().AsegurarTabla();
            var selladas = migracion.SellarTablasPendientes();
            var clientes = migracion.MigrarClientesLegados();
            var indiceDni = migracion.CompletarDniHash();
            var encadenadas = migracion.ConvertirDvvEncadenado();
            // Antes de sembrar datos y de escribir en la bitacora: las escrituras no crean
            // un DVV que falta.
            var conDvvInicial = new DAL_DigitoVerificador().SembrarDvvTablasVacias();

            RegistrarConfiguracionAsegurada(configuracion, "Migracion");
            if (clientes > 0)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    $"Migracion de cifrado: {clientes} clientes re-cifrados con la clave de SQL Server",
                    SeveridadBitacora.Warning);
            if (encadenadas.Count > 0)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "DVV encadenado en: " + string.Join(", ", encadenadas),
                    SeveridadBitacora.Info);
            if (conDvvInicial.Count > 0)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "DVV inicial de tablas sin filas: " + string.Join(", ", conDvvInicial),
                    SeveridadBitacora.Info);
            if (indiceDni)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "Migracion del DNI: DniHash calculado e indice UNIQUE creado",
                    SeveridadBitacora.Warning);
            if (selladas.Count > 0)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "Baseline inicial de DVH/DVV en: " + string.Join(", ", selladas),
                    SeveridadBitacora.Warning);
        }

        // La tabla Configuracion recien creada o sellada (base o backup anterior al 011)
        // queda en la bitacora. Inconsistente no se registra aca: lo informa la verificacion.
        internal static void RegistrarConfiguracionAsegurada(DAL_Configuracion.ResultadoAsegurar resultado, string origen)
        {
            if (resultado == DAL_Configuracion.ResultadoAsegurar.Creada)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    origen + ": tabla Configuracion creada con DVH y DVV inicial", SeveridadBitacora.Info);
            else if (resultado == DAL_Configuracion.ResultadoAsegurar.Sellada)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    origen + ": tabla Configuracion sin DVH (anterior al script 011); se sellaron sus filas", SeveridadBitacora.Warning);
        }

        // -------- Migracion: indice unico Poliza(CotizacionId) --------
        // Una base creada antes del indice lo recibe al arrancar. Si ya hay
        // cotizaciones emitidas dos veces (el doble clic que esto corrige) no se puede
        // crear: se avisa en la bitacora y el arranque sigue. BO_Poliza.Emitir ya
        // impide duplicados nuevos aunque el indice falte; el indice es el respaldo.
        private static void AsegurarCotizacionUnicaPorPoliza()
        {
            try
            {
                var resultado = new DAL_Poliza().AsegurarIndiceCotizacionUnica();
                if (resultado == 0)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        "Migracion: indice unico " + DAL_Poliza.IndiceCotizacionUnica + " creado (una poliza por cotizacion)",
                        SeveridadBitacora.Info);
                else if (resultado > 0)
                {
                    var mensaje = $"Migracion: no se creo el indice unico {DAL_Poliza.IndiceCotizacionUnica}: " +
                                  $"{resultado} cotizaciones tienen mas de una poliza activa. Dar de baja (Activo = 0) la poliza sobrante de cada una, recalcular el digito verificador desde Mantenimiento (el cambio hecho por SQL aparece como modificacion externa) y reiniciar.";
                    System.Diagnostics.Trace.TraceWarning("[DatosSemilla] " + mensaje);
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad", mensaje, SeveridadBitacora.Warning);
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Trace.TraceWarning("[DatosSemilla.AsegurarCotizacionUnicaPorPoliza] " + ex.Message);
            }
        }

        // -------- Migracion: formato 2 del DVH de Poliza / PolizaVersion --------
        // Ver VerificadorIntegridad.MigrarFormatoDvhPoliza. La usa tambien el restore
        // (un .bak anterior trae el formato viejo). Un error de SQL no corta el
        // arranque: la marca no se guarda y se reintenta en el proximo.
        internal static void MigrarFormatoDvhPoliza(string origen)
        {
            try
            {
                var resultado = VerificadorIntegridad.MigrarFormatoDvhPoliza(out var problemas);
                if (resultado == ResultadoMigracionDvh.Migrada)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        origen + ": DVH de Poliza y PolizaVersion re-sellado con el formato " +
                        VerificadorIntegridad.FormatoDvhPolizaActual + " (fechas y motivos incluidos)",
                        SeveridadBitacora.Info);
                else if (resultado == ResultadoMigracionDvh.Rechazada)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        origen + ": no se migro el formato del DVH de Poliza/PolizaVersion porque los datos no " +
                        "coinciden con su DVH anterior (" + string.Join("; ", problemas.Take(20)) +
                        (problemas.Count > 20 ? "; ..." : "") + "). Revisar y, si son correctos, recalcular desde Mantenimiento.",
                        SeveridadBitacora.Critical);
            }
            // Cualquier error (no solo de SQL): la migracion no puede cortar el resto del
            // arranque ni del restore; la verificacion posterior decide igual.
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[DatosSemilla.MigrarFormatoDvhPoliza] " + ex.Message);
            }
        }

        // -------- Migracion: Usuario.DebeCambiarClave (A-01, script 018) --------
        // Como los CHECKs: la crea si falta, tambien despues de un restore.
        internal static void AsegurarColumnaCambioClave(string origen)
        {
            try
            {
                if (new DAL_Usuario().AsegurarColumnaCambioClave())
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        origen + ": columna Usuario.DebeCambiarClave creada (cambio de contraseña obligatorio)", SeveridadBitacora.Info);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[DatosSemilla.AsegurarColumnaCambioClave] " + ex.Message);
            }
        }

        // -------- Migracion: CHECKs de Poliza y Cotizacion (A-08, script 017) --------
        // Como el indice unico de Poliza: los crea si faltan, tambien despues de un restore.
        internal static void AsegurarChecksPoliza(string origen)
        {
            try
            {
                var creados = new DAL_Poliza().AsegurarChecks(out var rechazados);
                if (creados.Count > 0)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        $"{origen}: restricciones creadas en Poliza y Cotizacion: {string.Join(", ", creados)}", SeveridadBitacora.Info);
                if (rechazados.Count > 0)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        $"{origen}: no se crearon {string.Join(", ", rechazados)} porque hay filas que no las cumplen. " +
                        "Revisarlas con el script 017, que las lista, y reiniciar.", SeveridadBitacora.Warning);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[DatosSemilla.AsegurarChecksPoliza] " + ex.Message);
            }
        }

        // -------- Migracion: Poliza.EstadoPago segun las cuotas (A-19) --------
        // Ver BO_Cuota.SincronizarEstadoPago. Tambien despues de un restore (un .bak
        // anterior trae EstadoPago sin sincronizar). Como la migracion del DVH, un error
        // no corta el arranque: la marca no se guarda y se reintenta en el proximo.
        internal static void SincronizarEstadoPago(string origen)
        {
            try
            {
                var cambiadas = new BO_Cuota().SincronizarEstadoPago(out var alteradas);
                if (cambiadas > 0)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Cuotas",
                        $"{origen}: estado de pago actualizado segun las cuotas en {cambiadas} pólizas", SeveridadBitacora.Info);
                if (alteradas.Count > 0)
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        $"{origen}: no se actualizo el estado de pago de las pólizas #{string.Join(", #", alteradas)} porque no coinciden con su DVH",
                        SeveridadBitacora.Warning);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[DatosSemilla.SincronizarEstadoPago] " + ex.Message);
            }
        }

        // -------- Auth: patentes + familias + usuarios --------
        // -------- Usuarios iniciales (A-01) --------
        // En Debug, los cinco usuarios de demo con contrasenas conocidas (el repositorio
        // es publico). En Release, solo webmaster y admin, con la contrasena de la variable
        // INSURMASTER_CLAVE_INICIAL; sin la variable, o si no cumple la politica, no se
        // crea ninguno y queda avisado (se crean en el proximo arranque que la tenga).
        // Todos nacen con DebeCambiarClave: la cambian en el primer ingreso. Los de demo
        // lo pueden saltear, y solo en Debug (BO_Usuario.SaltearCambioClave).
        public const string VariableClaveInicial = "INSURMASTER_CLAVE_INICIAL";

        internal static readonly string[] UsuariosDemo = { "webmaster", "admin", "supervisor", "operador", "operador2" };

        internal sealed class UsuarioInicial
        {
            public string Nombre, Email, Clave, Familia;
        }

#if DEBUG
        internal const bool EsVersionDemo = true;
#else
        internal const bool EsVersionDemo = false;
#endif

        internal static List<UsuarioInicial> UsuariosIniciales(bool demo, string claveInicial, out string aviso)
        {
            aviso = null;
            UsuarioInicial U(string nombre, string clave, string familia) =>
                new UsuarioInicial { Nombre = nombre, Email = nombre + "@cotizador.com", Clave = clave, Familia = familia };
#if DEBUG
            // Solo se compilan en Debug: el binario de Release no tiene estas contrasenas.
            if (demo)
                return new List<UsuarioInicial>
                {
                    U("webmaster",  "Webmaster123!",  "Webmaster"),
                    U("admin",      "Admin123!",      "Administrador"),
                    U("supervisor", "Supervisor123!", "Supervisor"),
                    U("operador",   "Operador123!",   "Operador"),
                    U("operador2",  "Operador123!",   "Operador")
                };
#endif
            if (string.IsNullOrEmpty(claveInicial))
            {
                aviso = "no se crearon los usuarios iniciales: falta la variable de entorno " + VariableClaveInicial +
                        ". Definirla en el servidor y reiniciar la aplicación.";
                return new List<UsuarioInicial>();
            }
            try { BO_Usuario.ValidarPoliticaPassword(claveInicial); }
            catch (ExcepcionNegocio)
            {
                aviso = "no se crearon los usuarios iniciales: la contraseña de " + VariableClaveInicial +
                        " no cumple la política (8 a 128 caracteres, con mayúscula, minúscula, número y símbolo).";
                return new List<UsuarioInicial>();
            }
            return new List<UsuarioInicial> { U("webmaster", claveInicial, "Webmaster"), U("admin", claveInicial, "Administrador") };
        }

        internal static bool EsUsuarioDemo(string nombreUsuario) =>
            EsVersionDemo && UsuariosDemo.Contains(nombreUsuario ?? "", StringComparer.OrdinalIgnoreCase);

        private static void SembrarAutenticacion()
        {
            if (new DAL_Usuario().Listar(incluirInactivos: true).Any()) return;
            SembrarUsuariosIniciales(EsVersionDemo, Environment.GetEnvironmentVariable(VariableClaveInicial));
        }

        // Devuelve cuantos usuarios creo.
        internal static int SembrarUsuariosIniciales(bool demo, string claveInicial)
        {
            var dalUsuario = new DAL_Usuario();
            var dalPatente = new DAL_Patente();
            // Las familias de una corrida anterior sin usuarios (Release sin la variable)
            // se reutilizan: crearlas de nuevo duplicaria las patentes.
            var familias = dalPatente.ListarFamilias(incluirInactivos: true).Where(f => f.EsSistema).ToList();
            if (familias.Count == 0) familias = SembrarPatentesYFamilias(dalPatente);

            var usuarios = UsuariosIniciales(demo, claveInicial, out var aviso);
            if (aviso != null)
            {
                System.Diagnostics.Trace.TraceWarning("[DatosSemilla] " + aviso);
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Seguridad", "Semilla: " + aviso, SeveridadBitacora.Warning);
            }
            foreach (var u in usuarios)
                SembrarUsuario(dalUsuario, u.Nombre, u.Email, u.Clave, familias.First(f => f.Nombre == u.Familia).Id);

            VerificadorIntegridad.RecalcularDVVUsuario();
            VerificadorIntegridad.RecalcularDVVSeguridad();
            return usuarios.Count;
        }

        private static List<Familia> SembrarPatentesYFamilias(DAL_Patente dalPatente)
        {

            var patentes = new[]
            {
                new Patente(CodigoPatente.AbmCliente,    "Administracion de Clientes"),
                new Patente(CodigoPatente.AbmVehiculo,   "Administracion de Vehiculos"),
                new Patente(CodigoPatente.Cotizar,       "Realizar Cotizaciones"),
                new Patente(CodigoPatente.EmitirPoliza,  "Emitir Polizas"),
                new Patente(CodigoPatente.EndosarPoliza, "Realizar Endosos"),
                new Patente(CodigoPatente.AbmCobertura,  "Administracion de Tipos de Cobertura"),
                new Patente(CodigoPatente.AbmFactor,     "Administracion de Factores de Riesgo"),
                new Patente(CodigoPatente.AbmProducto,   "Administracion de Productos"),
                new Patente(CodigoPatente.AbmDescuento,  "Administracion de Descuentos"),
                new Patente(CodigoPatente.AbmUsuario,    "Administracion de Usuarios"),
                new Patente(CodigoPatente.AbmFamilia,    "Administracion de Familias"),
                new Patente(CodigoPatente.AbmPatente,    "Administracion de Patentes"),
                new Patente(CodigoPatente.AbmIdioma,     "Administracion de Idiomas"),
                new Patente(CodigoPatente.VerBitacora,   "Ver Bitacora del sistema"),
                new Patente(CodigoPatente.Webmaster,     "Acceso de emergencia con bypass de DV")
            };
            foreach (var p in patentes)
            {
                p.EsSistema = true;
                Auditoria.AsignarCreacion(p);
                dalPatente.AltaPatente(p);
                // El DVH se calcula despues del INSERT para que incluya el Id real.
                dalPatente.ActualizarDVH(p.Id, VerificadorIntegridad.CalcularDVH(p));
            }

            var operador = SembrarFamilia(dalPatente, "Operador", patentes,
                CodigoPatente.AbmCliente, CodigoPatente.AbmVehiculo, CodigoPatente.Cotizar, CodigoPatente.EmitirPoliza);

            var supervisor = SembrarFamilia(dalPatente, "Supervisor", patentes,
                CodigoPatente.AbmCliente, CodigoPatente.AbmVehiculo, CodigoPatente.Cotizar, CodigoPatente.EmitirPoliza,
                CodigoPatente.EndosarPoliza);

            var admin = SembrarFamilia(dalPatente, "Administrador", patentes,
                patentes.Where(x => x.Codigo != CodigoPatente.Webmaster).Select(x => x.Codigo).ToArray());

            // Webmaster: solo gestion de backups y sistema (bitacora, mantenimiento,
            // restore, bypass de DV). No toca nada del negocio ni administra usuarios.
            var webmaster = SembrarFamilia(dalPatente, "Webmaster", patentes,
                CodigoPatente.Webmaster, CodigoPatente.VerBitacora);

            return new List<Familia> { operador, supervisor, admin, webmaster };
        }

        private static Familia SembrarFamilia(DAL_Patente dalPatente, string nombre,
                                              Patente[] patentes, params string[] codigos)
        {
            var familia = new Familia(nombre) { EsSistema = true };
            Auditoria.AsignarCreacion(familia);
            dalPatente.AltaFamilia(familia);
            dalPatente.ActualizarDVH(familia.Id, VerificadorIntegridad.CalcularDVH(familia));

            foreach (var p in patentes.Where(x => codigos.Contains(x.Codigo)))
            {
                var vinculo = new FamiliaHijo { FamiliaId = familia.Id, HijoId = p.Id };
                dalPatente.AgregarHijoAFamilia(familia.Id, p.Id, VerificadorIntegridad.CalcularDVH(vinculo));
            }
            return familia;
        }

        private static void SembrarUsuario(DAL_Usuario dalUsuario,
                                        string nombreUsuario, string email,
                                        string password, int familiaId)
        {
            var u = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Email = email,
                PasswordHash = Hashing.Calcular(password),
                Bloqueado = false,
                IntentosFallidos = 0,
                DebeCambiarClave = true
            };
            Auditoria.AsignarCreacion(u);
            dalUsuario.Alta(u);

            var vinculo = new UsuarioComponente { UsuarioId = u.Id, ComponenteId = familiaId };
            dalUsuario.AsignarComponente(u.Id, familiaId, VerificadorIntegridad.CalcularDVH(vinculo));

            // DVH lo calculamos despues del INSERT para que incluya el Id real.
            u.DVH = VerificadorIntegridad.CalcularDVH(u);
            dalUsuario.ActualizarDVH(u.Id, u.DVH);
        }

        // -------- Multiidioma: idiomas de fabrica, traducciones y patente --------
        // A diferencia del resto, corre en CADA arranque: la guarda es por clave.
        // Asi, cuando una pantalla nueva agrega claves a TraduccionesSemilla,
        // aparecen solas en la base sin pisar lo que el ABM ya haya editado.
        private static void SembrarIdiomas()
        {
            var dalIdioma = new DAL_Idioma();
            var dalTraduccion = new DAL_Traduccion();
            var existentes = dalIdioma.Listar(incluirInactivos: true);
            var actualizados = 0;

            foreach (var semilla in TraduccionesSemilla.Idiomas)
            {
                var idioma = existentes.FirstOrDefault(i => i.Codigo == semilla.Codigo);
                if (idioma == null)
                {
                    idioma = new Idioma(semilla.Codigo, semilla.Nombre)
                    {
                        // El defecto de fabrica solo se aplica si nadie eligio otro desde el ABM.
                        EsDefecto = semilla.EsDefecto && !existentes.Any(i => i.EsDefecto)
                    };
                    Auditoria.AsignarCreacion(idioma);
                    dalIdioma.Alta(idioma);
                    existentes.Add(idioma);
                }

                var claves = dalTraduccion.ListarClaves(idioma.Id);
                var faltantes = TraduccionesSemilla.Entradas
                    .Where(e => !claves.Contains(e.Clave))
                    .Select(e => new Traduccion(idioma.Id, e.Clave, e.Texto(semilla.Codigo), e.Modulo))
                    .ToList();
                if (faltantes.Count > 0) dalTraduccion.AltaVarias(faltantes);
                actualizados += ActualizarTextosDeFabrica(dalTraduccion, idioma.Id, semilla.Codigo);
            }

            if (actualizados > 0)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Traduccion",
                    $"Semilla: {actualizados} textos de fabrica actualizados (tenian el texto anterior)",
                    SeveridadBitacora.Info);

            BO_Idioma.InvalidarCache();
            SembrarPatentesNuevas();
        }

        // Reemplaza los textos que siguen con un texto de fabrica anterior
        // (TraduccionesSemilla.TextosAnteriores) por el actual. Cada cambio pasa por
        // DAL_Traduccion.Modificar, que sella la fila y el DVV en la misma transaccion.
        private static int ActualizarTextosDeFabrica(DAL_Traduccion dal, int idiomaId, string codigoIdioma)
        {
            var anteriores = TraduccionesSemilla.TextosAnteriores.Where(a => a.CodigoIdioma == codigoIdioma).ToList();
            if (anteriores.Count == 0) return 0;
            var actuales = dal.ListarPorIdioma(idiomaId).ToDictionary(t => t.Clave);
            var cambios = 0;
            foreach (var anterior in anteriores)
            {
                var nuevo = TraduccionesSemilla.TextoDeFabrica(anterior.Clave, codigoIdioma);
                if (nuevo == null || !actuales.TryGetValue(anterior.Clave, out var fila)
                    || fila.Texto != anterior.Texto || fila.Texto == nuevo) continue;
                fila.Texto = nuevo;
                fila.FechaModificacion = DateTime.Now;
                fila.ModificadoPor = null;
                dal.Modificar(fila);
                cambios++;
            }
            return cambios;
        }

        // Patentes que se agregaron despues de la semilla original, con la familia de
        // fabrica que las recibe. Una base nueva y una existente terminan igual: la
        // patente se crea al final (despues de las familias) y se cuelga de su familia.
        // El script 009 hace lo mismo por SQL; lo que ya existe no se toca.
        // BLOQUEAR_USUARIO va al Webmaster y NO al Administrador (separacion de
        // funciones: bloquear es una accion de seguridad, no de gestion de usuarios).
        internal static readonly string[,] PatentesNuevas =
        {
            { CodigoPatente.AbmIdioma,            "Administracion de Idiomas",             "Administrador" },
            { CodigoPatente.BloquearUsuario,      "Bloqueo y desbloqueo de usuarios",      "Webmaster" },
            { CodigoPatente.AbmChatbot,           "Administracion del asistente de ayuda", "Administrador" },
            { CodigoPatente.GestionarIncidencias, "Gestion de incidencias",                "Webmaster" },
            { CodigoPatente.VerReportes,          "Ver reportes de gestion",               "Administrador,Supervisor" },
            { CodigoPatente.DenunciarSiniestro,   "Denuncia de siniestros",                "Administrador,Supervisor,Operador" },
            { CodigoPatente.ResolverSiniestro,    "Resolucion de siniestros",              "Administrador,Supervisor" },
            { CodigoPatente.RegistrarPago,        "Registro de pagos de cuotas",           "Administrador,Supervisor,Operador" },
        };


        // -------- Asistente de ayuda (RF-04) --------
        // Respuestas de fabrica: codigo (arma las claves CHATBOT_P_/CHATBOT_R_ de
        // TraduccionesSemilla), palabras clave en los dos idiomas y la patente que hace
        // falta para verla (null: cualquier usuario). Al iniciar se agregan las que falten;
        // despues las administra el ABM (ChatbotRespuestas.aspx), que no borra filas.
        // docs/asistente-preguntas.md las lista: una prueba controla que coincidan.
        internal static readonly string[,] RespuestasChatbot =
        {
            { "SALUDO",            "hola, ayuda, asistente, responder, preguntar, hello, help, assistant, answer", null },
            { "EMITIR_POLIZA",     "emitir, emision, emito, poliza, issue, policy",                                 CodigoPatente.EmitirPoliza },
            { "COTIZAR",           "cotizar, cotizacion, presupuesto, prima, quote, premium",                       CodigoPatente.Cotizar },
            { "ENDOSO",            "endoso, endosar, cobertura, poliza, endorsement, endorse, coverage, policy",    CodigoPatente.EndosarPoliza },
            { "CANCELAR_POLIZA",   "cancelar, cancelacion, anular, poliza, cancel, cancellation, policy",          CodigoPatente.EndosarPoliza },
            { "RENOVAR",           "renovar, renovacion, renuevo, poliza, renew, renewal, policy",                  CodigoPatente.EndosarPoliza },
            { "SUSPENDER",         "suspender, suspension, reactivar, poliza, suspend, reactivate, policy",        CodigoPatente.EndosarPoliza },
            { "PDF_POLIZA",        "pdf, descargar, imprimir, poliza, download, print, policy",                     CodigoPatente.EmitirPoliza },
            { "CLIENTE_ALTA",      "cliente, clientes, customer, customers",                                        CodigoPatente.AbmCliente },
            { "CLIENTE_VALIDADO",  "validar, validado, validacion, renaper, padron, dni, cliente, validate, registry, customer", CodigoPatente.AbmCliente },
            { "VEHICULO",          "vehiculo, auto, moto, cliente, vehicle, car, customer",                         CodigoPatente.AbmVehiculo },
            { "XML",               "xml, importar, importo, exportar, exporto, cliente, import, export, customer",  CodigoPatente.AbmCliente },
            { "CLAVE",             "contrasena, clave, password",                                                   null },
            { "IDIOMA",            "idioma, ingles, espanol, language, english, spanish",                           null },
            { "BLOQUEO",           "bloqueada, bloqueado, bloqueo, desbloquear, cuenta, locked, unlock, account", null },
            { "BITACORA",          "bitacora, auditoria, eventos, log, audit",                                      CodigoPatente.VerBitacora },
            { "BACKUP",            "backup, respaldo, copia, restaurar, restore",                                   CodigoPatente.Webmaster },
            { "USUARIO_ALTA",      "usuario, usuarios, user, users",                                                CodigoPatente.AbmUsuario },
            { "PERMISOS",          "permiso, patente, familia, rol, roles, asignar, asigno, permission, role, family, assign", CodigoPatente.AbmFamilia },
            { "DESCUENTO",         "descuento, promocion, discount, promotion",                                     CodigoPatente.AbmDescuento },
            // Preguntas agregadas despues: van al final, asi en un empate de palabras
            // clave sigue ganando la de siempre (la de menor Id).
            { "ESTADOS_COTIZACION", "estado, estados, cotizacion, cotizaciones, activa, convertida, vencida, status, statuses, quote, quotes, converted, expired",
              null },
            { "ESTADOS_POLIZA", "estado, estados, poliza, polizas, vigente, suspendida, anulada, renovada, status, statuses, policy, policies, voided",
              null },
            { "QUE_ES_POLIZA", "definicion, poliza, contrato, policy, contract",
              null },
            { "QUE_ES_PRIMA", "definicion, prima, precio, costo, premium, price, cost",
              null },
            { "QUE_ES_ENDOSO", "definicion, endoso, endosos, modificacion, endorsement",
              null },
            { "COBERTURAS", "cubre, cubren, coberturas, basica, rc, terceros, completos, plata, oro, todo, riesgo, premium, cover, coverage, coverages, each, include, includes, incluye, basic, third, party, silver, gold, risks",
              null },
            { "FACTORES_PRECIO", "factores, factor, cambian, cambia, depende, precio, depends, influye, caro, sube, factors, change, affect, price, expensive",
              null },
            { "FORMAS_PAGO", "formas, forma, pago, paga, pagar, cuotas, contado, mensual, trimestral, semestral, payment, pay, methods, installments, monthly, quarterly",
              null },
            { "PRODUCTOS", "productos, ofrecen, disponibles, tipos, seguros, products, available, offer, insurance",
              null },
            { "VIGENCIA", "definicion, vigencia, dura, durar, duracion, plazo, meses, term, last, long, months, duration",
              null },
            { "COTIZACION_VALIDEZ", "tiempo, vale, validez, vence, vencen, dias, cotizacion, presupuesto, quote, valid, expire, days, long",
              null },
            { "VEHICULO_ASEGURADO", "asegurar, asegurado, vehiculo, auto, poliza, otra, doble, insure, insured, already, vehicle, car, policy",
              null },
            { "EDAD_CLIENTE", "edad, anos, cliente, joven, mayor, rango, cotizar, limite, age, old, young, customer, range, quote, limit",
              null },
            { "DESCUENTO_MAXIMO", "descuento, descuentos, maximo, tope, aplicar, acumular, discount, discounts, maximum, most, limit, apply",
              null },
            { "BUSCAR", "buscar, busco, filtrar, filtro, filtros, listado, lista, encontrar, limpiar, search, find, filter, list, clear",
              null },
            { "HISTORIAL_POLIZA", "historial, historia, versiones, version, revision, revisiones, cambios, poliza, history, versions, changes, policy",
              CodigoPatente.EmitirPoliza },
            { "DESHACER_ENDOSO", "deshacer, deshago, revertir, revierto, ultimo, endoso, equivoque, undo, revert, last, endorsement, mistake",
              CodigoPatente.EndosarPoliza },
            { "VEHICULO_BAJA", "baja, eliminar, elimino, borrar, borro, vehiculo, auto, moto, delete, remove, vehicle, car",
              CodigoPatente.AbmVehiculo },
            { "FLOTA_VEHICULO", "flota, sumar, sumo, quitar, quito, sacar, vehiculo, poliza, fleet, remove, vehicle, policy",
              CodigoPatente.EndosarPoliza },
            { "RENAPER_NO_ENCUENTRA", "renaper, dni, encuentra, encontrado, aparece, figura, documento, padron, find, found, id, document, registry",
              CodigoPatente.AbmCliente },
            { "COTIZAR_SIN_VEHICULOS", "aparecen, aparece, vehiculos, autos, cotizar, cargados, elegir, falta, show, appear, vehicles, cars, quoting, missing",
              CodigoPatente.Cotizar },
            { "CLAVE_OLVIDADA", "olvide, olvido, olvidada, olvidado, acuerdo, recuerdo, perdi, recuperar, recupero, restablecer, reset, contrasena, clave, password, forgot, forgotten, remember, recover, lost",
              null },
            { "CLAVE_REQUISITOS", "requisitos, requisito, cumplir, caracteres, largo, minimo, segura, contrasena, clave, requirements, rules, characters, length, strong, password",
              null },
            { "CLAVE_OBLIGATORIA", "pide, pidio, obliga, obligatorio, obligatoria, obligado, primer, primera, entrar, entro, ingresar, saltear, contrasena, clave, forced, mandatory, first, login, skip, asked, asks, password",
              null },
            { "MIS_SESIONES", "mis, sesiones, sesion, abiertas, veo, demas, dispositivos, otra, computadora, sessions, my, open, see, devices, other, computer",
              null },
            { "SESION_CERRADA", "sesion, cerro, cierra, cerrada, echo, saco, desconecto, expiro, solo, session, closed, ended, end, signed, logged, kicked, expired",
              null },
            { "MODO_OSCURO", "modo, oscuro, claro, tema, colores, noche, dark, light, mode, theme, night",
              null },
            { "REPORTAR_PROBLEMA", "reportar, reporto, problema, error, falla, anda, funciona, sigue, seguimiento, report, problem, issue, bug, broken, works, follow",
              null },
            { "SISTEMA_NO_DISPONIBLE", "sistema, disponible, servicio, mantenimiento, caido, system, available, unavailable, service, maintenance, down",
              null },
            { "DOBLE_FACTOR", "doble, factor, dos, pasos, verificacion, autenticacion, autenticador, qr, codigo, authenticator, two, step, verification, factor, authentication, code, set",
              null },
            { "DOBLE_FACTOR_PERDIDO", "perdi, perdido, robaron, celular, telefono, doble, factor, codigo, recuperacion, lost, stolen, phone, two, step, factor, verification",
              null },
            { "ASISTENTE_EDITAR", "editar, edito, modificar, cambiar, respuesta, respuestas, asistente, chatbot, edit, answer, assistant, modify",
              CodigoPatente.AbmChatbot },
            { "PRODUCTO_ALTA", "producto, cargar, cargo, crear, nuevo, alta, agregar, product, add, create, new",
              CodigoPatente.AbmProducto },
            { "COBERTURA_ALTA", "cobertura, cargar, cargo, crear, nueva, nuevo, alta, agregar, coverage, add, create, new, type",
              CodigoPatente.AbmCobertura },
            { "FACTOR_ALTA", "factor, riesgo, cargar, cargo, crear, nuevo, alta, agregar, multiplicador, risk, add, create, new, multiplier",
              CodigoPatente.AbmFactor },
            { "REPORTES", "reportes, informes, exportar, exporto, excel, csv, pdf, conversion, estadisticas, reports, export, statistics",
              CodigoPatente.VerReportes },
            { "IDIOMA_ALTA", "idioma, agregar, agrego, nuevo, traduccion, traducciones, traducir, traduzco, language, add, new, translation, translate",
              CodigoPatente.AbmIdioma },
            { "USUARIO_BLOQUEAR", "bloquear, bloqueo, desbloquear, desbloqueo, usuario, usuarios, lock, unlock, block, user",
              CodigoPatente.BloquearUsuario },
            { "INTENTOS_LOGIN", "intentos, intento, login, ingresos, fallidos, accesos, sign, attempts, failed, logins",
              CodigoPatente.BloquearUsuario },
            { "IP_LEVANTAR", "ip, ips, levantar, levanto, desbloquear, bloqueo, bloqueada, direccion, lift, block, blocked, address",
              CodigoPatente.BloquearUsuario },
            { "INCIDENCIA_GESTIONAR", "incidencia, incidencias, gestionar, gestiono, asignar, resolver, incident, incidents, manage, handle, resolve",
              CodigoPatente.GestionarIncidencias },
            { "BACKUP_RESTAURAR", "restaurar, restauro, restauracion, recuperar, backup, copia, pierde, perder, restore, lose, lost, recover",
              CodigoPatente.Webmaster },
            { "INTEGRIDAD", "integridad, detecta, detecto, cambio, diferencia, diferencias, adulterado, digito, verificador, recalcular, integrity, detects, change, difference, tampered, check, digits, recalculate",
              CodigoPatente.Webmaster },
            { "CONFIGURACION", "configuracion, configurar, parametros, valores, minutos, umbral, seguridad, settings, configure, parameters, values, minutes, security",
              CodigoPatente.Webmaster },
            // Siniestros (M-01)
            { "SINIESTRO_DENUNCIAR", "denunciar, denuncio, denuncia, siniestro, accidente, choque, choco, robo, robaron, granizo, cliente, auto, report, claim, accident, crash, theft, stolen, customer",
              CodigoPatente.DenunciarSiniestro },
            { "SINIESTRO_ESTADOS", "estado, estados, siniestro, siniestros, denunciado, evaluacion, aprobado, rechazado, pagado, status, statuses, claim, claims, assessment, approved, rejected, paid",
              CodigoPatente.DenunciarSiniestro },
            // Cuotas y mora (M-04)
            { "CUOTA_PAGAR", "registrar, registro, cargar, cobrar, cobro, pago, pagos, pagar, cliente, cuota, cuotas, vencida, medio, efectivo, transferencia, record, payment, collect, installment, installments, overdue",
              CodigoPatente.RegistrarPago },
            { "CUOTA_MORA", "pasa, paga, pagan, pagar, pagos, cuota, cuotas, cliente, poliza, mora, deuda, debe, adeuda, atraso, atrasado, atrasada, impaga, impagas, suspendio, sola, happens, paid, unpaid, late, debt, arrears, automatically",
              null },
            // Correo de prueba (M-07)
            { "CORREO_PRUEBA", "enviar, envio, correo, correos, mail, mails, email, prueba, probar, smtp, send, test, server, servidor",
              CodigoPatente.Webmaster },
        };

        // Agrega las que falten por codigo, en una base nueva o en una que ya existia. Las
        // que estan no se tocan: el administrador las pudo editar o desactivar. Si la
        // tabla fue adulterada no se agrega nada (ver DAL_ChatbotRespuesta.AgregarFaltantes).
        internal static void SembrarChatbot()
        {
            var fabrica = Enumerable.Range(0, RespuestasChatbot.GetLength(0)).Select(i => new ChatbotRespuesta
            {
                PalabrasClave = RespuestasChatbot[i, 1],
                Pregunta = BO_Chatbot.PrefijoClave + "P_" + RespuestasChatbot[i, 0],
                Respuesta = BO_Chatbot.PrefijoClave + "R_" + RespuestasChatbot[i, 0],
                PatenteRequerida = RespuestasChatbot[i, 2],
                Activo = true
            }).ToList();

            var agregadas = new DAL_ChatbotRespuesta().AgregarFaltantes(fabrica);
            if (agregadas == null)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "Asistente: no se agregaron las preguntas nuevas porque ChatbotRespuesta no coincide con sus " +
                    "digitos verificadores. Revisar la diferencia y volver a iniciar la aplicacion.",
                    SeveridadBitacora.Critical);
            else if (agregadas.Count > 0)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Chatbot",
                    $"Se agregaron {agregadas.Count} preguntas de fabrica al asistente: " +
                    string.Join(", ", agregadas.Select(p => p.Substring((BO_Chatbot.PrefijoClave + "P_").Length))));
        }

        private static void SembrarPatentesNuevas()
        {
            for (var i = 0; i < PatentesNuevas.GetLength(0); i++)
                SembrarPatenteSiFalta(PatentesNuevas[i, 0], PatentesNuevas[i, 1], PatentesNuevas[i, 2]);
        }

        // Se hace desde aca (y no por SQL) para que Componente y FamiliaHijo queden con
        // DVH y el verificador no reporte inconsistencia.
        private static void SembrarPatenteSiFalta(string codigo, string nombre, string familia)
        {
            var dalPatente = new DAL_Patente();
            if (dalPatente.ObtenerPorCodigo(codigo) != null) return;

            var patente = new Patente(codigo, nombre) { EsSistema = true };
            Auditoria.AsignarCreacion(patente);

            using (var uow = new UnidadDeTrabajo())
            {
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaComponente, VerificadorIntegridad.TablaFamiliaHijo);
                // Otro proceso pudo crearla mientras se esperaba el lock.
                if (dalPatente.ObtenerPorCodigo(codigo) != null) return;

                dalPatente.AltaPatente(patente);
                dalPatente.ActualizarDVH(patente.Id, VerificadorIntegridad.CalcularDVH(patente));

                // Una o varias familias separadas por coma (VER_REPORTES: Administrador,Supervisor).
                var familias = dalPatente.ListarFamilias(incluirInactivos: true);
                foreach (var nombreFamilia in familia.Split(','))
                {
                    var destino = familias.FirstOrDefault(f => f.Nombre == nombreFamilia.Trim() && f.EsSistema);
                    if (destino == null) continue;
                    var vinculo = new FamiliaHijo { FamiliaId = destino.Id, HijoId = patente.Id };
                    dalPatente.AgregarHijoAFamilia(destino.Id, patente.Id, VerificadorIntegridad.CalcularDVH(vinculo));
                }

                VerificadorIntegridad.RecalcularDVVComponente();
                VerificadorIntegridad.RecalcularDVVFamiliaHijo();
                uow.Confirmar();
            }

            VersionSeguridad.Marcar();
        }

        // -------- Datos transaccionales (clientes, vehiculos, cotizaciones, polizas) --------
        // Solo se siembra si no existe ningun cliente — guard idempotente.
        // Usa los BO normales para que DVH/DVV se calculen correctamente.
        private static void SembrarTransacciones()
        {
            var dalCliente = new DAL_Cliente();
            if (dalCliente.Listar(incluirInactivos: true).Any()) return;

            var boCliente = new BO_Cliente();
            var boVehiculo = new BO_Vehiculo();
            var boCotizacion = new BO_Cotizacion();
            var boPoliza = new BO_Poliza();

            // -------- Clientes --------
            var c1 = new Cliente
            {
                Dni = "31163703", Nombre = "Juan", Apellido = "Perez",
                FechaNacimiento = new DateTime(1991, 3, 15),
                Email = "juan.perez@example.com", Telefono = "11-4444-5555",
                Direccion = "Av Corrientes 1234", CodigoPostal = "CABA",
                AntecedentesNegativos = false
            };
            boCliente.AltaSinControlDePermiso(c1);

            var c2 = new Cliente
            {
                Dni = "37843948", Nombre = "Maria", Apellido = "Gonzalez",
                FechaNacimiento = new DateTime(1998, 7, 20),
                Email = "maria.g@example.com", Telefono = "11-5555-6666",
                Direccion = "Av Mitre 567, Avellaneda", CodigoPostal = "GBA",
                AntecedentesNegativos = false
            };
            boCliente.AltaSinControlDePermiso(c2);
            // Uno anterior al sistema, aprobado: cuenta en su factor de antecedentes.
            var boSiniestro = new BO_Siniestro();
            boSiniestro.RegistrarHistoricos(c2.Id, 1);

            var c3 = new Cliente
            {
                Dni = "20622679", Nombre = "Carlos", Apellido = "Rodriguez",
                FechaNacimiento = new DateTime(1971, 11, 5),
                Email = "carlos.r@example.com", Telefono = "351-444-5555",
                Direccion = "9 de Julio 890, Cordoba", CodigoPostal = "INTERIOR",
                AntecedentesNegativos = false
            };
            boCliente.AltaSinControlDePermiso(c3);

            // -------- Vehiculos --------
            var v1 = new Vehiculo
            {
                ClienteId = c1.Id, Patente = "AB123CD", Marca = "Toyota", Modelo = "Corolla",
                AnioFabricacion = 2018, TipoVehiculo = "SEDAN", ValorMercado = 5000000m,
                NumeroMotor = "MTR-AB123", NumeroChasis = "9BRBLWHE0J0012345"
            };
            boVehiculo.AltaSinControlDePermiso(v1);

            var v2 = new Vehiculo
            {
                ClienteId = c1.Id, Patente = "EF456GH", Marca = "Ford", Modelo = "EcoSport",
                AnioFabricacion = 2022, TipoVehiculo = "SUV", ValorMercado = 10000000m,
                NumeroMotor = "MTR-EF456", NumeroChasis = "9BFZB55H0M8012345"
            };
            boVehiculo.AltaSinControlDePermiso(v2);

            var v3 = new Vehiculo
            {
                ClienteId = c2.Id, Patente = "IJ789KL", Marca = "Volkswagen", Modelo = "Gol",
                AnioFabricacion = 2015, TipoVehiculo = "SEDAN", ValorMercado = 3000000m,
                NumeroMotor = "MTR-IJ789", NumeroChasis = "9BWAB45U0FT012345"
            };
            boVehiculo.AltaSinControlDePermiso(v3);

            var v4 = new Vehiculo
            {
                ClienteId = c3.Id, Patente = "MN012OP", Marca = "Chevrolet", Modelo = "S10",
                AnioFabricacion = 2020, TipoVehiculo = "CAMIONETA", ValorMercado = 8000000m,
                NumeroMotor = "MTR-MN012", NumeroChasis = "9BG148FK0LC012345"
            };
            boVehiculo.AltaSinControlDePermiso(v4);

            var v5 = new Vehiculo
            {
                ClienteId = c3.Id, Patente = "QR345ST", Marca = "Honda", Modelo = "CG150",
                AnioFabricacion = 2019, TipoVehiculo = "MOTO", ValorMercado = 1000000m,
                NumeroMotor = "MTR-QR345", NumeroChasis = "9C2JC4110KR012345"
            };
            boVehiculo.AltaSinControlDePermiso(v5);

            // -------- Cotizaciones (buscan catalogo por nombre) --------
            var prodAuto = new DAL_Producto().Listar().First(p => p.Nombre == "Auto Particular Standard");
            var prodMoto = new DAL_Producto().Listar().First(p => p.Nombre == "Moto Standard");
            var cobRc = new DAL_TipoCobertura().Listar().First(c => c.Nombre == "RC Basica");
            var cobTercerosPlata = new DAL_TipoCobertura().Listar().First(c => c.Nombre == "Terceros Completos Plata");
            var cobTodoRiesgoPlata = new DAL_TipoCobertura().Listar().First(c => c.Nombre == "Todo Riesgo Plata");

            // Cotizaciones que quedan activas (no se emiten): Juan/Corolla RC 12m y
            // Carlos/Moto RC 6m. No guardamos la referencia porque no se convierten.
            boCotizacion.CotizarSinControlDePermiso(c1.Id, new List<int> { v1.Id }, prodAuto.Id, cobRc.Id, 12);
            boCotizacion.CotizarSinControlDePermiso(c3.Id, new List<int> { v5.Id }, prodMoto.Id, cobRc.Id, 6);

            // Cotizaciones que se emiten como polizas, para tener historial:
            var cotFlota = boCotizacion.CotizarSinControlDePermiso(c1.Id, new List<int> { v1.Id, v2.Id },
                prodAuto.Id, cobTercerosPlata.Id, 12);          // Juan, flota (Corolla + EcoSport)
            var cot4 = boCotizacion.CotizarSinControlDePermiso(c2.Id, new List<int> { v3.Id },
                prodAuto.Id, cobTodoRiesgoPlata.Id, 12);        // Maria, Gol, Todo Riesgo Plata

            var polizaFlota = boPoliza.EmitirSinControlDePermiso(cotFlota.Id, "CONTADO");
            var polizaMaria = boPoliza.EmitirSinControlDePermiso(cot4.Id, "MENSUAL");
            // Y uno rechazado sobre su poliza, que no cuenta.
            boSiniestro.RegistrarRechazadoDeEjemplo(polizaMaria.Id, v3.Id);

            // La primera cuota de cada una vence hoy: pagadas.
            var boCuota = new BO_Cuota();
            foreach (var p in new[] { polizaFlota, polizaMaria })
                boCuota.RegistrarPagoSinControlDePermiso(new DAL_Cuota().ListarPorPoliza(p.Id)[0].Id, MedioPago.Transferencia);
        }

        // -------- Catalogo: productos, coberturas, factores, descuentos --------
        private static void SembrarCatalogo()
        {
            SembrarProductos();
            SembrarCoberturas();
            SembrarFactoresRiesgo();
            SembrarDescuentos();
        }

        private static void SembrarProductos()
        {
            var dal = new DAL_Producto();
            if (dal.Listar().Any()) return;

            var productos = new[]
            {
                new Producto
                {
                    Nombre = "Auto Particular Standard",
                    TipoSeguro = "AUTO_PARTICULAR",
                    PrimaBase = 50000m,
                    EdadMinima = 18, EdadMaxima = 75, AnioMinimoVehiculo = 1990,
                    Descripcion = "Cobertura para vehiculos de uso particular."
                },
                new Producto
                {
                    Nombre = "Auto Comercial Flota",
                    TipoSeguro = "AUTO_COMERCIAL",
                    PrimaBase = 80000m,
                    EdadMinima = 21, EdadMaxima = 70, AnioMinimoVehiculo = 2000,
                    Descripcion = "Para vehiculos de uso comercial o flotas corporativas."
                },
                new Producto
                {
                    Nombre = "Moto Standard",
                    TipoSeguro = "MOTO",
                    PrimaBase = 30000m,
                    EdadMinima = 18, EdadMaxima = 65, AnioMinimoVehiculo = 2000,
                    Descripcion = "Cobertura para motocicletas particulares."
                }
            };

            foreach (var p in productos)
            {
                Auditoria.AsignarCreacion(p);
                dal.Alta(p);
            }
        }

        private static void SembrarCoberturas()
        {
            var dal = new DAL_TipoCobertura();
            if (dal.Listar().Any()) return;

            var coberturas = new[]
            {
                new TipoCobertura
                {
                    Nombre = "RC Basica",
                    Tipo = CategoriaCobertura.ResponsabilidadCivil,
                    PorcentajePrima = 0m,
                    Franquicia = 0m,
                    SumaAsegurada = 5000000m,
                    PrimaBase = 30000m,
                    Descripcion = "Responsabilidad civil obligatoria a terceros."
                },
                new TipoCobertura
                {
                    Nombre = "Terceros Completos Plata",
                    Tipo = CategoriaCobertura.TercerosCompletos,
                    PorcentajePrima = 15m,
                    Franquicia = 50000m,
                    LimiteCobertura = 10000000m,
                    SumaAsegurada = 10000000m,
                    PrimaBase = 40000m,
                    Descripcion = "Terceros + robo e incendio total."
                },
                new TipoCobertura
                {
                    Nombre = "Terceros Completos Oro",
                    Tipo = CategoriaCobertura.TercerosCompletos,
                    PorcentajePrima = 25m,
                    Franquicia = 30000m,
                    LimiteCobertura = 15000000m,
                    SumaAsegurada = 15000000m,
                    PrimaBase = 55000m,
                    Descripcion = "Terceros + robo total, parcial e incendio."
                },
                new TipoCobertura
                {
                    Nombre = "Todo Riesgo Plata",
                    Tipo = CategoriaCobertura.TodoRiesgo,
                    PorcentajePrima = 50m,
                    Franquicia = 80000m,
                    LimiteCobertura = 20000000m,
                    SumaAsegurada = 20000000m,
                    PrimaBase = 80000m,
                    Descripcion = "Todo riesgo con franquicia."
                },
                new TipoCobertura
                {
                    Nombre = "Todo Riesgo Premium",
                    Tipo = CategoriaCobertura.TodoRiesgo,
                    PorcentajePrima = 80m,
                    Franquicia = 40000m,
                    LimiteCobertura = 30000000m,
                    SumaAsegurada = 30000000m,
                    PrimaBase = 120000m,
                    Descripcion = "Todo riesgo full sin restricciones."
                }
            };

            foreach (var c in coberturas)
            {
                Auditoria.AsignarCreacion(c);
                dal.Alta(c);
            }
        }

        private static void SembrarFactoresRiesgo()
        {
            var dal = new DAL_FactorRiesgo();
            if (dal.Listar().Any()) return;

            var factores = new List<FactorRiesgo>
            {
                // Edad (rangos)
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "18-25", Multiplicador = 1.40m, Descripcion = "Conductor joven" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "26-35", Multiplicador = 1.10m, Descripcion = "Adulto joven" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "36-50", Multiplicador = 1.00m, Descripcion = "Adulto" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "51-65", Multiplicador = 1.05m, Descripcion = "Adulto mayor" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "66+",   Multiplicador = 1.25m, Descripcion = "Tercera edad" },

                // Zona (codigo postal categorizado)
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "CABA",     Multiplicador = 1.30m, Descripcion = "Capital Federal" },
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "GBA",      Multiplicador = 1.15m, Descripcion = "Gran Buenos Aires" },
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "INTERIOR", Multiplicador = 1.00m, Descripcion = "Interior del pais" },
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "RURAL",    Multiplicador = 0.90m, Descripcion = "Zona rural" },

                // Antiguedad vehiculo (rangos en anios)
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "0-3",  Multiplicador = 1.20m, Descripcion = "Vehiculo nuevo (mayor valor)" },
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "4-7",  Multiplicador = 1.05m, Descripcion = "Vehiculo seminuevo" },
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "8-15", Multiplicador = 1.00m, Descripcion = "Vehiculo de uso" },
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "16+",  Multiplicador = 1.15m, Descripcion = "Vehiculo antiguo" },

                // Tipo vehiculo (debe coincidir con DdlTipo de Vehiculos.aspx)
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "SEDAN",     Multiplicador = 1.00m, Descripcion = "Sedan estandar" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "FAMILIAR",  Multiplicador = 0.95m, Descripcion = "Familiar / hatchback" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "SUV",       Multiplicador = 1.20m, Descripcion = "SUV" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "CAMIONETA", Multiplicador = 1.10m, Descripcion = "Pick-up / camioneta" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "COMERCIAL", Multiplicador = 1.30m, Descripcion = "Uso comercial" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "DEPORTIVO", Multiplicador = 1.50m, Descripcion = "Deportivo" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "COUPE",     Multiplicador = 1.30m, Descripcion = "Coupe" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "PREMIUM",   Multiplicador = 1.40m, Descripcion = "Premium" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "LUJO",      Multiplicador = 1.60m, Descripcion = "Lujo" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "MOTO",      Multiplicador = 1.25m, Descripcion = "Motocicleta" },

                // Antecedentes (cantidad de siniestros, "4+" para 4 o mas)
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "0",  Multiplicador = 1.00m, Descripcion = "Sin siniestros" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "1",  Multiplicador = 1.10m, Descripcion = "1 siniestro" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "2",  Multiplicador = 1.25m, Descripcion = "2 siniestros" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "3",  Multiplicador = 1.50m, Descripcion = "3 siniestros" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "4+", Multiplicador = 1.80m, Descripcion = "4 o mas siniestros" },

                // Historial (LIMPIO o CON_OBS, segun antecedentes negativos)
                new FactorRiesgo { Tipo = TipoFactor.Historial, Clave = "LIMPIO",  Multiplicador = 0.95m, Descripcion = "Historial sin observaciones" },
                new FactorRiesgo { Tipo = TipoFactor.Historial, Clave = "CON_OBS", Multiplicador = 1.10m, Descripcion = "Historial con observaciones" }
            };

            foreach (var f in factores)
            {
                Auditoria.AsignarCreacion(f);
                dal.Alta(f);
            }
        }

        private static void SembrarDescuentos()
        {
            var dal = new DAL_Descuento();
            if (dal.Listar().Any()) return;

            var hoy = DateTime.Today;

            var descuentos = new[]
            {
                new Descuento
                {
                    Codigo = "PROMO_BIENVENIDA",
                    Nombre = "Promo Bienvenida",
                    Tipo = TipoDescuento.Porcentaje,
                    Valor = 10m,
                    RequiereAprobacion = false,
                    Descripcion = "10% off en la primera contratacion."
                },
                new Descuento
                {
                    Codigo = "MULTIPLE_VEH",
                    Nombre = "Descuento Flota",
                    Tipo = TipoDescuento.Porcentaje,
                    Valor = 15m,
                    RequiereAprobacion = false,
                    Descripcion = "15% off al asegurar 2 o mas vehiculos."
                },
                new Descuento
                {
                    Codigo = "FIDELIDAD",
                    Nombre = "Cliente Fidelizado",
                    Tipo = TipoDescuento.Porcentaje,
                    Valor = 5m,
                    RequiereAprobacion = false,
                    Descripcion = "5% off para renovaciones de clientes activos."
                },
                new Descuento
                {
                    Codigo = "PROMO_OTONO",
                    Nombre = "Promo Otono (monto fijo)",
                    Tipo = TipoDescuento.MontoFijo,
                    Valor = 5000m,
                    FechaInicioVigencia = hoy.AddMonths(-1),
                    FechaFinVigencia = hoy.AddMonths(2),
                    RequiereAprobacion = false,
                    Descripcion = "$5.000 off por temporada de otono."
                },
                new Descuento
                {
                    Codigo = "ESCALONADO_PREMIUM",
                    Nombre = "Escalonado Premium",
                    Tipo = TipoDescuento.Escalonado,
                    Valor = 8m,
                    ValorExtra = 4m,
                    MontoMinimo = 100000m,
                    RequiereAprobacion = true,
                    Descripcion = "8% base, 4% adicional sobre primas mayores a $100.000. Requiere aprobacion."
                }
            };

            foreach (var d in descuentos)
            {
                Auditoria.AsignarCreacion(d);
                dal.Alta(d);
            }
        }
    }
}
