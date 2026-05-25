using System;
using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Vehiculo
    {
        private readonly DAL_Vehiculo _dal = new DAL_Vehiculo();

        public List<Vehiculo> ListarPorCliente(int clienteId) => _dal.ListarPorCliente(clienteId);

        public Vehiculo ObtenerPorId(int id) => _dal.ObtenerPorId(id);

        public int Alta(Vehiculo v)
        {
            Validar(v);
            if (_dal.ObtenerPorPatente(v.Patente) != null)
                throw new ExcepcionNegocio("Patente ya registrada");
            Auditoria.AsignarCreacion(v);
            var id = _dal.Alta(v);
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            _dal.ActualizarDVH(id, v.DVH);
            VerificadorIntegridad.RecalcularDVVVehiculo();
            BO_Bitacora.LogAlta("Vehiculo",
                $"Alta Vehiculo #{id} {v.Patente} {v.Marca} {v.Modelo} ({v.AnioFabricacion}) cliente={v.ClienteId} valor={v.ValorMercado:C0}");
            return id;
        }

        public void Modificar(Vehiculo v)
        {
            Validar(v);
            Auditoria.AsignarModificacion(v);
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            _dal.Modificar(v);
            VerificadorIntegridad.RecalcularDVVVehiculo();
            BO_Bitacora.LogModificacion("Vehiculo",
                $"Modificacion Vehiculo #{v.Id} {v.Patente} valor={v.ValorMercado:C0}");
        }

        public void Baja(int id)
        {
            var v = _dal.ObtenerPorId(id);
            if (v == null) return;
            v.Activo = false;
            v.DVH = VerificadorIntegridad.CalcularDVH(v);
            _dal.Baja(id, Auditoria.UsuarioActual(), v.DVH);
            VerificadorIntegridad.RecalcularDVVVehiculo();
            BO_Bitacora.LogBaja("Vehiculo", $"Baja Vehiculo #{id} {v.Patente}");
        }

        private static void Validar(Vehiculo v)
        {
            if (string.IsNullOrWhiteSpace(v.Patente)) throw new ExcepcionNegocio("Patente requerida");
            if (string.IsNullOrWhiteSpace(v.Marca)) throw new ExcepcionNegocio("Marca requerida");
            if (string.IsNullOrWhiteSpace(v.Modelo)) throw new ExcepcionNegocio("Modelo requerido");
            if (v.AnioFabricacion < 1950 || v.AnioFabricacion > DateTime.Now.Year + 1)
                throw new ExcepcionNegocio("Anio de fabricacion invalido");
            if (v.ClienteId <= 0) throw new ExcepcionNegocio("Cliente requerido");
            if (!v.ValorMercado.HasValue || v.ValorMercado.Value <= 0)
                throw new ExcepcionNegocio("Valor de mercado requerido y mayor a 0");
            v.ValorAsegurado = v.ValorMercado;
        }
    }
}
