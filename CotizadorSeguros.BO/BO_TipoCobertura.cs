using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_TipoCobertura
    {
        private readonly DAL_TipoCobertura _dal = new DAL_TipoCobertura();

        public List<TipoCobertura> Listar()
        {
            return _dal.Listar();
        }

        public TipoCobertura ObtenerPorId(int id)
        {
            return _dal.ObtenerPorId(id);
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
            if (string.IsNullOrWhiteSpace(t.Nombre)) throw new ExcepcionNegocio(Textos.T("ERR_COBERTURA_NOMBRE"));
            if (t.PrimaBase < 0) throw new ExcepcionNegocio(Textos.T("ERR_COBERTURA_PRIMA"));
            if (t.PorcentajePrima < 0 || t.PorcentajePrima > 200)
                throw new ExcepcionNegocio(Textos.T("ERR_COBERTURA_PORCENTAJE"));
        }
    }
}
