using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Descuento
    {
        private readonly DAL_Descuento _dal = new DAL_Descuento();

        public List<Descuento> Listar()
        {
            try
            {
                var lista = _dal.Listar();
                CacheCatalogos.Descuentos = lista;
                return lista;
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_Descuento.Listar: " + ex.Message);
                Trace.TraceWarning("[BO_Descuento.Listar] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Descuentos;
            }
        }

        public List<Descuento> ListarVigentes()
        {
            try
            {
                return _dal.ListarVigentes();
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_Descuento.ListarVigentes: " + ex.Message);
                Trace.TraceWarning("[BO_Descuento.ListarVigentes] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Descuentos.Where(d => d.Activo && d.VigenteHoy()).ToList();
            }
        }

        public Descuento ObtenerPorId(int id)
        {
            try
            {
                return _dal.ObtenerPorId(id);
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_Descuento.ObtenerPorId: " + ex.Message);
                Trace.TraceWarning("[BO_Descuento.ObtenerPorId] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Descuentos.FirstOrDefault(d => d.Id == id);
            }
        }

        public int Alta(Descuento d)
        {
            Validar(d);
            Auditoria.AsignarCreacion(d);
            var id = _dal.Alta(d);
            BO_Bitacora.LogAlta("Descuento", $"Alta Descuento #{id} {d.Codigo} {d.Nombre} ({d.Tipo}) valor={d.Valor}");
            return id;
        }

        public void Modificar(Descuento d)
        {
            Validar(d);
            Auditoria.AsignarModificacion(d);
            _dal.Modificar(d);
            BO_Bitacora.LogModificacion("Descuento", $"Modificacion Descuento #{d.Id} {d.Codigo}");
        }

        public void Baja(int id)
        {
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("Descuento", $"Baja Descuento #{id}");
        }

        private static void Validar(Descuento d)
        {
            if (string.IsNullOrWhiteSpace(d.Codigo)) throw new ExcepcionNegocio("Codigo requerido");
            if (string.IsNullOrWhiteSpace(d.Nombre)) throw new ExcepcionNegocio("Nombre requerido");
            if (d.Valor < 0) throw new ExcepcionNegocio("Valor invalido");
            if (d.Tipo == TipoDescuento.Porcentaje && d.Valor > 100)
                throw new ExcepcionNegocio("Porcentaje no puede superar 100%");
        }
    }
}
