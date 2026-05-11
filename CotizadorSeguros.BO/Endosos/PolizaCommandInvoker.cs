using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class PolizaCommandInvoker
    {
        private const int LimiteHistorial = 10;
        private readonly Stack<IPolizaCommand> _historial = new Stack<IPolizaCommand>();

        public int CantidadEnHistorial => _historial.Count;
        public bool TieneComandosParaDeshacer => _historial.Count > 0;

        public void EjecutarComando(IPolizaCommand comando, Poliza poliza)
        {
            comando.Ejecutar(poliza);
            _historial.Push(comando);
            // Limitar historial a N
            while (_historial.Count > LimiteHistorial)
            {
                var temp = _historial.ToArray();
                _historial.Clear();
                for (int i = 0; i < LimiteHistorial; i++) _historial.Push(temp[temp.Length - 1 - i]);
                break;
            }
        }

        public IPolizaCommand DeshacerUltimo(Poliza poliza)
        {
            if (_historial.Count == 0) return null;
            var ultimo = _historial.Pop();
            ultimo.Deshacer(poliza);
            return ultimo;
        }

        public IEnumerable<string> Historial() => _historial.Select(c => c.Descripcion);

        public void Limpiar() => _historial.Clear();
    }
}
