using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Permiso
    {
        private readonly DAL_Permiso _dal = new DAL_Permiso();

        public List<Permiso> ListarPermisos() => _dal.ListarPermisos();
        public List<Familia> ListarFamilias() => _dal.ListarFamilias();
        public List<Componente> ListarTodos() => _dal.ListarTodos();
        public Componente ObtenerComponente(int id) => _dal.ObtenerComponente(id);

        public int CrearPermiso(string codigo, string nombre)
        {
            if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(nombre))
                throw new ExcepcionNegocio("Codigo y nombre requeridos");
            var p = new Permiso(codigo, nombre);
            Auditoria.AsignarCreacion(p);
            var id = _dal.AltaPermiso(p);
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Permiso",
                $"Alta Permiso #{id} {codigo} ({nombre})");
            return id;
        }

        public int CrearFamilia(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) throw new ExcepcionNegocio("Nombre requerido");
            var f = new Familia(nombre);
            Auditoria.AsignarCreacion(f);
            var id = _dal.AltaFamilia(f);
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Permiso",
                $"Alta Familia #{id} {nombre}");
            return id;
        }

        public void AgregarHijoAFamilia(int familiaId, int hijoId)
        {
            if (familiaId == hijoId) throw new ExcepcionNegocio("Una familia no puede contenerse a si misma");
            _dal.AgregarHijoAFamilia(familiaId, hijoId);
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Permiso",
                $"Agregar Componente #{hijoId} a Familia #{familiaId}");
        }

        public void QuitarHijoDeFamilia(int familiaId, int hijoId)
        {
            _dal.QuitarHijoDeFamilia(familiaId, hijoId);
            BO_Bitacora.Log(TipoEventoBitacora.CambioPermiso, "Permiso",
                $"Quitar Componente #{hijoId} de Familia #{familiaId}");
        }
    }
}
