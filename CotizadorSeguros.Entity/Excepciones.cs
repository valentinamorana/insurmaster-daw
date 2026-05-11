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

    public class ExcepcionEstadoPoliza : Exception
    {
        public ExcepcionEstadoPoliza(string mensaje) : base(mensaje) { }
    }

    public class ExcepcionEndoso : Exception
    {
        public ExcepcionEndoso(string mensaje) : base(mensaje) { }
    }
}
