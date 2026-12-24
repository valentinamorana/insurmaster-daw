using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Producto
    {
        // Auditoria A-04: la pagina ya controla la patente; la BO la repite.
        public const string PatenteAbm = CodigoPatente.AbmProducto;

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
            BO_Usuario.ExigirPatente(PatenteAbm);
            Validar(p);
            var anterior = _dal.Listar(incluirInactivos: true).FirstOrDefault(x => Duplicados.MismaClave(x.Nombre, p.Nombre));
            if (anterior != null && anterior.Activo) throw Duplicados.Error(p.Nombre);
            // Dado de baja antes con el mismo nombre: se reactiva con los datos nuevos
            // (igual que clientes y usuarios).
            if (anterior != null)
            {
                p.Id = anterior.Id;
                p.Activo = true;
                Auditoria.AsignarModificacion(p);
                Duplicados.Reactivar(p.Nombre, () => _dal.Reactivar(p.Id), () => _dal.Modificar(p));
                BO_Bitacora.LogAlta("Producto", $"Reactivación Producto #{p.Id} {p.Nombre}");
                return p.Id;
            }
            Auditoria.AsignarCreacion(p);
            var id = Duplicados.Controlar(p.Nombre, () => _dal.Alta(p));
            BO_Bitacora.LogAlta("Producto", $"Alta Producto #{id} {p.Nombre} ({p.TipoSeguro}) prima={p.PrimaBase:C2}");
            return id;
        }

        public void Modificar(Producto p, string versionLeida = null)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            Validar(p);
            Concurrencia.Exigir(_dal.ObtenerPorId(p.Id), versionLeida);
            Auditoria.AsignarModificacion(p);
            Duplicados.Controlar(p.Nombre, () => _dal.Modificar(p));
            BO_Bitacora.LogModificacion("Producto", $"Modificación Producto #{p.Id} {p.Nombre}");
        }

        public void Baja(int id)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            // Antes se podia dar de baja con polizas en curso y despues se seguia
            // emitiendo con el producto borrado.
            var poliza = new DAL_Poliza().PolizaEnCursoConProducto(id);
            if (poliza != null) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_BAJA_CON_POLIZA", poliza));
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("Producto", $"Baja Producto #{id}");
        }

        private static void Validar(Producto p)
        {
            if (string.IsNullOrWhiteSpace(p.Nombre)) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_NOMBRE"));
            ValidacionTexto.ExigirNombre(p.Nombre, "CAMPO_NOMBRE", 2, 100);
            ValidacionTexto.ExigirTextoLibre(p.Descripcion, "CAMPO_DESCRIPCION", 500);
            if (string.IsNullOrWhiteSpace(p.TipoSeguro)) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_TIPO"));
            if (Math.Round(p.PrimaBase, 2) <= 0) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_PRIMA"));
            if (p.EdadMinima < 0 || p.EdadMaxima <= p.EdadMinima)
                throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_EDADES"));
            if (p.AnioMinimoVehiculo < 1900) throw new ExcepcionNegocio(Textos.T("ERR_PRODUCTO_ANIO"));
        }
    }
}
