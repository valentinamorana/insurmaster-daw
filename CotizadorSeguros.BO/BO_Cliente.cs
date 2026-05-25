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
            cliente.DVH = VerificadorIntegridad.CalcularDVH(cliente);
            _dal.ActualizarDVH(id, cliente.DVH);
            VerificadorIntegridad.RecalcularDVVCliente();
            BO_Bitacora.LogAlta("Cliente", $"Alta Cliente #{id} {cliente.Dni} {cliente.Apellido}, {cliente.Nombre}");
            return id;
        }

        public void Modificar(Cliente cliente)
        {
            ValidarCliente(cliente);
            Auditoria.AsignarModificacion(cliente);
            cliente.DVH = VerificadorIntegridad.CalcularDVH(cliente);
            _dal.Modificar(cliente);
            VerificadorIntegridad.RecalcularDVVCliente();
            BO_Bitacora.LogModificacion("Cliente", $"Modificacion Cliente #{cliente.Id} {cliente.Dni}");
        }

        public void Baja(int id)
        {
            var c = _dal.ObtenerPorId(id);
            if (c == null) return;
            c.Activo = false;
            c.DVH = VerificadorIntegridad.CalcularDVH(c);
            _dal.Baja(id, Auditoria.UsuarioActual(), c.DVH);
            VerificadorIntegridad.RecalcularDVVCliente();
            BO_Bitacora.LogBaja("Cliente", $"Baja Cliente #{id}");
        }

        private static void ValidarCliente(Cliente c)
        {
            if (string.IsNullOrWhiteSpace(c.Dni)) throw new ExcepcionNegocio("DNI requerido");
            if (!VerificadorDNI.Validar(c.Dni))
                throw new ExcepcionNegocio("DNI invalido: el digito verificador no coincide (algoritmo Modulo 11)");
            if (string.IsNullOrWhiteSpace(c.Nombre)) throw new ExcepcionNegocio("Nombre requerido");
            if (string.IsNullOrWhiteSpace(c.Apellido)) throw new ExcepcionNegocio("Apellido requerido");
            if (c.Edad < 18) throw new ExcepcionNegocio("Cliente debe ser mayor de edad");
            if (c.CantidadSiniestros < 0) throw new ExcepcionNegocio("Cantidad de siniestros invalida");
        }
    }
}
