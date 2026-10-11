using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_FactorRiesgo
    {
        private readonly DAL_FactorRiesgo _dal = new DAL_FactorRiesgo();

        public List<FactorRiesgo> Listar()
        {
            return _dal.Listar();
        }

        public List<FactorRiesgo> ListarPorTipo(TipoFactor tipo)
        {
            return _dal.ListarPorTipo(tipo);
        }

        public FactorRiesgo Buscar(TipoFactor tipo, string clave)
        {
            return _dal.Buscar(tipo, clave);
        }

        public FactorRiesgo ObtenerPorId(int id)
        {
            return _dal.ObtenerPorId(id);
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
            if (string.IsNullOrWhiteSpace(f.Clave)) throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_CLAVE"));
            if (f.Multiplicador <= 0) throw new ExcepcionNegocio(Textos.T("ERR_FACTOR_MULTIPLICADOR"));
        }
    }
}
