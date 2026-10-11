using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Producto
    {
        private readonly DAL_Producto _dal = new DAL_Producto();

        public List<Producto> Listar()
        {
            return _dal.Listar();
        }

        public Producto ObtenerPorId(int id)
        {
            return _dal.ObtenerPorId(id);
        }

        public int Alta(Producto p)
        {
            Validar(p);
            Auditoria.AsignarCreacion(p);
            var id = _dal.Alta(p);
            BO_Bitacora.LogAlta("Producto", $"Alta Producto #{id} {p.Nombre} ({p.TipoSeguro}) prima={p.PrimaBase:C2}");
            return id;
        }

        public void Modificar(Producto p)
        {
            Validar(p);
            Auditoria.AsignarModificacion(p);
            _dal.Modificar(p);
            BO_Bitacora.LogModificacion("Producto", $"Modificacion Producto #{p.Id} {p.Nombre}");
        }

        public void Baja(int id)
        {
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("Producto", $"Baja Producto #{id}");
        }

        private static void Validar(Producto p)
        {
            if (string.IsNullOrWhiteSpace(p.Nombre)) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_NOMBRE"));
            if (string.IsNullOrWhiteSpace(p.TipoSeguro)) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_TIPO"));
            if (p.PrimaBase <= 0) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_PRIMA"));
            if (p.EdadMinima < 0 || p.EdadMaxima <= p.EdadMinima)
                throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_EDADES"));
            if (p.AnioMinimoVehiculo < 1900) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_ANIO"));
        }
    }
}
