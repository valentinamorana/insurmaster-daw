using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public static class VerificadorIntegridad
    {
        private static readonly DAL_DigitoVerificador _dalDV = new DAL_DigitoVerificador();
        private static readonly DAL_Usuario _dalUsuario = new DAL_Usuario();
        private static readonly DAL_Cliente _dalCliente = new DAL_Cliente();
        private static readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private static readonly DAL_PolizaVersion _dalPolizaVersion = new DAL_PolizaVersion();
        private static readonly DAL_Cotizacion _dalCotizacion = new DAL_Cotizacion();
        private static readonly DAL_Vehiculo _dalVehiculo = new DAL_Vehiculo();
        private static readonly DAL_Patente _dalPatente = new DAL_Patente();

        public const string TablaUsuario = "Usuario";
        public const string TablaCliente = "Cliente";
        public const string TablaPoliza = "Poliza";
        public const string TablaPolizaVersion = "PolizaVersion";
        public const string TablaCotizacion = "Cotizacion";
        public const string TablaVehiculo = "Vehiculo";
        public const string TablaComponente = "Componente";
        public const string TablaFamiliaHijo = "FamiliaHijo";
        public const string TablaUsuarioComponente = "UsuarioComponente";

        public static IReadOnlyList<DiferenciaIntegridad> UltimasDiferencias { get; private set; } = new List<DiferenciaIntegridad>();

        // El sistema esta comprometido si la ultima verificacion encontro inconsistencias.
        // Lo consume el lockdown de mantenimiento (Global.asax / Mantenimiento.aspx).
        public static bool Comprometido => UltimasDiferencias.Count > 0;

        public static string CalcularDVH(params object[] campos)
        {
            var sb = new StringBuilder();
            foreach (var c in campos)
            {
                sb.Append(Serializar(c));
                sb.Append('|');
            }
            return Sha256Hex(sb.ToString());
        }

        // Un decimal en memoria (500, escala 0; 0.95, escala 2) tiene que dar el
        // mismo string que el mismo valor re-leido de una columna DECIMAL(x,y),
        // que lo devuelve con la escala de la columna (500.00 / 0.9500). Por eso
        // los decimales se formatean siempre igual: invariante de cultura y sin
        // ceros de escala. Sin esto el DVH del alta no coincide con el que
        // recalcula el verificador y el sistema se marca "comprometido" solo.
        private static string Serializar(object campo)
        {
            if (campo == null) return "";
            if (campo is decimal d)
                return d.ToString("0.############################", CultureInfo.InvariantCulture);
            return campo.ToString();
        }

        // Clave de orden de una tabla con Id numerico. Se rellena con ceros para
        // que ordenar como texto de el mismo resultado que el ORDER BY Id del
        // motor, que es contra lo que se compara el DVV agregado.
        private static string Clave(int id) => id.ToString("D10");

        public static string CalcularDVV(IEnumerable<string> dvhs)
        {
            var sb = new StringBuilder();
            foreach (var d in dvhs) sb.Append(d ?? "");
            return Sha256Hex(sb.ToString());
        }

        private static string Sha256Hex(string input)
        {
            if (input == null) input = string.Empty;
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                var hex = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }

        // ---- DVH por entidad ----
        // IntentosFallidos y UltimoAcceso quedan FUERA del DVH: son contadores/marcas
        // volatiles que cambian en cada (intento de) login. Incluirlos obligaba a
        // recalcular DVH + DVV de toda la tabla en cada login, generando carrera y
        // bloqueos. Bloqueado si entra (cambia rara vez y es relevante a seguridad).
        // BloqueoManual entra solo cuando vale 1 (como un campo mas al final): las filas
        // sin bloqueo manual conservan el DVH de siempre, asi una base existente no
        // necesita migrar su formato. Igual, pasarlo de 1 a 0 por SQL (para que el
        // bloqueo del webmaster "venza solo") o de 0 a 1 cambia el DVH.
        internal const string MarcaBloqueoManual = "BloqueoManual";
        // DebeCambiarClave (A-01), igual: entra solo cuando vale 1, despues de la marca del
        // bloqueo manual. Pasarlo a 0 por SQL para saltear el cambio cambia el DVH.
        internal const string MarcaCambioClave = "CambioClave";

        public static string CalcularDVH(Usuario u)
        {
            var campos = new List<object> { u.Id, u.NombreUsuario, u.Email, u.PasswordHash, u.Bloqueado, u.Activo };
            if (u.BloqueoManual) campos.Add(MarcaBloqueoManual);
            if (u.DebeCambiarClave) campos.Add(MarcaCambioClave);
            return CalcularDVH(campos.ToArray());
        }

        // Entran todos los datos del cliente, no solo los de identidad: la zona
        // (CodigoPostal) define la prima, Validado habilita cotizar y
        // RequiereAprobacionEspecial exige un supervisor. Fuera del DVH se podian
        // cambiar por SQL sin que el sistema lo notara. La cantidad de siniestros no entra:
        // no se guarda en Cliente, se calcula de Siniestro, que tiene su propio DVH (M-01).
        public static string CalcularDVH(Cliente c) => CalcularDVH(
            c.Id, c.Dni, c.Nombre, c.Apellido,
            c.FechaNacimiento.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            c.AntecedentesNegativos, c.Activo,
            c.Email, c.Telefono, c.Direccion, c.CodigoPostal,
            c.Validado, c.RequiereAprobacionEspecial);

        // Las fechas de suspension/cancelacion y el motivo de la cancelacion entran
        // al DVH (formato 2): son la historia de la poliza que se muestra y se
        // imprime, y antes se podian cambiar por SQL sin que el sistema lo notara.
        // Las fechas son DATETIME (redondeo a 1/300 s): el DVH se calcula siempre
        // sobre la fila releida de la base (SellarPoliza), nunca sobre el objeto en
        // memoria, que tiene los ticks de DateTime.Now. El motivo se hashea
        // descifrado, como el Dni del cliente.
        public static string CalcularDVH(Poliza p) => CalcularDVH(
            p.Id, p.NumeroPoliza, p.CotizacionId, p.ClienteId,
            p.ProductoId, p.TipoCoberturaId,
            p.FechaInicio.ToString("yyyyMMdd", CultureInfo.InvariantCulture), p.FechaFin.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            p.Prima, (int)p.Estado, p.FormaPago, p.EstadoPago, p.Activo,
            FechaHora(p.FechaActivacion), FechaHora(p.FechaSuspension), FechaHora(p.FechaCancelacion),
            p.MotivoCancelacion);

        // Precision de segundos, invariante de cultura. null => "" (igual que Serializar).
        private static string FechaHora(DateTime? fecha) =>
            fecha?.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

        public static string CalcularDVH(Cotizacion c) => CalcularDVH(
            c.Id, c.NumeroCotizacion, c.ClienteId, c.ProductoId, c.TipoCoberturaId,
            c.VigenciaMeses, c.VigenteHasta.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            c.PrimaBase, c.FactorClienteTotal, c.MontoDescuentos, c.PrimaFinal,
            (int)c.Estado, c.Activo);

        // Formato 2: entran tambien quien emitio la version, el motivo (descifrado),
        // los vehiculos del snapshot y el endoso al que apunta. La version es el
        // historial "inmutable" de la poliza: sin estos campos se podia reescribir
        // quien hizo un endoso o por que sin romper el DVH.
        public static string CalcularDVH(PolizaVersion v) => CalcularDVH(
            v.Id, v.PolizaId, v.NumeroRevision, (int)v.TipoEndoso,
            v.FechaVigencia.ToString("yyyyMMdd", CultureInfo.InvariantCulture), v.TipoCoberturaId,
            v.Prima, v.PrimaAjuste, (int)v.Estado,
            v.FechaInicio.ToString("yyyyMMdd", CultureInfo.InvariantCulture), v.FechaFin.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            v.NumeroEndoso, v.EndosoId, v.SnapshotVehiculos, v.Motivo, v.EmitidoPor);

        // ---- Formato 1 del DVH de Poliza y PolizaVersion ----
        // Solo para la migracion de formato (MigrarFormatoDvhPoliza): sirve para
        // comprobar que una base anterior esta intacta antes de re-sellarla con el
        // formato nuevo. No se usa para verificar ni para escribir.
        private static string CalcularDVHPolizaFormato1(Poliza p) => CalcularDVH(
            p.Id, p.NumeroPoliza, p.CotizacionId, p.ClienteId,
            p.ProductoId, p.TipoCoberturaId,
            p.FechaInicio.ToString("yyyyMMdd", CultureInfo.InvariantCulture), p.FechaFin.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            p.Prima, (int)p.Estado, p.FormaPago, p.EstadoPago, p.Activo);

        private static string CalcularDVHPolizaVersionFormato1(PolizaVersion v) => CalcularDVH(
            v.Id, v.PolizaId, v.NumeroRevision, (int)v.TipoEndoso,
            v.FechaVigencia.ToString("yyyyMMdd", CultureInfo.InvariantCulture), v.TipoCoberturaId,
            v.Prima, v.PrimaAjuste, (int)v.Estado,
            v.FechaInicio.ToString("yyyyMMdd", CultureInfo.InvariantCulture), v.FechaFin.ToString("yyyyMMdd", CultureInfo.InvariantCulture));

        public static string CalcularDVH(Vehiculo v) => CalcularDVH(
            v.Id, v.ClienteId, v.Patente, v.Marca, v.Modelo, v.AnioFabricacion,
            v.NumeroMotor, v.NumeroChasis, v.TipoVehiculo,
            v.ValorMercado, v.ValorAsegurado, v.Validado, v.Activo);

        // El arbol de seguridad se protege en sus tres partes: la definicion de
        // cada componente y las dos tablas de vinculos. Proteger solo Componente
        // dejaria abierto el agujero real: no hace falta inventar una patente
        // para escalar privilegios, alcanza con un INSERT en UsuarioComponente
        // apuntando a la familia Webmaster que ya existe.
        public static string CalcularDVH(Componente c) => CalcularDVH(
            c.Id, c.Nombre, c.TipoComponente, c.Codigo, c.EsSistema, c.Activo);

        public static string CalcularDVH(FamiliaHijo v) => CalcularDVH(v.FamiliaId, v.HijoId);

        public static string CalcularDVH(UsuarioComponente v) => CalcularDVH(v.UsuarioId, v.ComponenteId);

        // ---- Refrescar el DVV agregado de una tabla ----
        public static void RecalcularDVVUsuario()    => RecalcularDVV(TablaUsuario,    () => _dalUsuario.ListarDVH());
        public static void RecalcularDVVCliente()    => RecalcularDVV(TablaCliente,    () => _dalCliente.ListarDVH());
        public static void RecalcularDVVPoliza()        => RecalcularDVV(TablaPoliza,        () => _dalPoliza.ListarDVH());
        public static void RecalcularDVVPolizaVersion() => RecalcularDVV(TablaPolizaVersion, () => _dalPolizaVersion.ListarDVH());
        public static void RecalcularDVVCotizacion()    => RecalcularDVV(TablaCotizacion,    () => _dalCotizacion.ListarDVH());
        public static void RecalcularDVVVehiculo()   => RecalcularDVV(TablaVehiculo,   () => _dalVehiculo.ListarDVH());
        public static void RecalcularDVVComponente() => RecalcularDVV(TablaComponente, () => _dalPatente.ListarDVH());
        public static void RecalcularDVVFamiliaHijo() => RecalcularDVV(TablaFamiliaHijo,
            () => _dalPatente.ListarVinculosFamilia().Select(v => v.DVH ?? "").ToList());
        public static void RecalcularDVVUsuarioComponente() => RecalcularDVV(TablaUsuarioComponente,
            () => _dalUsuario.ListarVinculosComponente().Select(v => v.DVH ?? "").ToList());

        // Los tres vinculos del arbol de seguridad se recalculan juntos: cambiar
        // una familia toca su definicion y sus aristas en la misma operacion.
        public static void RecalcularDVVSeguridad()
        {
            RecalcularDVVComponente();
            RecalcularDVVFamiliaHijo();
            RecalcularDVVUsuarioComponente();
        }

        // ---- Escrituras sobre tablas con DVH propio ----
        // Toda escritura que cambia el DVH de una fila de estas tablas va por aca: el
        // INSERT/UPDATE, el DVH y el DVV quedan en UNA transaccion, serializada por
        // tabla con el applock que ya usa BaseDAL.EscribirSellado (mismo recurso
        // "DVH:<tabla>"), tomado ANTES de escribir. Asi el DVV nunca se recalcula
        // sobre filas a medio escribir de otra transaccion (deadlock o DVV que no
        // cierra) y un error a mitad hace rollback de todo, en vez de dejar la fila
        // escrita sin su DVH (falso "integridad comprometida").
        //
        // Si ya hay una UnidadDeTrabajo en el hilo (Emitir, ImportarXml, ...) se
        // participa de ella: UnidadDeTrabajo no se puede anidar.
        public static T EscribirProtegido<T>(Func<T> escritura, params string[] tablas)
        {
            if (UnidadDeTrabajo.Activa)
            {
                BloquearParaEscritura(tablas);
                return escritura();
            }
            using (var uow = new UnidadDeTrabajo())
            {
                BloquearParaEscritura(tablas);
                var resultado = escritura();
                uow.Confirmar();
                return resultado;
            }
        }

        public static void EscribirProtegido(Action escritura, params string[] tablas) =>
            EscribirProtegido(() => { escritura(); return 0; }, tablas);

        // Orden fijo de toma de los locks: dos operaciones que bloquean las mismas
        // tablas las toman en el mismo orden y no se cruzan (deadlock).
        private static readonly string[] OrdenBloqueo =
        {
            TablaUsuario, TablaComponente, TablaFamiliaHijo, TablaUsuarioComponente,
            TablaCliente, TablaVehiculo, TablaCotizacion, TablaPoliza, TablaPolizaVersion
        };

        // Para usar dentro de una UnidadDeTrabajo ya abierta, al principio (antes de
        // la primera escritura).
        public static void BloquearParaEscritura(params string[] tablas)
        {
            var ordenadas = tablas.Distinct().OrderBy(t => Array.IndexOf(OrdenBloqueo, t)).ToList();
            foreach (var tabla in ordenadas)
                _dalDV.BloquearParaEscritura(tabla);
            // Con los locks tomados y antes de escribir: si el DVV guardado ya no
            // corresponde a los DVH guardados, la escritura recalcularia el DVV y taparia
            // la diferencia. Se rechaza (ver BaseDAL.ExigirDvvAlDia). El recalculo del
            // webmaster (baseline) es justamente aprobar el estado actual: no se controla.
            if (_creandoBaseline) return;
            foreach (var tabla in ordenadas)
                ExigirDvvAlDia(tabla);
        }

        private static readonly Dictionary<string, Func<List<string>>> ListarDvhPorTabla = new Dictionary<string, Func<List<string>>>
        {
            [TablaUsuario] = () => _dalUsuario.ListarDVH(),
            [TablaCliente] = () => _dalCliente.ListarDVH(),
            [TablaPoliza] = () => _dalPoliza.ListarDVH(),
            [TablaPolizaVersion] = () => _dalPolizaVersion.ListarDVH(),
            [TablaCotizacion] = () => _dalCotizacion.ListarDVH(),
            [TablaVehiculo] = () => _dalVehiculo.ListarDVH(),
            [TablaComponente] = () => _dalPatente.ListarDVH(),
            [TablaFamiliaHijo] = () => _dalPatente.ListarVinculosFamilia().Select(v => v.DVH ?? "").ToList(),
            [TablaUsuarioComponente] = () => _dalUsuario.ListarVinculosComponente().Select(v => v.DVH ?? "").ToList()
        };

        // Para quien muestra los errores (paginas y endpoints): la escritura se rechazo por
        // integridad? Si es asi, queda en la bitacora como Critical y se descarta el
        // resultado de la ultima verificacion (que todavia no veia la diferencia): el
        // proximo pedido verifica de nuevo y el sistema pasa a mantenimiento.
        public static bool FueRechazoPorIntegridad(Exception ex)
        {
            for (; ex != null; ex = ex.InnerException)
                if (ex is IntegridadComprometidaException rechazo)
                {
                    _ultimaVerificacion = DateTime.MinValue;
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad", rechazo.Message, SeveridadBitacora.Critical);
                    return true;
                }
            return false;
        }

        private static void ExigirDvvAlDia(string tabla)
        {
            if (!ListarDvhPorTabla.TryGetValue(tabla, out var listar)) return;
            var dvv = _dalDV.ObtenerDVV(tabla);
            if (dvv == null || dvv == DigitoVerificadorFila.DvvPendiente) return;
            var dvhs = listar();
            var esperado = DigitoVerificadorFila.EsEncadenado(dvv) ? DigitoVerificadorFila.DvvEncadenado(dvhs) : CalcularDVV(dvhs);
            if (dvv != esperado) throw new IntegridadComprometidaException(tabla);
        }

        // ---- Sellado "sobre lo guardado" ----
        // Recalculan el DVH leyendo la fila tal como quedo en la base (no el objeto en
        // memoria, que pudo leerse antes de que otro la cambiara o tener campos que el
        // UPDATE no escribe) y refrescan el DVV. Van dentro de EscribirProtegido.
        public static void SellarCliente(int id)
        {
            var c = _dalCliente.ObtenerPorId(id);
            if (c != null) _dalCliente.ActualizarDVH(id, CalcularDVH(c));
            RecalcularDVVCliente();
        }

        public static void SellarVehiculo(int id)
        {
            var v = _dalVehiculo.ObtenerPorId(id);
            if (v != null) _dalVehiculo.ActualizarDVH(id, CalcularDVH(v));
            RecalcularDVVVehiculo();
        }

        public static void SellarCotizacion(int id)
        {
            var c = _dalCotizacion.ObtenerPorId(id, incluirRelaciones: false);
            if (c != null) _dalCotizacion.ActualizarDVH(id, CalcularDVH(c));
            RecalcularDVVCotizacion();
        }

        public static void SellarUsuario(int id)
        {
            var u = _dalUsuario.ObtenerPorId(id);
            if (u != null) _dalUsuario.ActualizarDVH(id, CalcularDVH(u));
            RecalcularDVVUsuario();
        }

        // Poliza y PolizaVersion se sellan siempre asi (emision, endosos, deshacer):
        // el DVH incluye fechas DATETIME y textos cifrados, y lo que vuelve de la base
        // (fecha redondeada a 1/300 s, texto pasado por NVARCHAR) no es exactamente
        // lo que habia en memoria. Devuelven el DVH guardado (null si no existe).
        public static string SellarPoliza(int id)
        {
            var p = _dalPoliza.ObtenerPorId(id, incluirRelaciones: false);
            string dvh = null;
            if (p != null) _dalPoliza.ActualizarDVH(id, dvh = CalcularDVH(p));
            RecalcularDVVPoliza();
            return dvh;
        }

        public static string SellarPolizaVersion(int id)
        {
            var v = _dalPolizaVersion.ObtenerPorId(id);
            string dvh = null;
            if (v != null) _dalPolizaVersion.ActualizarDVH(id, dvh = CalcularDVH(v));
            RecalcularDVVPolizaVersion();
            return dvh;
        }

        // ---- Migracion del formato del DVH de Poliza / PolizaVersion ----
        // Formato 1: sin fechas de activacion/suspension/cancelacion ni motivos.
        // Formato 2: los incluye (ver CalcularDVH). Una base sellada con el formato 1
        // (la del desarrollo, el sitio publicado, un .bak viejo) daria todas sus
        // polizas por adulteradas y dejaria el sistema en mantenimiento. Por eso, una
        // sola vez, se re-sella con el formato 2, pero SOLO si la base esta intacta
        // segun el formato con el que fue sellada: re-sellar a ciegas seria "lavar"
        // una manipulacion hecha antes de la migracion. Si algo no cierra no se toca
        // nada y la verificacion lo reporta como siempre.
        // La marca queda en Configuracion. Esa tabla no tiene DVH: borrar la marca
        // solo hace que se vuelva a comprobar (y una base ya migrada pasa sin cambios).
        public const string ClaveFormatoDvhPoliza = "FormatoDVHPoliza";
        public const string FormatoDvhPolizaActual = "2";

        // problemas: por que no se migro (para la bitacora); vacia si no hubo rechazo.
        public static ResultadoMigracionDvh MigrarFormatoDvhPoliza(out IReadOnlyList<string> problemas)
        {
            var encontrados = new List<string>();
            problemas = encontrados;
            var dalConfig = new DAL_Configuracion();
            if (dalConfig.Obtener(ClaveFormatoDvhPoliza) == FormatoDvhPolizaActual)
                return ResultadoMigracionDvh.YaVigente;

            // Con los locks de escritura de las dos tablas: ninguna emision ni endoso
            // se cruza, y la verificacion (lock compartido) espera a que termine.
            return EscribirProtegido(() =>
            {
                // Otro proceso pudo migrar mientras se esperaba el lock.
                if (dalConfig.Obtener(ClaveFormatoDvhPoliza) == FormatoDvhPolizaActual)
                    return ResultadoMigracionDvh.YaVigente;

                // Todas las filas, tambien las dadas de baja: el DVV se calcula con todas.
                var polizas = _dalPoliza.Listar(incluirRelaciones: false, incluirInactivas: true);
                var versiones = _dalPolizaVersion.Listar();

                var polizasViejas = FilasAMigrar(TablaPoliza, polizas, p => p.Id, p => p.DVH,
                    CalcularDVHPolizaFormato1, CalcularDVH, _dalPoliza.ListarDVH(), encontrados);
                var versionesViejas = FilasAMigrar(TablaPolizaVersion, versiones, v => v.Id, v => v.DVH,
                    CalcularDVHPolizaVersionFormato1, CalcularDVH, _dalPolizaVersion.ListarDVH(), encontrados);

                if (encontrados.Count > 0)
                {
                    Trace.TraceWarning("[VerificadorIntegridad.MigrarFormatoDvhPoliza] no se migra el DVH de Poliza/PolizaVersion: " +
                                       string.Join("; ", encontrados));
                    return ResultadoMigracionDvh.Rechazada;
                }

                foreach (var p in polizasViejas) _dalPoliza.ActualizarDVH(p.Id, CalcularDVH(p));
                foreach (var v in versionesViejas) _dalPolizaVersion.ActualizarDVH(v.Id, CalcularDVH(v));
                // Sin filas que cambiar (base nueva, o ya re-sellada por RecalcularTodo)
                // el DVV queda como esta.
                if (polizasViejas.Count > 0) RecalcularDVVPoliza();
                if (versionesViejas.Count > 0) RecalcularDVVPolizaVersion();

                dalConfig.Guardar(ClaveFormatoDvhPoliza, FormatoDvhPolizaActual, null);
                return polizasViejas.Count + versionesViejas.Count > 0
                    ? ResultadoMigracionDvh.Migrada
                    : ResultadoMigracionDvh.YaVigente;
            }, TablaPoliza, TablaPolizaVersion);
        }

        // Devuelve las filas selladas con el formato 1. Cada fila tiene que coincidir
        // con el formato 1 o con el 2 (una fila escrita con el codigo nuevo antes de
        // la migracion, o una base que RecalcularTodo ya re-sello); si no coincide
        // con ninguno fue modificada y se anota en problemas. Ademas el DVV guardado
        // tiene que cerrar con los DVH guardados: si no, falta o sobra una fila.
        private static List<T> FilasAMigrar<T>(string tabla, List<T> filas, Func<T, int> id,
            Func<T, string> dvhGuardado, Func<T, string> formato1, Func<T, string> formato2,
            List<string> dvhsPorId, List<string> problemas)
        {
            var viejas = new List<T>();
            foreach (var fila in filas)
            {
                var guardado = dvhGuardado(fila);
                if (DvhCoincide(guardado, formato2(fila))) continue;
                if (DvhCoincide(guardado, formato1(fila))) viejas.Add(fila);
                else problemas.Add($"{tabla} #{id(fila)}: el DVH no coincide con ningún formato");
            }

            var dvv = _dalDV.ObtenerDVV(tabla);
            if (string.IsNullOrEmpty(dvv))
            {
                if (filas.Count > 0) problemas.Add($"{tabla}: falta el DVV");
            }
            else
            {
                var esperado = DigitoVerificadorFila.EsEncadenado(dvv)
                    ? DigitoVerificadorFila.DvvEncadenado(dvhsPorId)
                    : CalcularDVV(dvhsPorId);
                if (dvv != esperado) problemas.Add($"{tabla}: el DVV no coincide");
            }
            return viejas;
        }

        // Solo mientras RecalcularTodo arma el baseline (por hilo).
        [ThreadStatic] private static bool _creandoBaseline;

        private static void RecalcularDVV(string tabla, Func<List<string>> obtenerDvhs)
        {
            // Dentro de una unidad de trabajo el error se propaga, para que haga rollback
            // en vez de confirmar las filas con un DVV desactualizado.
            // Una escritura comun no crea un DVV que falta: lo tiene que informar la verificacion.
            try { _dalDV.ActualizarDVV(tabla, CalcularDVV(obtenerDvhs()), _creandoBaseline); }
            catch (SqlException ex) when (!UnidadDeTrabajo.Activa) { Trace.TraceWarning($"[VerificadorIntegridad.RecalcularDVV {tabla}] " + ex.Message); }
        }

        // ---- Arbol de seguridad confiable ----
        // Con la integridad comprometida, el arbol de seguridad tal como esta en la
        // base puede ser justamente lo adulterado: alcanza un INSERT en
        // UsuarioComponente hacia la familia Webmaster para "ser" webmaster, entrar
        // en mantenimiento y Recalcular, sellando el propio ascenso. Por eso, para
        // las decisiones que permiten salir del modo mantenimiento (entrar,
        // restaurar, recalcular), la patente se calcula solo con lo que tiene su DVH
        // en regla: la fila del usuario, sus vinculos, los componentes y las
        // aristas familia-hijo. Un vinculo agregado o modificado por fuera queda
        // afuera. Se calcula siempre contra la base (no contra el arbol cacheado en
        // la sesion) y sin esperar a la verificacion global (que se reutiliza 60 s).
        // Limite conocido: el DVH no lleva clave secreta, asi que quien conozca la
        // formula puede calcularlo; esto cierra la manipulacion "a mano" sin DVH.
        public static bool TienePatenteConfiable(int usuarioId, string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return false;
            try
            {
                var usuario = _dalUsuario.ObtenerPorId(usuarioId);
                if (usuario == null || !usuario.Activo || !DvhCoincide(usuario.DVH, CalcularDVH(usuario))) return false;

                var componentes = _dalPatente.ListarTodos()
                    .Where(c => DvhCoincide(c.DVH, CalcularDVH(c)))
                    .ToDictionary(c => c.Id);
                var hijos = _dalPatente.ListarVinculosFamilia()
                    .Where(v => DvhCoincide(v.DVH, CalcularDVH(v)))
                    .ToLookup(v => v.FamiliaId, v => v.HijoId);
                var pendientes = new Stack<int>(_dalUsuario.ListarVinculosComponente()
                    .Where(v => v.UsuarioId == usuarioId && DvhCoincide(v.DVH, CalcularDVH(v)))
                    .Select(v => v.ComponenteId));

                // Recorrido propio (no el del Composite): el arbol que arma la DAL ya
                // trae enganchadas todas las aristas, incluidas las adulteradas.
                // El set de visitados corta un ciclo armado por SQL.
                var visitados = new HashSet<int>();
                while (pendientes.Count > 0)
                {
                    var id = pendientes.Pop();
                    if (!visitados.Add(id) || !componentes.TryGetValue(id, out var componente)) continue;
                    if (!componente.EsFamilia)
                    {
                        if (string.Equals(componente.Codigo, codigo, StringComparison.OrdinalIgnoreCase)) return true;
                        continue;
                    }
                    foreach (var hijo in hijos[id]) pendientes.Push(hijo);
                }
                return false;
            }
            catch (Exception ex)
            {
                // Sin poder leer el arbol (error de SQL o un dato ilegible) no se concede nada.
                Trace.TraceWarning("[VerificadorIntegridad.TienePatenteConfiable] " + ex.Message);
                return false;
            }
        }

        private static bool DvhCoincide(string guardado, string calculado) =>
            !string.IsNullOrEmpty(guardado) && string.Equals(guardado, calculado, StringComparison.Ordinal);

        // ---- Diferencias en las tablas de seguridad ----
        // Usuario, Componente, FamiliaHijo y UsuarioComponente definen quien puede
        // hacer que. Una diferencia ahi NO se puede "aceptar como correcta" con
        // Recalcular: seria sellar como validos permisos o contrasenas cambiados por
        // fuera del sistema (incluido el del propio webmaster que recalcula). Lo
        // unico que sale de ese estado es restaurar un backup.
        // Una tabla que NO se pudo leer (ClaseDiferencia.NoVerificada) no cuenta como
        // alterada: un timeout o un bloqueo pasajero no es evidencia de manipulacion y
        // no debe mandar al webmaster a restaurar un backup. Tampoco se da por sana:
        // RecalcularTodo se niega a sellar mientras haya tablas sin verificar.
        private static readonly HashSet<string> TablasSeguridad = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            TablaUsuario, TablaComponente, TablaFamiliaHijo, TablaUsuarioComponente
        };

        public static bool EsDeSeguridad(DiferenciaIntegridad diferencia) =>
            diferencia != null && diferencia.Clase != ClaseDiferencia.NoVerificada
            && TablasSeguridad.Contains(diferencia.Tabla ?? "");

        // Segun la ultima verificacion. Lo usa Mantenimiento para explicar por que
        // no se ofrece Recalcular.
        public static bool SeguridadComprometida => UltimasDiferencias.Any(EsDeSeguridad);

        // ---- Reset baseline completo: recalcula DVH de cada fila y DVV agregado ----
        // Lo invoca el webmaster (mantenimiento o dashboard) cuando audito los
        // cambios y confirma que los datos actuales son correctos. Devuelve si se
        // hizo; los rechazos quedan en la bitacora.
        public static ResultadoRecalculo RecalcularTodo()
        {
            // Defensa en profundidad: la GUI ya lo restringe al webmaster, pero la BO
            // no depende de eso. WEBMASTER verificado contra los DVH (ver arriba).
            if (!BO_Usuario.ActorEsWebmasterConfiable())
            {
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "Recalculo de DVH/DVV rechazado: el usuario no tiene WEBMASTER verificado",
                    SeveridadBitacora.Warning);
                return ResultadoRecalculo.SinPermiso;
            }

            // Verificacion completa en el momento (no la reutilizada de 60 s): si las
            // diferencias tocan la seguridad, no se aceptan; solo restaurar.
            var diferencias = Verificar();
            var deSeguridad = diferencias.Where(EsDeSeguridad).ToList();
            if (deSeguridad.Count > 0)
            {
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    $"Recalculo de DVH/DVV rechazado: {deSeguridad.Count} diferencia(s) en tablas de seguridad (" +
                    string.Join(", ", deSeguridad.Select(d => d.Tabla).Distinct()) + "). Solo se puede restaurar un backup.",
                    SeveridadBitacora.Critical);
                return ResultadoRecalculo.SeguridadAlterada;
            }

            // Sellar una tabla que no se pudo leer seria aprobar a ciegas lo que tenga:
            // se informa el error y se puede reintentar cuando la lectura funcione.
            var sinVerificar = diferencias.Where(d => d.Clase == ClaseDiferencia.NoVerificada).ToList();
            if (sinVerificar.Count > 0)
            {
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "Recalculo de DVH/DVV no realizado: no se pudieron leer " +
                    string.Join(", ", sinVerificar.Select(d => d.Tabla).Distinct()) + ". Reintentar.",
                    SeveridadBitacora.Warning);
                return ResultadoRecalculo.Error;
            }

            _creandoBaseline = true;
            try
            {
                // Cada tabla en su propia transaccion con el applock de la tabla: el
                // baseline no se cruza con una escritura en curso, y si falla a mitad
                // no deja la tabla con la mitad de los DVH nuevos y el DVV viejo.
                EscribirProtegido(() =>
                {
                    foreach (var u in _dalUsuario.Listar(incluirInactivos: true))
                        _dalUsuario.ActualizarDVH(u.Id, CalcularDVH(u));
                    RecalcularDVVUsuario();
                }, TablaUsuario);

                EscribirProtegido(() =>
                {
                    foreach (var c in _dalCliente.Listar(incluirInactivos: true))
                        _dalCliente.ActualizarDVH(c.Id, CalcularDVH(c));
                    RecalcularDVVCliente();
                    // DniHash se deriva del DNI con el certificado: si se regenero el
                    // certificado (o se toco a mano), se vuelve a calcular.
                    _dalCliente.RecalcularDniHash();
                }, TablaCliente);

                EscribirProtegido(() =>
                {
                    // Tambien las dadas de baja: el DVV se calcula con todas las filas.
                    foreach (var p in _dalPoliza.Listar(incluirRelaciones: false, incluirInactivas: true))
                        _dalPoliza.ActualizarDVH(p.Id, CalcularDVH(p));
                    RecalcularDVVPoliza();
                }, TablaPoliza);

                EscribirProtegido(() =>
                {
                    foreach (var v in _dalPolizaVersion.Listar())
                        _dalPolizaVersion.ActualizarDVH(v.Id, CalcularDVH(v));
                    RecalcularDVVPolizaVersion();
                }, TablaPolizaVersion);

                EscribirProtegido(() =>
                {
                    foreach (var c in _dalCotizacion.Listar(incluirRelaciones: false))
                        _dalCotizacion.ActualizarDVH(c.Id, CalcularDVH(c));
                    RecalcularDVVCotizacion();
                }, TablaCotizacion);

                EscribirProtegido(() =>
                {
                    foreach (var v in _dalVehiculo.Listar(incluirInactivos: true))
                        _dalVehiculo.ActualizarDVH(v.Id, CalcularDVH(v));
                    RecalcularDVVVehiculo();
                }, TablaVehiculo);

                EscribirProtegido(() =>
                {
                    foreach (var c in _dalPatente.ListarTodos(incluirInactivos: true))
                        _dalPatente.ActualizarDVH(c.Id, CalcularDVH(c));
                    RecalcularDVVComponente();
                }, TablaComponente);

                EscribirProtegido(() =>
                {
                    foreach (var v in _dalPatente.ListarVinculosFamilia())
                        _dalPatente.ActualizarDVHVinculo(v.FamiliaId, v.HijoId, CalcularDVH(v));
                    RecalcularDVVFamiliaHijo();
                }, TablaFamiliaHijo);

                EscribirProtegido(() =>
                {
                    foreach (var v in _dalUsuario.ListarVinculosComponente())
                        _dalUsuario.ActualizarDVHVinculo(v.UsuarioId, v.ComponenteId, CalcularDVH(v));
                    RecalcularDVVUsuarioComponente();
                }, TablaUsuarioComponente);

                // Tablas con DVH generico (catalogos, detalle, bitacora, idiomas).
                foreach (var tabla in DigitoVerificadorFila.TablasSelladas)
                    _dalDV.SellarTabla(tabla);

                // Poliza y PolizaVersion quedaron con el formato actual del DVH: si la
                // migracion de formato se habia rechazado, el webmaster acaba de
                // aceptar los datos como estan y no hay nada mas que migrar.
                // Al final: Configuracion tiene que estar ya sellada para aceptar la escritura.
                new DAL_Configuracion().Guardar(ClaveFormatoDvhPoliza, FormatoDvhPolizaActual, Auditoria.UsuarioActual());

                Verificar();  // refresca UltimasDiferencias (deberia quedar vacia)
                return ResultadoRecalculo.Realizado;
            }
            catch (SqlException ex)
            {
                Trace.TraceWarning("[VerificadorIntegridad.RecalcularTodo] " + ex.Message);
                return ResultadoRecalculo.Error;
            }
            finally { _creandoBaseline = false; }
        }

        // ---- Verificar integridad (lectura) ----
        // Devuelve descripciones de cada inconsistencia. Vacia = todo OK.
        // Si una fila no tiene DVH stored (primer boot), se siembra como baseline.
        public static List<DiferenciaIntegridad> Verificar()
        {
            var diffs = new List<DiferenciaIntegridad>();
            var completa = true;
            completa &= EnvolverEnTryCatch(() => VerificarUsuarios(diffs), diffs,    "VerificarUsuarios");
            completa &= EnvolverEnTryCatch(() => VerificarClientes(diffs), diffs,    "VerificarClientes");
            completa &= EnvolverEnTryCatch(() => VerificarPolizas(diffs), diffs,     "VerificarPolizas");
            completa &= EnvolverEnTryCatch(() => VerificarPolizaVersiones(diffs), diffs, "VerificarPolizaVersiones");
            completa &= EnvolverEnTryCatch(() => VerificarCotizaciones(diffs), diffs,"VerificarCotizaciones");
            completa &= EnvolverEnTryCatch(() => VerificarVehiculos(diffs), diffs,   "VerificarVehiculos");
            completa &= EnvolverEnTryCatch(() => VerificarComponentes(diffs), diffs, "VerificarComponentes");
            completa &= EnvolverEnTryCatch(() => VerificarVinculosFamilia(diffs), diffs,  "VerificarVinculosFamilia");
            completa &= EnvolverEnTryCatch(() => VerificarVinculosUsuario(diffs), diffs,  "VerificarVinculosUsuario");
            foreach (var tabla in DigitoVerificadorFila.TablasSelladas)
                completa &= EnvolverEnTryCatch(() => VerificarTablaSellada(tabla, diffs), diffs, "Verificar" + tabla);
            UltimasDiferencias = diffs.AsReadOnly();
            // RF-06: una diferencia nueva abre (o suma a) una incidencia de Integridad.
            BO_Incidencia.TrasVerificarIntegridad(UltimasDiferencias);
            // Si alguna tabla no se pudo verificar (error SQL, timeout del lock) el
            // resultado no se reutiliza: el proximo login vuelve a verificar.
            _ultimaVerificacion = completa ? DateTime.UtcNow : DateTime.MinValue;
            return diffs;
        }

        // ---- Verificacion en los puntos de paso frecuentes (login, dashboard) ----
        // La verificacion completa recorre todas las tablas y crece con la bitacora
        // (con 30.000 eventos, cada login tardaba ~6 s). En el login y el dashboard se
        // reutiliza la ultima verificacion si tiene menos de VigenciaVerificacion; si
        // vencio, se rehace, y si llegan varios logins juntos comparten una sola.
        // Las escrituras de la app mantienen DVH/DVV al dia, asi que lo que esto demora
        // es solo la deteccion de una manipulacion por fuera de la app (como mucho
        // VigenciaVerificacion). El arranque, Mantenimiento y RecalcularTodo siguen
        // llamando a Verificar() completo.
        public static readonly TimeSpan VigenciaVerificacion = TimeSpan.FromSeconds(60);
        private static readonly object _lockVerificacion = new object();
        private static DateTime _ultimaVerificacion = DateTime.MinValue;

        private static int _refrescando;

        // Para las paginas de una sesion abierta: si el resultado vencio, se rehace en
        // segundo plano y el pedido sigue con el ultimo resultado. Asi ningun usuario
        // espera la verificacion completa (~1 s) ni queda bloqueado detras de otro.
        // La deteccion de una manipulacion se demora, ademas de VigenciaVerificacion,
        // solo lo que tarda esa verificacion. Si todavia no hay un resultado completo
        // (arranque o una verificacion que fallo), se espera como antes.
        // El login sigue usando VerificarSiVencida (sincronico).
        public static IReadOnlyList<DiferenciaIntegridad> VerificarEnSegundoPlanoSiVencida()
        {
            if (_ultimaVerificacion == DateTime.MinValue) return VerificarSiVencida();
            if (DateTime.UtcNow - _ultimaVerificacion >= VigenciaVerificacion &&
                Interlocked.CompareExchange(ref _refrescando, 1, 0) == 0)
            {
                Task.Run(() =>
                {
                    try { VerificarSiVencida(); }
                    catch (Exception ex) { Trace.TraceError("[VerificadorIntegridad] verificacion en segundo plano: " + ex); }
                    finally { Interlocked.Exchange(ref _refrescando, 0); }
                });
            }
            return UltimasDiferencias;
        }

        public static IReadOnlyList<DiferenciaIntegridad> VerificarSiVencida()
        {
            lock (_lockVerificacion)
            {
                if (DateTime.UtcNow - _ultimaVerificacion < VigenciaVerificacion)
                    return UltimasDiferencias;
                return Verificar();
            }
        }

        // Devuelve false si la verificacion de esa tabla no se pudo completar.
        // Una tabla que no se pudo leer NO cuenta como sana: se informa como
        // diferencia. Si no, alcanzaba con hacer fallar la consulta (un bloqueo, un
        // timeout) para que una manipulacion pasara por alto. Como el resultado
        // incompleto no se reutiliza, el proximo pedido vuelve a verificar y un
        // error pasajero se limpia solo.
        // Se atrapa cualquier excepcion, no solo las de SQL: un dato que no se puede
        // convertir (un TipoEndoso que no existe, un texto donde va un numero) cortaba
        // la verificacion entera, y con ella todos los logins y el arranque del sitio.
        private static bool EnvolverEnTryCatch(Action accion, List<DiferenciaIntegridad> diffs, string contexto)
        {
            try { accion(); return true; }
            catch (Exception ex)
            {
                Trace.TraceError($"[VerificadorIntegridad.{contexto}] " + ex);
                diffs.Add(new DiferenciaIntegridad
                {
                    Tabla = contexto.StartsWith("Verificar") ? contexto.Substring("Verificar".Length) : contexto,
                    Fila = "",
                    Clase = ClaseDiferencia.NoVerificada
                });
                return false;
            }
        }

        private static void VerificarUsuarios(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaUsuario,
                diffs:           diffs,
                filas:           LeerConDvv(TablaUsuario, () => _dalUsuario.Listar(incluirInactivos: true), out var dvv),
                calcularDVH:     usuario => CalcularDVH(usuario),
                leerDVHGuardado: usuario => usuario.DVH,
                describirFila:   usuario => $"#{usuario.Id} {usuario.NombreUsuario}",
                leerClaveOrden:  usuario => Clave(usuario.Id),
                dvvGuardado:     dvv);
        }

        private static void VerificarClientes(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaCliente,
                diffs:           diffs,
                filas:           LeerConDvv(TablaCliente, () => _dalCliente.Listar(incluirInactivos: true), out var dvv),
                calcularDVH:     cliente => CalcularDVH(cliente),
                leerDVHGuardado: cliente => cliente.DVH,
                describirFila:   cliente => $"#{cliente.Id} {cliente.Dni}",
                leerClaveOrden:  cliente => Clave(cliente.Id),
                dvvGuardado:     dvv);

            // DniHash no entra al DVH (no es un dato de la entidad, se deriva del DNI):
            // se controla que corresponda al DNI. Si alguien lo cambiara, la busqueda por
            // DNI devolveria otro cliente.
            foreach (var id in _dalCliente.ListarIdsConDniHashInvalido())
                diffs.Add(new DiferenciaIntegridad
                {
                    Tabla = TablaCliente, Fila = $"#{id} DniHash",
                    Clase = ClaseDiferencia.DvhDistinto
                });
        }

        private static void VerificarPolizas(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaPoliza,
                diffs:           diffs,
                // Todas las filas, tambien las dadas de baja: el DVV guardado se calcula
                // con todas (RecalcularDVVPoliza). Antes se verificaban solo las activas y
                // una sola poliza con Activo = 0 dejaba el DVV distinto para siempre: el
                // sistema quedaba en mantenimiento y ni Recalcular lo arreglaba.
                filas:           LeerConDvv(TablaPoliza, () => _dalPoliza.Listar(incluirRelaciones: false, incluirInactivas: true), out var dvv),
                calcularDVH:     poliza => CalcularDVH(poliza),
                leerDVHGuardado: poliza => poliza.DVH,
                describirFila:   poliza => $"#{poliza.Id} {poliza.NumeroPoliza}",
                leerClaveOrden:  poliza => Clave(poliza.Id),
                dvvGuardado:     dvv);
        }

        private static void VerificarPolizaVersiones(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaPolizaVersion,
                diffs:           diffs,
                filas:           LeerConDvv(TablaPolizaVersion, () => _dalPolizaVersion.Listar(), out var dvv),
                calcularDVH:     version => CalcularDVH(version),
                leerDVHGuardado: version => version.DVH,
                describirFila:   version => $"#{version.Id} póliza {version.PolizaId} rev {version.NumeroRevision}",
                leerClaveOrden:  version => Clave(version.Id),
                dvvGuardado:     dvv);
        }

        private static void VerificarCotizaciones(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaCotizacion,
                diffs:           diffs,
                filas:           LeerConDvv(TablaCotizacion, () => _dalCotizacion.Listar(incluirRelaciones: false), out var dvv),
                calcularDVH:     cotizacion => CalcularDVH(cotizacion),
                leerDVHGuardado: cotizacion => cotizacion.DVH,
                describirFila:   cotizacion => $"#{cotizacion.Id} {cotizacion.NumeroCotizacion}",
                leerClaveOrden:  cotizacion => Clave(cotizacion.Id),
                dvvGuardado:     dvv);
        }

        private static void VerificarVehiculos(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaVehiculo,
                diffs:           diffs,
                filas:           LeerConDvv(TablaVehiculo, () => _dalVehiculo.Listar(incluirInactivos: true), out var dvv),
                calcularDVH:     vehiculo => CalcularDVH(vehiculo),
                leerDVHGuardado: vehiculo => vehiculo.DVH,
                describirFila:   vehiculo => $"#{vehiculo.Id} {vehiculo.Patente}",
                leerClaveOrden:  vehiculo => Clave(vehiculo.Id),
                dvvGuardado:     dvv);
        }

        private static void VerificarComponentes(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaComponente,
                diffs:           diffs,
                filas:           LeerConDvv(TablaComponente, () => _dalPatente.ListarTodos(incluirInactivos: true), out var dvv),
                calcularDVH:     componente => CalcularDVH(componente),
                leerDVHGuardado: componente => componente.DVH,
                describirFila:   componente => $"#{componente.Id} {componente.TipoComponente} {componente.Nombre}",
                leerClaveOrden:  componente => Clave(componente.Id),
                dvvGuardado:     dvv);
        }

        private static void VerificarVinculosFamilia(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaFamiliaHijo,
                diffs:           diffs,
                filas:           LeerConDvv(TablaFamiliaHijo, () => _dalPatente.ListarVinculosFamilia(), out var dvv),
                calcularDVH:     vinculo => CalcularDVH(vinculo),
                leerDVHGuardado: vinculo => vinculo.DVH,
                describirFila:   vinculo => $"familia #{vinculo.FamiliaId} -> componente #{vinculo.HijoId}",
                leerClaveOrden:  vinculo => vinculo.ClaveOrden,
                dvvGuardado:     dvv);
        }

        private static void VerificarVinculosUsuario(List<DiferenciaIntegridad> diffs)
        {
            VerificarTabla(
                tabla:           TablaUsuarioComponente,
                diffs:           diffs,
                filas:           LeerConDvv(TablaUsuarioComponente, () => _dalUsuario.ListarVinculosComponente(), out var dvv),
                calcularDVH:     vinculo => CalcularDVH(vinculo),
                leerDVHGuardado: vinculo => vinculo.DVH,
                describirFila:   vinculo => $"usuario #{vinculo.UsuarioId} -> componente #{vinculo.ComponenteId}",
                leerClaveOrden:  vinculo => vinculo.ClaveOrden,
                dvvGuardado:     dvv);
        }

        // Filas + DVV de una tabla con DVH propio leidos juntos (SNAPSHOT o lock
        // compartido de la tabla, ver DAL_DigitoVerificador.LeerConsistente). Antes se
        // leian por separado y una escritura confirmada en el medio daba un DVV
        // distinto falso.
        private static List<T> LeerConDvv<T>(string tabla, Func<List<T>> listar, out string dvv)
        {
            string dvvLeido = null;
            var filas = _dalDV.LeerConsistente(tabla, () =>
            {
                var resultado = listar();
                dvvLeido = _dalDV.ObtenerDVV(tabla);
                return resultado;
            });
            dvv = dvvLeido;
            return filas;
        }

        // Tablas con DVH generico: el DAL ya devuelve, por fila, el DVH guardado y el
        // recalculado sobre los datos actuales (ver DigitoVerificadorFila).
        private static void VerificarTablaSellada(string tabla, List<DiferenciaIntegridad> diffs)
        {
            var filas = _dalDV.ListarFilas(tabla, out var dvv);
            VerificarTabla(
                tabla:           tabla,
                diffs:           diffs,
                filas:           filas,
                calcularDVH:     fila => fila.DvhCalculado,
                leerDVHGuardado: fila => fila.DvhGuardado,
                describirFila:   fila => $"#{fila.Id}",
                leerClaveOrden:  fila => Clave(fila.Id),
                dvvGuardado:     dvv);
        }

        // Verificacion generica de SOLO LECTURA: itera filas, compara DVH stored vs
        // calculado y luego el DVV agregado. NO escribe: el sembrado de baseline es
        // responsabilidad exclusiva de RecalcularTodo() (que invoca el webmaster).
        // Antes esta funcion re-sembraba el DVH ante un DVH null y sobrescribia el
        // DVV — eso permitia enmascarar una manipulacion poniendo el DVH en NULL, y
        // se ejecutaba incluso desde el login anonimo. Ahora un DVH faltante o
        // distinto es una inconsistencia a reportar, no algo a auto-reparar.
        // Es generica en T (el tipo de entidad) para no castear: cada Verificar*
        // le pasa las funciones que saben leer/calcular los datos de SU entidad.
        private static void VerificarTabla<T>(
            string tabla,
            List<DiferenciaIntegridad> diffs,
            List<T> filas,
            Func<T, string> calcularDVH,
            Func<T, string> leerDVHGuardado,
            Func<T, string> describirFila,
            Func<T, string> leerClaveOrden,
            string dvvGuardado = null)
        {
            // Forzar el mismo orden que usa el DAL al leer los DVH almacenados
            // (ORDER BY Id, o FamiliaId+HijoId en las tablas de vinculo). Sin
            // esto, los DAL.Listar() de cada entidad usan ORDER BY ad-hoc para
            // la UI (NombreUsuario, Apellido, FechaInicio DESC, etc) y la
            // concatenacion de DVHs sale en orden distinto al del agregado
            // stored, dando DVV mismatch falso positivo.
            filas = filas.OrderBy(leerClaveOrden, StringComparer.Ordinal).ToList();

            var dvhsActuales = new List<string>();

            foreach (var fila in filas)
            {
                var dvhActual = calcularDVH(fila);
                var dvhStored = leerDVHGuardado(fila);
                if (string.IsNullOrEmpty(dvhStored))
                    diffs.Add(new DiferenciaIntegridad
                    {
                        Tabla = tabla, Fila = describirFila(fila),
                        Clase = ClaseDiferencia.DvhFaltante
                    });
                else if (dvhStored != dvhActual)
                    diffs.Add(new DiferenciaIntegridad
                    {
                        Tabla = tabla, Fila = describirFila(fila),
                        Clase = ClaseDiferencia.DvhDistinto,
                        Stored = dvhStored, Actual = dvhActual
                    });
                dvhsActuales.Add(dvhActual);
            }

            // Las tablas selladas traen el DVV leido junto con sus filas (mismo lock).
            var dvvStored = dvvGuardado ?? _dalDV.ObtenerDVV(tabla);
            if (string.IsNullOrEmpty(dvvStored))
            {
                // Siempre es una diferencia, tambien con la tabla vacia: todas reciben su DVV
                // al arrancar (SembrarDvvTablasVacias). Si falta, alguien borro la fila de
                // DigitoVerificador para evadir la deteccion.
                diffs.Add(new DiferenciaIntegridad { Tabla = tabla, Clase = ClaseDiferencia.DvvFaltante });
                return;
            }

            // Las tablas con DVH generico guardan el DVV encadenado ("v2:..."); las demas,
            // y una tabla generica todavia sin convertir, el SHA-256 de los DVH concatenados.
            var dvvActual = DigitoVerificadorFila.EsEncadenado(dvvStored)
                ? DigitoVerificadorFila.DvvEncadenado(dvhsActuales)
                : CalcularDVV(dvhsActuales);
            if (dvvStored != dvvActual)
                diffs.Add(new DiferenciaIntegridad
                {
                    Tabla = tabla, Clase = ClaseDiferencia.DvvDistinto,
                    Stored = dvvStored, Actual = dvvActual
                });
        }
    }

    // Resultado de VerificadorIntegridad.MigrarFormatoDvhPoliza.
    public enum ResultadoMigracionDvh
    {
        YaVigente,  // la base ya tenia (o nacio con) el formato actual: a lo sumo se marco
        Migrada,    // filas del formato anterior re-selladas con el actual
        Rechazada   // alguna fila o DVV no cierra: no se toco nada
    }

    // Resultado de VerificadorIntegridad.RecalcularTodo.
    public enum ResultadoRecalculo
    {
        Realizado,          // baseline recalculado (puede quedar algo si fallo la lectura)
        SinPermiso,         // el actor no tiene WEBMASTER verificado (o no hay sesion)
        SeguridadAlterada,  // diferencias en Usuario/Componente/FamiliaHijo/UsuarioComponente: solo restore
        Error               // error de SQL a mitad del recalculo
    }

    // Tipo de inconsistencia detectada por VerificadorIntegridad.
    public enum ClaseDiferencia
    {
        DvhFaltante,   // la fila no tiene DVH almacenado (posible borrado del digito)
        DvhDistinto,   // el DVH de la fila no coincide: la fila fue modificada
        DvvFaltante,   // falta el DVV agregado de la tabla (aunque este vacia)
        DvvDistinto,   // el DVV agregado de la tabla no coincide
        NoVerificada   // la tabla no se pudo leer (error SQL o dato ilegible): no se la da por sana
    }

    // Una inconsistencia de integridad concreta. Reemplaza al string suelto para
    // que la UI muestre tabla/fila/problema en lenguaje claro, sin perder el
    // detalle tecnico (Stored/Actual) ni la descripcion textual (ToString) que
    // siguen consumiendo Global.asax y la bitacora.
    public class DiferenciaIntegridad
    {
        public string Tabla { get; set; }
        public string Fila { get; set; }     // ej "#5 admin"; vacio para el agregado DVV
        public ClaseDiferencia Clase { get; set; }
        public string Stored { get; set; }   // valor almacenado (DVH/DVV), solo en *Distinto
        public string Actual { get; set; }   // valor recalculado, solo en *Distinto

        public bool EsAgregado => Clase == ClaseDiferencia.DvvFaltante || Clase == ClaseDiferencia.DvvDistinto
                               || Clase == ClaseDiferencia.NoVerificada;

        // Donde ocurrio, legible: "Usuario #5 admin" o "Cliente (toda la tabla)".
        // Ubicacion y Problema se traducen al leerlos (el resultado de la
        // verificacion se cachea y lo pueden mostrar usuarios con otro idioma).
        public string Ubicacion => EsAgregado ? Textos.T("INTEGRIDAD_TODA_LA_TABLA", Tabla) : $"{Tabla} {Fila}";

        // Que paso, en lenguaje de usuario, sin hashes.
        public string Problema
        {
            get
            {
                switch (Clase)
                {
                    case ClaseDiferencia.DvhFaltante: return Textos.T("INTEGRIDAD_DVH_FALTANTE");
                    case ClaseDiferencia.DvhDistinto: return Textos.T("INTEGRIDAD_DVH_DISTINTO");
                    case ClaseDiferencia.DvvFaltante: return Textos.T("INTEGRIDAD_DVV_FALTANTE");
                    case ClaseDiferencia.DvvDistinto: return Textos.T("INTEGRIDAD_DVV_DISTINTO");
                    case ClaseDiferencia.NoVerificada: return Textos.T("INTEGRIDAD_NO_VERIFICADA");
                    default: return Textos.T("INTEGRIDAD_INCONSISTENCIA");
                }
            }
        }

        // Descripcion tecnica original (la que se logueaba como string suelto).
        public string Descripcion
        {
            get
            {
                switch (Clase)
                {
                    case ClaseDiferencia.DvhFaltante: return $"DVH {Tabla} {Fila}: falta DVH almacenado";
                    case ClaseDiferencia.DvhDistinto: return $"DVH {Tabla} {Fila}: stored={Stored} actual={Actual}";
                    case ClaseDiferencia.DvvFaltante: return $"DVV {Tabla} (agregado): falta el registro (posible manipulacion)";
                    case ClaseDiferencia.DvvDistinto: return $"DVV {Tabla} (agregado): stored={Stored} actual={Actual}";
                    case ClaseDiferencia.NoVerificada: return $"{Tabla}: no se pudo verificar (error al leer la tabla)";
                    default: return $"{Tabla}: inconsistencia";
                }
            }
        }

        public override string ToString() => Descripcion;
    }
}
