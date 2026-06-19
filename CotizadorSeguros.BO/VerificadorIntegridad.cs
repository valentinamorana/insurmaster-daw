using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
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

        public const string TablaUsuario = "Usuario";
        public const string TablaCliente = "Cliente";
        public const string TablaPoliza = "Poliza";
        public const string TablaPolizaVersion = "PolizaVersion";
        public const string TablaCotizacion = "Cotizacion";
        public const string TablaVehiculo = "Vehiculo";

        public static IReadOnlyList<string> UltimasDiferencias { get; private set; } = new List<string>();

        // El sistema esta comprometido si la ultima verificacion encontro inconsistencias.
        // Lo consume el lockdown de mantenimiento (Global.asax / Mantenimiento.aspx).
        public static bool Comprometido => UltimasDiferencias.Count > 0;

        public static string CalcularDVH(params object[] campos)
        {
            var sb = new StringBuilder();
            foreach (var c in campos)
            {
                sb.Append(c?.ToString() ?? "");
                sb.Append('|');
            }
            return Sha256Hex(sb.ToString());
        }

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
        public static string CalcularDVH(Usuario u) => CalcularDVH(
            u.Id, u.NombreUsuario, u.Email, u.PasswordHash,
            u.Bloqueado, u.Activo);

        public static string CalcularDVH(Cliente c) => CalcularDVH(
            c.Id, c.Dni, c.Nombre, c.Apellido,
            c.FechaNacimiento.ToString("yyyyMMdd"),
            c.AntecedentesNegativos, c.CantidadSiniestros, c.Activo);

        public static string CalcularDVH(Poliza p) => CalcularDVH(
            p.Id, p.NumeroPoliza, p.CotizacionId, p.ClienteId,
            p.ProductoId, p.TipoCoberturaId,
            p.FechaInicio.ToString("yyyyMMdd"), p.FechaFin.ToString("yyyyMMdd"),
            p.Prima, (int)p.Estado, p.FormaPago, p.EstadoPago, p.Activo);

        public static string CalcularDVH(Cotizacion c) => CalcularDVH(
            c.Id, c.NumeroCotizacion, c.ClienteId, c.ProductoId, c.TipoCoberturaId,
            c.VigenciaMeses, c.VigenteHasta.ToString("yyyyMMdd"),
            c.PrimaBase, c.FactorClienteTotal, c.MontoDescuentos, c.PrimaFinal,
            (int)c.Estado, c.Activo);

        public static string CalcularDVH(PolizaVersion v) => CalcularDVH(
            v.Id, v.PolizaId, v.NumeroRevision, (int)v.TipoEndoso,
            v.FechaVigencia.ToString("yyyyMMdd"), v.TipoCoberturaId,
            v.Prima, v.PrimaAjuste, (int)v.Estado,
            v.FechaInicio.ToString("yyyyMMdd"), v.FechaFin.ToString("yyyyMMdd"));

        public static string CalcularDVH(Vehiculo v) => CalcularDVH(
            v.Id, v.ClienteId, v.Patente, v.Marca, v.Modelo, v.AnioFabricacion,
            v.NumeroMotor, v.NumeroChasis, v.TipoVehiculo,
            v.ValorMercado, v.ValorAsegurado, v.Validado, v.Activo);

        // ---- Refrescar el DVV agregado de una tabla ----
        public static void RecalcularDVVUsuario()    => RecalcularDVV(TablaUsuario,    () => _dalUsuario.ListarDVH());
        public static void RecalcularDVVCliente()    => RecalcularDVV(TablaCliente,    () => _dalCliente.ListarDVH());
        public static void RecalcularDVVPoliza()        => RecalcularDVV(TablaPoliza,        () => _dalPoliza.ListarDVH());
        public static void RecalcularDVVPolizaVersion() => RecalcularDVV(TablaPolizaVersion, () => _dalPolizaVersion.ListarDVH());
        public static void RecalcularDVVCotizacion()    => RecalcularDVV(TablaCotizacion,    () => _dalCotizacion.ListarDVH());
        public static void RecalcularDVVVehiculo()   => RecalcularDVV(TablaVehiculo,   () => _dalVehiculo.ListarDVH());

        private static void RecalcularDVV(string tabla, Func<List<string>> obtenerDvhs)
        {
            try { _dalDV.GuardarDVV(tabla, CalcularDVV(obtenerDvhs())); }
            catch (SqlException ex) { Trace.TraceWarning($"[VerificadorIntegridad.RecalcularDVV {tabla}] " + ex.Message); }
        }

        // ---- Reset baseline completo: recalcula DVH de cada fila y DVV agregado ----
        // Lo invoca el webmaster desde el dashboard cuando audito los cambios y
        // confirma que los datos actuales son correctos.
        public static void RecalcularTodo()
        {
            try
            {
                foreach (var u in _dalUsuario.Listar(incluirInactivos: true))
                    _dalUsuario.ActualizarDVH(u.Id, CalcularDVH(u));
                RecalcularDVVUsuario();

                foreach (var c in _dalCliente.Listar(incluirInactivos: true))
                    _dalCliente.ActualizarDVH(c.Id, CalcularDVH(c));
                RecalcularDVVCliente();

                foreach (var p in _dalPoliza.Listar(incluirRelaciones: false))
                    _dalPoliza.ActualizarDVH(p.Id, CalcularDVH(p));
                RecalcularDVVPoliza();

                foreach (var v in _dalPolizaVersion.Listar())
                    _dalPolizaVersion.ActualizarDVH(v.Id, CalcularDVH(v));
                RecalcularDVVPolizaVersion();

                foreach (var c in _dalCotizacion.Listar(incluirRelaciones: false))
                    _dalCotizacion.ActualizarDVH(c.Id, CalcularDVH(c));
                RecalcularDVVCotizacion();

                foreach (var v in _dalVehiculo.Listar(incluirInactivos: true))
                    _dalVehiculo.ActualizarDVH(v.Id, CalcularDVH(v));
                RecalcularDVVVehiculo();

                Verificar();  // refresca UltimasDiferencias (deberia quedar vacia)
            }
            catch (SqlException ex) { Trace.TraceWarning("[VerificadorIntegridad.RecalcularTodo] " + ex.Message); }
        }

        // ---- Verificar integridad (lectura) ----
        // Devuelve descripciones de cada inconsistencia. Vacia = todo OK.
        // Si una fila no tiene DVH stored (primer boot), se siembra como baseline.
        public static List<string> Verificar()
        {
            var diffs = new List<string>();
            EnvolverEnTryCatch(() => VerificarUsuarios(diffs),    "VerificarUsuarios");
            EnvolverEnTryCatch(() => VerificarClientes(diffs),    "VerificarClientes");
            EnvolverEnTryCatch(() => VerificarPolizas(diffs),     "VerificarPolizas");
            EnvolverEnTryCatch(() => VerificarPolizaVersiones(diffs), "VerificarPolizaVersiones");
            EnvolverEnTryCatch(() => VerificarCotizaciones(diffs),"VerificarCotizaciones");
            EnvolverEnTryCatch(() => VerificarVehiculos(diffs),   "VerificarVehiculos");
            UltimasDiferencias = diffs.AsReadOnly();
            return diffs;
        }

        private static void EnvolverEnTryCatch(Action accion, string contexto)
        {
            try { accion(); }
            catch (SqlException ex) { Trace.TraceWarning($"[VerificadorIntegridad.{contexto}] " + ex.Message); }
        }

        private static void VerificarUsuarios(List<string> diffs)
        {
            VerificarTabla(
                tabla:           TablaUsuario,
                diffs:           diffs,
                filas:           _dalUsuario.Listar(incluirInactivos: true),
                calcularDVH:     usuario => CalcularDVH(usuario),
                leerDVHGuardado: usuario => usuario.DVH,
                describirFila:   usuario => $"#{usuario.Id} {usuario.NombreUsuario}",
                leerId:          usuario => usuario.Id);
        }

        private static void VerificarClientes(List<string> diffs)
        {
            VerificarTabla(
                tabla:           TablaCliente,
                diffs:           diffs,
                filas:           _dalCliente.Listar(incluirInactivos: true),
                calcularDVH:     cliente => CalcularDVH(cliente),
                leerDVHGuardado: cliente => cliente.DVH,
                describirFila:   cliente => $"#{cliente.Id} {cliente.Dni}",
                leerId:          cliente => cliente.Id);
        }

        private static void VerificarPolizas(List<string> diffs)
        {
            VerificarTabla(
                tabla:           TablaPoliza,
                diffs:           diffs,
                filas:           _dalPoliza.Listar(incluirRelaciones: false),
                calcularDVH:     poliza => CalcularDVH(poliza),
                leerDVHGuardado: poliza => poliza.DVH,
                describirFila:   poliza => $"#{poliza.Id} {poliza.NumeroPoliza}",
                leerId:          poliza => poliza.Id);
        }

        private static void VerificarPolizaVersiones(List<string> diffs)
        {
            VerificarTabla(
                tabla:           TablaPolizaVersion,
                diffs:           diffs,
                filas:           _dalPolizaVersion.Listar(),
                calcularDVH:     version => CalcularDVH(version),
                leerDVHGuardado: version => version.DVH,
                describirFila:   version => $"#{version.Id} poliza {version.PolizaId} rev {version.NumeroRevision}",
                leerId:          version => version.Id);
        }

        private static void VerificarCotizaciones(List<string> diffs)
        {
            VerificarTabla(
                tabla:           TablaCotizacion,
                diffs:           diffs,
                filas:           _dalCotizacion.Listar(incluirRelaciones: false),
                calcularDVH:     cotizacion => CalcularDVH(cotizacion),
                leerDVHGuardado: cotizacion => cotizacion.DVH,
                describirFila:   cotizacion => $"#{cotizacion.Id} {cotizacion.NumeroCotizacion}",
                leerId:          cotizacion => cotizacion.Id);
        }

        private static void VerificarVehiculos(List<string> diffs)
        {
            VerificarTabla(
                tabla:           TablaVehiculo,
                diffs:           diffs,
                filas:           _dalVehiculo.Listar(incluirInactivos: true),
                calcularDVH:     vehiculo => CalcularDVH(vehiculo),
                leerDVHGuardado: vehiculo => vehiculo.DVH,
                describirFila:   vehiculo => $"#{vehiculo.Id} {vehiculo.Patente}",
                leerId:          vehiculo => vehiculo.Id);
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
            List<string> diffs,
            List<T> filas,
            Func<T, string> calcularDVH,
            Func<T, string> leerDVHGuardado,
            Func<T, string> describirFila,
            Func<T, int> leerId)
        {
            // Forzar orden por Id — coincide con DAL.ListarDVH() que tambien
            // ordena por Id. Sin esto, los DAL.Listar() de cada entidad usan
            // ORDER BY ad-hoc para la UI (NombreUsuario, Apellido, FechaInicio
            // DESC, etc) y la concatenacion de DVHs sale en orden distinto al
            // del agregado stored, dando DVV mismatch falso positivo.
            filas = filas.OrderBy(leerId).ToList();

            var dvhsActuales = new List<string>();

            foreach (var fila in filas)
            {
                var dvhActual = calcularDVH(fila);
                var dvhStored = leerDVHGuardado(fila);
                if (string.IsNullOrEmpty(dvhStored))
                    diffs.Add($"DVH {tabla} {describirFila(fila)}: falta DVH almacenado");
                else if (dvhStored != dvhActual)
                    diffs.Add($"DVH {tabla} {describirFila(fila)}: stored={dvhStored} actual={dvhActual}");
                dvhsActuales.Add(dvhActual);
            }

            var dvvStored = _dalDV.ObtenerDVV(tabla);
            if (string.IsNullOrEmpty(dvvStored))
            {
                // Distinguir dos casos de DVV ausente:
                //  - Primer arranque, antes del baseline: ninguna fila tiene DVH todavia.
                //    No es inconsistencia (se inicializa via RecalcularTodo).
                //  - Ya habia baseline (hay filas con DVH sembrado) pero el registro DVV
                //    desaparecio: alguien borro la fila de DigitoVerificador para evadir
                //    la deteccion. Eso SI es manipulacion y hay que reportarlo.
                var habiaBaseline = filas.Any(f => !string.IsNullOrEmpty(leerDVHGuardado(f)));
                if (habiaBaseline)
                    diffs.Add($"DVV {tabla} (agregado): falta el registro (posible manipulacion)");
                return;
            }

            var dvvActual = CalcularDVV(dvhsActuales);
            if (dvvStored != dvvActual)
                diffs.Add($"DVV {tabla} (agregado): stored={dvvStored} actual={dvvActual}");
        }
    }
}
