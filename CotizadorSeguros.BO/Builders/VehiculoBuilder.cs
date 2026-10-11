using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Builders
{
    public class VehiculoBuilder
    {
        private Vehiculo _v = new Vehiculo();

        public VehiculoBuilder ConDatosBasicos(string patente, string marca, string modelo, int anio)
        {
            _v.Patente = patente; _v.Marca = marca; _v.Modelo = modelo; _v.AnioFabricacion = anio;
            return this;
        }

        public VehiculoBuilder ConCliente(int clienteId)
        {
            _v.ClienteId = clienteId;
            return this;
        }

        public VehiculoBuilder ConIdentificadores(string numeroMotor, string numeroChasis)
        {
            _v.NumeroMotor = numeroMotor; _v.NumeroChasis = numeroChasis;
            return this;
        }

        public VehiculoBuilder ConTipo(string tipoVehiculo)
        {
            _v.TipoVehiculo = tipoVehiculo;
            return this;
        }

        public VehiculoBuilder ConValores(decimal? valorMercado, decimal? valorAsegurado)
        {
            _v.ValorMercado = valorMercado;
            _v.ValorAsegurado = valorAsegurado ?? valorMercado;
            return this;
        }

        public VehiculoBuilder ComoNuevo()
        {
            _v.Validado = true;
            Auditoria.AsignarCreacion(_v);
            return this;
        }

        public Vehiculo Build()
        {
            if (string.IsNullOrWhiteSpace(_v.Patente)) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_SIN_PATENTE"));
            if (_v.AnioFabricacion < 1900) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_ANIO"));
            if (_v.ClienteId <= 0) throw new ExcepcionNegocio(Textos.T("ERR_VEHICULO_SIN_CLIENTE"));
            var resultado = _v;
            _v = new Vehiculo();
            return resultado;
        }
    }
}
