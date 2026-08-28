using System.Threading;

namespace CotizadorSeguros.BO
{
    // Contador de cambios en el arbol de seguridad. La sesion guarda los
    // componentes del usuario para no ir a la base en cada request, pero
    // entonces un cambio de permisos no se veria hasta el proximo login: el
    // usuario al que le sacaste una familia seguiria entrando igual.
    //
    // Cada operacion del ABM incrementa este numero; la sesion se compara
    // contra el y se recarga sola cuando quedo vieja. Es un entero en memoria
    // del proceso, asi que un reciclado de IIS solo provoca una recarga de mas.
    public static class VersionSeguridad
    {
        private static int _actual;

        public static int Actual => Volatile.Read(ref _actual);

        public static void Marcar() => Interlocked.Increment(ref _actual);
    }
}
