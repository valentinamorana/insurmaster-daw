using System.Collections.Generic;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Descuento
    {
        private readonly DAL_Descuento _dal = new DAL_Descuento();

        public List<Descuento> Listar()
        {
            return _dal.Listar();
        }

        public List<Descuento> ListarVigentes()
        {
            return _dal.ListarVigentes();
        }

        public Descuento ObtenerPorId(int id)
        {
            return _dal.ObtenerPorId(id);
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
            if (string.IsNullOrWhiteSpace(d.Codigo)) throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_CODIGO"));
            if (string.IsNullOrWhiteSpace(d.Nombre)) throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_NOMBRE"));
            if (d.Valor < 0) throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_VALOR"));
            if (d.Tipo == TipoDescuento.Porcentaje && d.Valor > 100)
                throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_PORCENTAJE"));

            // El escalonado necesita sus tres datos (ver DescuentoEscalonado): sin
            // ValorExtra o sin MontoMinimo se comportaba como un porcentaje comun o
            // aplicaba el adicional sobre toda la prima, sin aviso.
            if (d.Tipo == TipoDescuento.Escalonado)
            {
                if (!d.ValorExtra.HasValue || d.ValorExtra.Value <= 0)
                    throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_ESCALONADO_EXTRA"));
                if (!d.MontoMinimo.HasValue || d.MontoMinimo.Value <= 0)
                    throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_ESCALONADO_MINIMO"));
                if (d.Valor + d.ValorExtra.Value > 100)
                    throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_ESCALONADO_TOPE"));
            }
        }
    }
}
