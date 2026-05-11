using System;
using System.Configuration;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CotizadorSeguros.DAL
{
    public abstract class BaseDAL
    {
        private const string ConnectionStringName = "CotizadorSegurosContext";

        private SqlConnection _conexionTransaccion;
        private SqlTransaction _transaccion;

        protected string CadenaConexion
        {
            get
            {
                var cs = ConfigurationManager.ConnectionStrings[ConnectionStringName];
                if (cs == null)
                    throw new InvalidOperationException(
                        "Falta la cadena de conexion '" + ConnectionStringName + "' en Web.config / App.config.");
                return cs.ConnectionString;
            }
        }

        public bool EnTransaccion => _transaccion != null;

        public void IniciarTransaccion()
        {
            if (_transaccion != null)
                throw new InvalidOperationException("Ya hay una transaccion activa.");

            _conexionTransaccion = new SqlConnection(CadenaConexion);
            _conexionTransaccion.Open();
            _transaccion = _conexionTransaccion.BeginTransaction();
        }

        public void Confirmar()
        {
            if (_transaccion == null) return;
            try { _transaccion.Commit(); }
            finally { LimpiarTransaccion(); }
        }

        public void Deshacer()
        {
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

        public DataTable Leer(string sql, IEnumerable<SqlParameter> parametros = null)
        {
            var tabla = new DataTable();

            if (EnTransaccion)
            {
                using (var cmd = CrearComando(sql, parametros, _conexionTransaccion, _transaccion))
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
            if (EnTransaccion)
            {
                using (var cmd = CrearComando(sql, parametros, _conexionTransaccion, _transaccion))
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
            if (EnTransaccion)
            {
                using (var cmd = CrearComando(sql, parametros, _conexionTransaccion, _transaccion))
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
