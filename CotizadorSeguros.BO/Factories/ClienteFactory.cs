using System;
using CotizadorSeguros.BO.Builders;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Factories
{
    public static class ClienteFactory
    {
        public static Cliente CrearClienteNuevo(string dni, string nombre, string apellido, DateTime fechaNac, string email = null, string telefono = null)
        {
            return new ClienteBuilder()
                .ConDatosBasicos(dni, nombre, apellido, fechaNac)
                .ConContacto(email, telefono)
                .ComoNuevo()
                .Build();
        }

        public static Cliente CrearClienteConDireccion(string dni, string nombre, string apellido, DateTime fechaNac,
                                                       string direccion, string codigoPostal,
                                                       string email = null, string telefono = null)
        {
            return new ClienteBuilder()
                .ConDatosBasicos(dni, nombre, apellido, fechaNac)
                .ConContacto(email, telefono)
                .ConDireccion(direccion, codigoPostal)
                .ComoNuevo()
                .Build();
        }

        public static Cliente CrearClienteRiesgoso(string dni, string nombre, string apellido, DateTime fechaNac,
                                                   int siniestrosPrevios)
        {
            return new ClienteBuilder()
                .ConDatosBasicos(dni, nombre, apellido, fechaNac)
                .ConHistorial(antecedentesNegativos: true, cantidadSiniestros: siniestrosPrevios)
                .RequiereAprobacionEspecial()
                .ComoNuevo()
                .Build();
        }
    }
}
