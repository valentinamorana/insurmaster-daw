using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_TipoCobertura
    {
        private readonly DAL_TipoCobertura _dal = new DAL_TipoCobertura();

        public List<TipoCobertura> Listar()
        {
            try
            {
                var lista = _dal.Listar();
                CacheCatalogos.Coberturas = lista;
                return lista;
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_TipoCobertura.Listar: " + ex.Message);
                Trace.TraceWarning("[BO_TipoCobertura.Listar] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Coberturas;
            }
        }

        public TipoCobertura ObtenerPorId(int id)
        {
            try
            {
                return _dal.ObtenerPorId(id);
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_TipoCobertura.ObtenerPorId: " + ex.Message);
                Trace.TraceWarning("[BO_TipoCobertura.ObtenerPorId] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Coberturas.FirstOrDefault(t => t.Id == id);
            }
        }

        public int Alta(TipoCobertura t)
        {
            Validar(t);
            Auditoria.AsignarCreacion(t);
            var id = _dal.Alta(t);
            BO_Bitacora.LogAlta("TipoCobertura", $"Alta TipoCobertura #{id} {t.Nombre} ({t.Tipo}) pct={t.PorcentajePrima}");
            return id;
        }

        public void Modificar(TipoCobertura t)
        {
            Validar(t);
            Auditoria.AsignarModificacion(t);
            _dal.Modificar(t);
            BO_Bitacora.LogModificacion("TipoCobertura", $"Modificacion TipoCobertura #{t.Id} {t.Nombre}");
        }

        public void Baja(int id)
        {
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("TipoCobertura", $"Baja TipoCobertura #{id}");
        }

        private static void Validar(TipoCobertura t)
        {
            if (string.IsNullOrWhiteSpace(t.Nombre)) throw new ExcepcionNegocio("Nombre requerido");
            if (t.PrimaBase < 0) throw new ExcepcionNegocio("Prima base invalida");
            if (t.PorcentajePrima < 0 || t.PorcentajePrima > 200)
                throw new ExcepcionNegocio("Porcentaje de prima debe estar entre 0 y 200");
        }
    }
}
