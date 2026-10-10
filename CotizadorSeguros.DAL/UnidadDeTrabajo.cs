using System;
using System.Data;
using System.Data.SqlClient;

namespace CotizadorSeguros.DAL
{
    // Unidad de trabajo: abre una unica conexion + transaccion y la comparte con
    // todos los DAL del hilo actual mientras viva (via el ambito de BaseDAL).
    // Permite que una operacion de negocio multi-tabla sea atomica sin cambiar la
    // firma de cada DAL.
    //
    // Uso:
    //   using (var uow = new UnidadDeTrabajo())
    //   {
    //       ... operaciones con cualquier DAL ...
    //       uow.Confirmar();
    //   }   // si no se confirma (por excepcion), Dispose hace rollback.
    public sealed class UnidadDeTrabajo : IDisposable
    {
        private readonly SqlConnection _conexion;
        private readonly SqlTransaction _transaccion;
        private bool _confirmada;
        private bool _rollbackForzado;
        private bool _finalizada;

        // Hay una unidad de trabajo abierta en este hilo.
        public static bool Activa => BaseDAL.AmbitoActual != null;

        internal SqlConnection Conexion => _conexion;
        internal SqlTransaction Transaccion => _transaccion;

        public UnidadDeTrabajo() : this(IsolationLevel.ReadCommitted) { }

        public UnidadDeTrabajo(IsolationLevel aislamiento)
        {
            if (BaseDAL.AmbitoActual != null)
                throw new InvalidOperationException("Ya hay una unidad de trabajo activa en este hilo.");

            _conexion = new SqlConnection(BaseDAL.CadenaConexion);
            try
            {
                _conexion.Open();
                _transaccion = _conexion.BeginTransaction(aislamiento);
            }
            catch
            {
                _conexion.Dispose();
                throw;
            }

            BaseDAL.EstablecerAmbito(this);
        }

        // Marca la unidad de trabajo como "solo rollback": invocada cuando un DAL
        // participante pide Deshacer() estando dentro del ambito.
        internal void MarcarParaRollback() => _rollbackForzado = true;

        public void Confirmar()
        {
            if (_finalizada)
                throw new InvalidOperationException("La unidad de trabajo ya fue finalizada.");
            if (_rollbackForzado)
                throw new InvalidOperationException("La unidad de trabajo fue marcada para rollback y no puede confirmarse.");

            _transaccion.Commit();
            _confirmada = true;
            _finalizada = true;
        }

        public void Dispose()
        {
            // Quitamos el ambito primero para que un eventual rollback no se reenrute.
            BaseDAL.LimpiarAmbito(this);

            if (!_finalizada && !_confirmada)
            {
                try { _transaccion?.Rollback(); }
                catch { /* la transaccion/conexion pudo cerrarse sola */ }
            }
            _finalizada = true;

            _transaccion?.Dispose();
            _conexion?.Dispose();
        }
    }
}
