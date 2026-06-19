using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CotizadorSeguros.DAL
{
    public abstract class BaseDAL
    {
        // Cadena de conexion embebida como constante (decision del proyecto).
        private const string CadenaConexionEmbebida =
            "Server=servidor.example.com,1433;Database=CotizadorSeguros;User Id=sa;Password=<PASSWORD>;TrustServerCertificate=True;Encrypt=False";

        // Unidad de trabajo ambiental (por hilo): si esta seteada, TODOS los DAL del
        // hilo comparten su conexion + transaccion, haciendo atomica una operacion de
        // negocio multi-tabla (ej. BO_Poliza.Emitir). Ver UnidadDeTrabajo.
        // Nota: asume procesamiento sincronico por request (WebForms). No usar con
        // codigo async que salte de hilo dentro del alcance de la unidad de trabajo.
        [ThreadStatic] private static UnidadDeTrabajo _ambito;
        internal static UnidadDeTrabajo AmbitoActual => _ambito;
        internal static void EstablecerAmbito(UnidadDeTrabajo uow) => _ambito = uow;
        internal static void LimpiarAmbito(UnidadDeTrabajo uow) { if (_ambito == uow) _ambito = null; }

        private SqlConnection _conexionTransaccion;
        private SqlTransaction _transaccion;

        internal static string CadenaConexionGlobal => CadenaConexionEmbebida;

        protected string CadenaConexion => CadenaConexionGlobal;

        public bool EnTransaccion => _ambito != null || _transaccion != null;

        public void IniciarTransaccion()
        {
            // Si hay una unidad de trabajo ambiental, este DAL participa de ella en
            // vez de abrir una transaccion propia (que quedaria aislada).
            if (_ambito != null) return;

            if (_transaccion != null)
                throw new InvalidOperationException("Ya hay una transaccion activa.");

            _conexionTransaccion = new SqlConnection(CadenaConexion);
            try
            {
                _conexionTransaccion.Open();
                _transaccion = _conexionTransaccion.BeginTransaction();
            }
            catch
            {
                // Evita fuga de conexion del pool si Open()/BeginTransaction() falla.
                _conexionTransaccion.Dispose();
                _conexionTransaccion = null;
                throw;
            }
        }

        public void Confirmar()
        {
            if (_ambito != null) return;        // la unidad de trabajo confirma al final
            if (_transaccion == null) return;
            try { _transaccion.Commit(); }
            finally { LimpiarTransaccion(); }
        }

        public void Deshacer()
        {
            if (_ambito != null) { _ambito.MarcarParaRollback(); return; }
            if (_transaccion == null) return;
            try { _transaccion.Rollback(); }
            finally { LimpiarTransaccion(); }
        }

        private void LimpiarTransaccion()
        {
            _transaccion?.Dispose();
            _conexionTransaccion?.Dispose();
            _transaccion = null;
            _conexionTransaccion = null;
        }

        // Devuelve la conexion + transaccion activa (ambiental o de instancia), si la hay.
        private bool TryConexionActiva(out SqlConnection conexion, out SqlTransaction transaccion)
        {
            if (_ambito != null) { conexion = _ambito.Conexion; transaccion = _ambito.Transaccion; return true; }
            if (_transaccion != null) { conexion = _conexionTransaccion; transaccion = _transaccion; return true; }
            conexion = null; transaccion = null; return false;
        }

        public DataTable Leer(string sql, IEnumerable<SqlParameter> parametros = null)
        {
            var tabla = new DataTable();

            if (TryConexionActiva(out var conexionActiva, out var transaccionActiva))
            {
                using (var cmd = CrearComando(sql, parametros, conexionActiva, transaccionActiva))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(tabla);
                }
                return tabla;
            }

            using (var conexion = new SqlConnection(CadenaConexion))
            using (var cmd = CrearComando(sql, parametros, conexion, null))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                conexion.Open();
                adapter.Fill(tabla);
            }
            return tabla;
        }

        public int Escribir(string sql, IEnumerable<SqlParameter> parametros = null)
        {
            if (TryConexionActiva(out var conexionActiva, out var transaccionActiva))
            {
                using (var cmd = CrearComando(sql, parametros, conexionActiva, transaccionActiva))
                {
                    return cmd.ExecuteNonQuery();
                }
            }

            using (var conexion = new SqlConnection(CadenaConexion))
            using (var cmd = CrearComando(sql, parametros, conexion, null))
            {
                conexion.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public object EscribirEscalar(string sql, IEnumerable<SqlParameter> parametros = null)
        {
            if (TryConexionActiva(out var conexionActiva, out var transaccionActiva))
            {
                using (var cmd = CrearComando(sql, parametros, conexionActiva, transaccionActiva))
                {
                    return cmd.ExecuteScalar();
                }
            }

            using (var conexion = new SqlConnection(CadenaConexion))
            using (var cmd = CrearComando(sql, parametros, conexion, null))
            {
                conexion.Open();
                return cmd.ExecuteScalar();
            }
        }

        private static SqlCommand CrearComando(string sql, IEnumerable<SqlParameter> parametros,
                                                SqlConnection conexion, SqlTransaction transaccion)
        {
            var cmd = new SqlCommand(sql, conexion) { CommandType = CommandType.Text };
            if (transaccion != null) cmd.Transaction = transaccion;
            if (parametros != null)
            {
                foreach (var p in parametros)
                    if (p != null) cmd.Parameters.Add(p);
            }
            return cmd;
        }

        protected static SqlParameter Parametro(string nombre, object valor)
        {
            return new SqlParameter(nombre, valor ?? DBNull.Value);
        }

        protected static SqlParameter Parametro(string nombre, object valor, SqlDbType tipo)
        {
            return new SqlParameter(nombre, tipo) { Value = valor ?? DBNull.Value };
        }

        protected static SqlParameter Parametro(string nombre, object valor, SqlDbType tipo, int tamanio)
        {
            return new SqlParameter(nombre, tipo, tamanio) { Value = valor ?? DBNull.Value };
        }
    }
}
