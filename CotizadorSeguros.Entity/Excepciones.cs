using System;

namespace CotizadorSeguros.Entity
{
    public class ExcepcionLogin : Exception
    {
        public ExcepcionLogin(string mensaje) : base(mensaje) { }
    }

    public class ExcepcionNegocio : Exception
    {
        public ExcepcionNegocio(string mensaje) : base(mensaje) { }
    }

    // El registro cambio despues de mostrarse en la pantalla: otro usuario lo
    // modifico o el mismo envio llego dos veces. La operacion no se aplico.
    public class ExcepcionConcurrencia : ExcepcionNegocio
    {
        public ExcepcionConcurrencia(string mensaje) : base(mensaje) { }
    }

    public class ExcepcionEstadoPoliza : Exception
    {
        public ExcepcionEstadoPoliza(string mensaje) : base(mensaje) { }
    }

    public class ExcepcionEndoso : Exception
    {
        public ExcepcionEndoso(string mensaje) : base(mensaje) { }
    }
}
