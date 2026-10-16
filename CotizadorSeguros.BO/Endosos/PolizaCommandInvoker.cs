using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    // Invoker del patron Command: ejecuta los endosos de UNA poliza y guarda los
    // comandos ejecutados para poder deshacerlos en orden inverso (pila).
    //
    // La GUI guarda una instancia por poliza en Session (sesion InProc: los comandos
    // conservan en memoria el estado anterior que necesitan para deshacer). Por eso
    // el historial es por usuario y por sesion; el control de que el comando a
    // deshacer siga siendo el ultimo endoso de la poliza lo hace BO_Poliza contra
    // la base (otro usuario pudo endosar despues).
    //
    // El invoker no maneja transacciones: quien lo usa (BO_Poliza) abre la
    // UnidadDeTrabajo, ejecuta/deshace, y SOLO despues del commit confirma el
    // cambio en el historial (Registrar / QuitarUltimo). Asi un rollback no deja
    // en la pila un comando que nunca llego a la base, ni saca uno que sigue vigente.
    //
    // No es [Serializable] (los comandos tienen DAL adentro): requiere sesion InProc,
    // que es la configurada en Web.config.
    public class PolizaCommandInvoker
    {
        public const int LimiteHistorial = 10;

        // Lista y no Stack: al pasar el limite hay que descartar el MAS VIEJO
        // (indice 0), y un Stack solo deja sacar por el tope (el mas nuevo).
        private readonly List<IPolizaCommand> _historial = new List<IPolizaCommand>();

        // Endoso grabado por cada comando, tal como quedo en la base (Id, tipo y
        // fecha). Deshacer compara los tres contra el ultimo endoso de la poliza: el
        // Id solo no alcanza (un restore de backup puede reusar ese numero para
        // otro endoso).
        private readonly Dictionary<IPolizaCommand, EndosoPoliza> _endosos = new Dictionary<IPolizaCommand, EndosoPoliza>();

        public PolizaCommandInvoker(int polizaId)
        {
            PolizaId = polizaId;
        }

        public int PolizaId { get; }
        public int CantidadEnHistorial => _historial.Count;
        public bool TieneComandosParaDeshacer => _historial.Count > 0;

        // Comando que se desharia ahora (el ultimo ejecutado), o null.
        public IPolizaCommand Ultimo => _historial.Count == 0 ? null : _historial[_historial.Count - 1];

        // Endoso grabado por el ultimo comando (null si no se pudo leer).
        public EndosoPoliza EndosoDelUltimo
        {
            get
            {
                var ultimo = Ultimo;
                return ultimo != null && _endosos.TryGetValue(ultimo, out var e) ? e : null;
            }
        }

        // Ejecuta el comando sobre la poliza. NO lo registra: eso se hace con
        // Registrar() una vez confirmada la transaccion.
        public void EjecutarComando(IPolizaCommand comando, Poliza poliza)
        {
            if (comando == null) throw new ArgumentNullException(nameof(comando));
            comando.Ejecutar(poliza);
        }

        // Agrega al historial un comando ya ejecutado y confirmado en la base, con
        // el endoso que grabo (releido de la base).
        public void Registrar(IPolizaCommand comando, EndosoPoliza endoso = null)
        {
            if (comando == null) throw new ArgumentNullException(nameof(comando));
            _historial.Add(comando);
            if (endoso != null) _endosos[comando] = endoso;
            // Limite: se descarta el mas viejo. Antes se recortaba quedandose con
            // los 10 primeros y se perdia justamente el recien ejecutado.
            while (_historial.Count > LimiteHistorial)
            {
                _endosos.Remove(_historial[0]);
                _historial.RemoveAt(0);
            }
        }

        // Deshace el ultimo comando SIN sacarlo de la pila: si la transaccion que
        // lo envuelve hace rollback, el comando sigue pudiendo deshacerse. Una vez
        // confirmada, quien llama invoca QuitarUltimo().
        public IPolizaCommand DeshacerUltimo(Poliza poliza)
        {
            var ultimo = Ultimo;
            if (ultimo == null) return null;
            ultimo.Deshacer(poliza);
            return ultimo;
        }

        // Saca de la pila el comando ya deshecho (despues del commit).
        public void QuitarUltimo(IPolizaCommand comando)
        {
            if (comando != null && ReferenceEquals(Ultimo, comando))
            {
                _historial.RemoveAt(_historial.Count - 1);
                _endosos.Remove(comando);
            }
        }

        // Descripciones, del mas nuevo al mas viejo.
        public IEnumerable<string> Historial() =>
            Enumerable.Reverse(_historial).Select(c => c.Descripcion).ToList();

        public void Limpiar()
        {
            _historial.Clear();
            _endosos.Clear();
        }
    }
}
