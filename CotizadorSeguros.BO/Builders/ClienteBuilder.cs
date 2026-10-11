using System;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Builders
{
    public class ClienteBuilder
    {
        private Cliente _c = new Cliente();

        public ClienteBuilder ConDatosBasicos(string dni, string nombre, string apellido, DateTime fechaNacimiento)
        {
            _c.Dni = dni; _c.Nombre = nombre; _c.Apellido = apellido; _c.FechaNacimiento = fechaNacimiento;
            return this;
        }

        public ClienteBuilder ConContacto(string email, string telefono)
        {
            _c.Email = email; _c.Telefono = telefono;
            return this;
        }

        public ClienteBuilder ConDireccion(string direccion, string codigoPostal)
        {
            _c.Direccion = direccion; _c.CodigoPostal = codigoPostal;
            return this;
        }

        public ClienteBuilder ConHistorial(bool antecedentesNegativos, int cantidadSiniestros)
        {
            _c.AntecedentesNegativos = antecedentesNegativos;
            _c.CantidadSiniestros = cantidadSiniestros;
            return this;
        }

        public ClienteBuilder ComoNuevo()
        {
            _c.Validado = true;
            _c.RequiereAprobacionEspecial = false;
            Auditoria.AsignarCreacion(_c);
            return this;
        }

        public ClienteBuilder RequiereAprobacionEspecial()
        {
            _c.RequiereAprobacionEspecial = true;
            return this;
        }

        public Cliente Build()
        {
            if (string.IsNullOrWhiteSpace(_c.Dni)) throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_SIN_DNI"));
            if (string.IsNullOrWhiteSpace(_c.Nombre) || string.IsNullOrWhiteSpace(_c.Apellido))
                throw new ExcepcionNegocio(Textos.T("ERR_CLIENTE_SIN_NOMBRE"));
            var resultado = _c;
            _c = new Cliente();
            return resultado;
        }
    }
}
