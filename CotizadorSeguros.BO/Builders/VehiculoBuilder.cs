using System;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Builders
{
    // Builder del vehiculo: arma la entidad a partir de los datos del formulario
    // (Vehiculos.aspx) y concentra la normalizacion de esos datos (patente en
    // mayusculas, opcionales vacios como null, valor asegurado = valor de mercado),
    // que antes estaba repartida en la pagina. Sirve para el alta (vehiculo nuevo)
    // y para la modificacion (Desde: parte del vehiculo guardado).
    // Las reglas de negocio completas (formato de patente, rango de anio, patente
    // duplicada) las sigue validando BO_Vehiculo al guardar.
    public class VehiculoBuilder
    {
        private Vehiculo _v;

        public VehiculoBuilder() : this(new Vehiculo()) { }

        private VehiculoBuilder(Vehiculo inicial)
        {
            _v = inicial;
        }

        // Modificacion: se parte del vehiculo existente para conservar lo que el
        // formulario no edita (Id, cliente, auditoria, Activo, Validado).
        public static VehiculoBuilder Desde(Vehiculo existente)
        {
            if (existente == null) throw new ArgumentNullException(nameof(existente));
            return new VehiculoBuilder(existente);
        }

        public VehiculoBuilder ConDatosBasicos(string patente, string marca, string modelo, int anio)
        {
            _v.Patente = patente?.Trim().ToUpperInvariant();
            _v.Marca = marca?.Trim();
            _v.Modelo = modelo?.Trim();
            _v.AnioFabricacion = anio;
            return this;
        }

        public VehiculoBuilder ConCliente(int clienteId)
        {
            _v.ClienteId = clienteId;
            return this;
        }

        public VehiculoBuilder ConIdentificadores(string numeroMotor, string numeroChasis)
        {
            _v.NumeroMotor = Opcional(numeroMotor);
            _v.NumeroChasis = Opcional(numeroChasis);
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

        private static string Opcional(string valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }
}
