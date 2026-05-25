using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_FactorRiesgo
    {
        private readonly DAL_FactorRiesgo _dal = new DAL_FactorRiesgo();

        public List<FactorRiesgo> Listar()
        {
            try
            {
                var lista = _dal.Listar();
                CacheCatalogos.Factores = lista;
                return lista;
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_FactorRiesgo.Listar: " + ex.Message);
                Trace.TraceWarning("[BO_FactorRiesgo.Listar] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Factores;
            }
        }

        public List<FactorRiesgo> ListarPorTipo(TipoFactor tipo)
        {
            try
            {
                return _dal.ListarPorTipo(tipo);
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_FactorRiesgo.ListarPorTipo: " + ex.Message);
                Trace.TraceWarning("[BO_FactorRiesgo.ListarPorTipo] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Factores.Where(f => f.Tipo == tipo).ToList();
            }
        }

        public FactorRiesgo Buscar(TipoFactor tipo, string clave)
        {
            try
            {
                return _dal.Buscar(tipo, clave);
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_FactorRiesgo.Buscar: " + ex.Message);
                Trace.TraceWarning("[BO_FactorRiesgo.Buscar] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Factores.FirstOrDefault(f =>
                    f.Tipo == tipo &&
                    string.Equals(f.Clave, clave, StringComparison.OrdinalIgnoreCase));
            }
        }

        public FactorRiesgo ObtenerPorId(int id)
        {
            try
            {
                return _dal.ObtenerPorId(id);
            }
            catch (SqlException ex)
            {
                CacheCatalogos.MarcarBdCaida("BO_FactorRiesgo.ObtenerPorId: " + ex.Message);
                Trace.TraceWarning("[BO_FactorRiesgo.ObtenerPorId] BD caida, sirviendo desde cache.");
                return CacheCatalogos.Factores.FirstOrDefault(f => f.Id == id);
            }
        }

        public int Alta(FactorRiesgo f)
        {
            Validar(f);
            Auditoria.AsignarCreacion(f);
            var id = _dal.Alta(f);
            BO_Bitacora.LogAlta("FactorRiesgo", $"Alta FactorRiesgo #{id} {f.Tipo} clave={f.Clave} mult={f.Multiplicador}");
            return id;
        }

        public void Modificar(FactorRiesgo f)
        {
            Validar(f);
            Auditoria.AsignarModificacion(f);
            _dal.Modificar(f);
            BO_Bitacora.LogModificacion("FactorRiesgo", $"Modificacion FactorRiesgo #{f.Id} {f.Tipo} clave={f.Clave} mult={f.Multiplicador}");
        }

        public void Baja(int id)
        {
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("FactorRiesgo", $"Baja FactorRiesgo #{id}");
        }

        private static void Validar(FactorRiesgo f)
        {
            if (string.IsNullOrWhiteSpace(f.Clave)) throw new ExcepcionNegocio("Clave requerida");
            if (f.Multiplicador <= 0) throw new ExcepcionNegocio("Multiplicador debe ser mayor a 0");
        }
    }
}
