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
        private static readonly DAL_Cotizacion _dalCotizacion = new DAL_Cotizacion();
        private static readonly DAL_Vehiculo _dalVehiculo = new DAL_Vehiculo();

        public const string TablaUsuario = "Usuario";
        public const string TablaCliente = "Cliente";
        public const string TablaPoliza = "Poliza";
        public const string TablaCotizacion = "Cotizacion";
        public const string TablaVehiculo = "Vehiculo";

        public static IReadOnlyList<string> UltimasDiferencias { get; private set; } = new List<string>();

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
        public static string CalcularDVH(Usuario u) => CalcularDVH(
            u.Id, u.NombreUsuario, u.Email, u.PasswordHash,
            u.Bloqueado, u.IntentosFallidos, u.Activo);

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

        public static string CalcularDVH(Vehiculo v) => CalcularDVH(
            v.Id, v.ClienteId, v.Patente, v.Marca, v.Modelo, v.AnioFabricacion,
            v.NumeroMotor, v.NumeroChasis, v.TipoVehiculo,
            v.ValorMercado, v.ValorAsegurado, v.Validado, v.Activo);

        // ---- Refrescar el DVV agregado de una tabla ----
        public static void RecalcularDVVUsuario()    => RecalcularDVV(TablaUsuario,    () => _dalUsuario.ListarDVH());
        public static void RecalcularDVVCliente()    => RecalcularDVV(TablaCliente,    () => _dalCliente.ListarDVH());
        public static void RecalcularDVVPoliza()     => RecalcularDVV(TablaPoliza,     () => _dalPoliza.ListarDVH());
        public static void RecalcularDVVCotizacion() => RecalcularDVV(TablaCotizacion, () => _dalCotizacion.ListarDVH());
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
            var lista = _dalUsuario.Listar(incluirInactivos: true);
            VerificarTabla(TablaUsuario, diffs,
                lista.Cast<object>().ToList(),
                e => CalcularDVH((Usuario)e),
                e => ((Usuario)e).DVH,
                e => { var u = (Usuario)e; return $"#{u.Id} {u.NombreUsuario}"; },
                (id, dvh) => _dalUsuario.ActualizarDVH(id, dvh),
                e => ((Usuario)e).Id);
        }

        private static void VerificarClientes(List<string> diffs)
        {
            var lista = _dalCliente.Listar(incluirInactivos: true);
            VerificarTabla(TablaCliente, diffs,
                lista.Cast<object>().ToList(),
                e => CalcularDVH((Cliente)e),
                e => ((Cliente)e).DVH,
                e => { var c = (Cliente)e; return $"#{c.Id} {c.Dni}"; },
                (id, dvh) => _dalCliente.ActualizarDVH(id, dvh),
                e => ((Cliente)e).Id);
        }

        private static void VerificarPolizas(List<string> diffs)
        {
            var lista = _dalPoliza.Listar(incluirRelaciones: false);
            VerificarTabla(TablaPoliza, diffs,
                lista.Cast<object>().ToList(),
                e => CalcularDVH((Poliza)e),
                e => ((Poliza)e).DVH,
                e => { var p = (Poliza)e; return $"#{p.Id} {p.NumeroPoliza}"; },
                (id, dvh) => _dalPoliza.ActualizarDVH(id, dvh),
                e => ((Poliza)e).Id);
        }

        private static void VerificarCotizaciones(List<string> diffs)
        {
            var lista = _dalCotizacion.Listar(incluirRelaciones: false);
            VerificarTabla(TablaCotizacion, diffs,
                lista.Cast<object>().ToList(),
                e => CalcularDVH((Cotizacion)e),
                e => ((Cotizacion)e).DVH,
                e => { var c = (Cotizacion)e; return $"#{c.Id} {c.NumeroCotizacion}"; },
                (id, dvh) => _dalCotizacion.ActualizarDVH(id, dvh),
                e => ((Cotizacion)e).Id);
        }

        private static void VerificarVehiculos(List<string> diffs)
        {
            var lista = _dalVehiculo.Listar(incluirInactivos: true);
            VerificarTabla(TablaVehiculo, diffs,
                lista.Cast<object>().ToList(),
                e => CalcularDVH((Vehiculo)e),
                e => ((Vehiculo)e).DVH,
                e => { var v = (Vehiculo)e; return $"#{v.Id} {v.Patente}"; },
                (id, dvh) => _dalVehiculo.ActualizarDVH(id, dvh),
                e => ((Vehiculo)e).Id);
        }

        // Verificacion generica: itera filas, compara DVH stored vs calculado,
        // siembra baseline si null, luego compara DVV agregado.
        private static void VerificarTabla(string tabla, List<string> diffs,
                                           List<object> filas,
                                           Func<object, string> calcDVH,
                                           Func<object, string> getDVH,
                                           Func<object, string> describirFila,
                                           Action<int, string> persistirDVH,
                                           Func<object, int> getId)
        {
            // Forzar orden por Id — coincide con DAL.ListarDVH() que tambien
            // ordena por Id. Sin esto, los DAL.Listar() de cada entidad usan
            // ORDER BY ad-hoc para la UI (NombreUsuario, Apellido, FechaInicio
            // DESC, etc) y la concatenacion de DVHs sale en orden distinto al
            // del agregado stored, dando DVV mismatch falso positivo.
            filas = filas.OrderBy(getId).ToList();

            bool sembroBaseline = false;
            var dvhsActuales = new List<string>();

            foreach (var fila in filas)
            {
                var dvhActual = calcDVH(fila);
                var dvhStored = getDVH(fila);
                if (string.IsNullOrEmpty(dvhStored))
                {
                    persistirDVH(getId(fila), dvhActual);
                    sembroBaseline = true;
                }
                else if (dvhStored != dvhActual)
                {
                    diffs.Add($"DVH {tabla} {describirFila(fila)}: stored={dvhStored} actual={dvhActual}");
                }
                dvhsActuales.Add(dvhActual);
            }

            var dvvActual = CalcularDVV(dvhsActuales);
            var dvvStored = _dalDV.ObtenerDVV(tabla);
            if (string.IsNullOrEmpty(dvvStored) || sembroBaseline)
            {
                _dalDV.GuardarDVV(tabla, dvvActual);
            }
            else if (dvvStored != dvvActual)
            {
                diffs.Add($"DVV {tabla} (agregado): stored={dvvStored} actual={dvvActual}");
            }
        }
    }
}
