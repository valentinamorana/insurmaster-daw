using System.Collections.Generic;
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
            return _dal.Listar();
        }

        public TipoCobertura ObtenerPorId(int id)
        {
            return _dal.ObtenerPorId(id);
        }

        public int Alta(TipoCobertura t)
        {
            Validar(t);
            var anterior = _dal.Listar(incluirInactivos: true).FirstOrDefault(x => Duplicados.MismaClave(x.Nombre, t.Nombre));
            if (anterior != null && anterior.Activo) throw Duplicados.Error(t.Nombre);
            // Dado de baja antes con el mismo nombre: se reactiva con los datos nuevos
            // (igual que clientes y usuarios).
            if (anterior != null)
            {
                t.Id = anterior.Id;
                t.Activo = true;
                Auditoria.AsignarModificacion(t);
                Duplicados.Reactivar(t.Nombre, () => _dal.Reactivar(t.Id), () => _dal.Modificar(t));
                BO_Bitacora.LogAlta("TipoCobertura", $"Reactivación TipoCobertura #{t.Id} {t.Nombre}");
                return t.Id;
            }
            Auditoria.AsignarCreacion(t);
            var id = Duplicados.Controlar(t.Nombre, () => _dal.Alta(t));
            BO_Bitacora.LogAlta("TipoCobertura", $"Alta TipoCobertura #{id} {t.Nombre} ({t.Tipo}) pct={t.PorcentajePrima}");
            return id;
        }

        public void Modificar(TipoCobertura t, string versionLeida = null)
        {
            Validar(t);
            Concurrencia.Exigir(_dal.ObtenerPorId(t.Id), versionLeida);
            Auditoria.AsignarModificacion(t);
            Duplicados.Controlar(t.Nombre, () => _dal.Modificar(t));
            BO_Bitacora.LogModificacion("TipoCobertura", $"Modificación TipoCobertura #{t.Id} {t.Nombre}");
        }

        public void Baja(int id)
        {
            var poliza = new DAL_Poliza().PolizaEnCursoConCobertura(id);
            if (poliza != null) throw new ExcepcionNegocio(Textos.T("ERR_COBERTURA_BAJA_CON_POLIZA", poliza));
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("TipoCobertura", $"Baja TipoCobertura #{id}");
        }

        private static void Validar(TipoCobertura t)
        {
            if (string.IsNullOrWhiteSpace(t.Nombre)) throw new ExcepcionNegocio(Textos.T("ERR_COBERTURA_NOMBRE"));
            ValidacionTexto.ExigirNombre(t.Nombre, "CAMPO_NOMBRE", 2, 100);
            ValidacionTexto.ExigirTextoLibre(t.Descripcion, "CAMPO_DESCRIPCION", 500);
            if (t.PrimaBase < 0) throw new ExcepcionNegocio(Textos.T("ERR_COBERTURA_PRIMA"));
            if (t.PorcentajePrima < 0 || t.PorcentajePrima > 200)
                throw new ExcepcionNegocio(Textos.T("ERR_COBERTURA_PORCENTAJE"));
        }
    }
}
