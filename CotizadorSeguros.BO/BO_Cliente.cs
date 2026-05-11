using System;
using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Cliente
    {
        private readonly DAL_Cliente _dal = new DAL_Cliente();

        public List<Cliente> Listar() => _dal.Listar();

        public Cliente ObtenerPorId(int id) => _dal.ObtenerPorId(id);

        public Cliente ObtenerPorDni(string dni) => _dal.ObtenerPorDni(dni);

        public System.Collections.Generic.Dictionary<string, int> ConteoPorZona() => _dal.ConteoPorZona();

        public int Alta(Cliente cliente)
        {
            ValidarCliente(cliente);
            if (_dal.ObtenerPorDni(cliente.Dni) != null)
                throw new ExcepcionNegocio("DNI ya registrado");
            Auditoria.AsignarCreacion(cliente);
            var id = _dal.Alta(cliente);
            BO_Bitacora.LogAlta("Cliente", $"Alta Cliente #{id} {cliente.Dni} {cliente.Apellido}, {cliente.Nombre}");
            return id;
        }

        public void Modificar(Cliente cliente)
        {
            ValidarCliente(cliente);
            Auditoria.AsignarModificacion(cliente);
            _dal.Modificar(cliente);
            BO_Bitacora.LogModificacion("Cliente", $"Modificacion Cliente #{cliente.Id} {cliente.Dni}");
        }

        public void Baja(int id)
        {
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("Cliente", $"Baja Cliente #{id}");
        }

        private static void ValidarCliente(Cliente c)
        {
            if (string.IsNullOrWhiteSpace(c.Dni)) throw new ExcepcionNegocio("DNI requerido");
            if (string.IsNullOrWhiteSpace(c.Nombre)) throw new ExcepcionNegocio("Nombre requerido");
            if (string.IsNullOrWhiteSpace(c.Apellido)) throw new ExcepcionNegocio("Apellido requerido");
            if (c.Edad < 18) throw new ExcepcionNegocio("Cliente debe ser mayor de edad");
            if (c.CantidadSiniestros < 0) throw new ExcepcionNegocio("Cantidad de siniestros invalida");
        }
    }
}
