using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Descuento
    {
        // Auditoria A-04: la pagina ya controla la patente; la BO la repite.
        public const string PatenteAbm = CodigoPatente.AbmDescuento;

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
            BO_Usuario.ExigirPatente(PatenteAbm);
            Normalizar(d);
            Validar(d);
            var anterior = _dal.Listar(incluirInactivos: true).FirstOrDefault(x => Duplicados.MismaClave(x.Codigo, d.Codigo));
            if (anterior != null && anterior.Activo) throw Duplicados.Error(d.Codigo);
            // Dado de baja antes con el mismo nombre: se reactiva con los datos nuevos
            // (igual que clientes y usuarios).
            if (anterior != null)
            {
                d.Id = anterior.Id;
                d.Activo = true;
                Auditoria.AsignarModificacion(d);
                Duplicados.Reactivar(d.Codigo, () => _dal.Reactivar(d.Id), () => _dal.Modificar(d));
                BO_Bitacora.LogAlta("Descuento", $"Reactivación Descuento #{d.Id} {d.Codigo}");
                return d.Id;
            }
            Auditoria.AsignarCreacion(d);
            var id = Duplicados.Controlar(d.Codigo, () => _dal.Alta(d));
            BO_Bitacora.LogAlta("Descuento", $"Alta Descuento #{id} {d.Codigo} {d.Nombre} ({d.Tipo}) valor={d.Valor}");
            return id;
        }

        public void Modificar(Descuento d, string versionLeida = null)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            Normalizar(d);
            Validar(d);
            Concurrencia.Exigir(_dal.ObtenerPorId(d.Id), versionLeida);
            Auditoria.AsignarModificacion(d);
            Duplicados.Controlar(d.Codigo, () => _dal.Modificar(d));
            BO_Bitacora.LogModificacion("Descuento", $"Modificación Descuento #{d.Id} {d.Codigo}");
        }

        public void Baja(int id)
        {
            BO_Usuario.ExigirPatente(PatenteAbm);
            _dal.Baja(id, Auditoria.UsuarioActual());
            BO_Bitacora.LogBaja("Descuento", $"Baja Descuento #{id}");
        }

        // El codigo se guarda en mayusculas y sin espacios alrededor (estaba en el
        // code-behind): asi "promo" y "PROMO " no quedan como dos codigos distintos.
        private static void Normalizar(Descuento d)
        {
            if (d == null) return;
            d.Codigo = d.Codigo?.Trim().ToUpperInvariant();
            d.Nombre = d.Nombre?.Trim();
        }

        // Regla de la vigencia: cualquiera de las dos fechas puede faltar (sin limite de
        // ese lado); si estan las dos, el inicio no puede ser posterior al fin. Publica
        // para que el validador de la pantalla avise con la misma regla antes de guardar.
        public static bool VigenciaValida(DateTime? inicio, DateTime? fin) =>
            !inicio.HasValue || !fin.HasValue || inicio.Value.Date <= fin.Value.Date;

        private static void Validar(Descuento d)
        {
            if (string.IsNullOrWhiteSpace(d.Codigo)) throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_CODIGO"));
            if (string.IsNullOrWhiteSpace(d.Nombre)) throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_NOMBRE"));
            if (!System.Text.RegularExpressions.Regex.IsMatch(d.Codigo, "^[A-Z0-9_]{3,20}$"))
                throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_CODIGO_FORMATO"));
            ValidacionTexto.ExigirNombre(d.Nombre, "CAMPO_NOMBRE", 2, 100);
            ValidacionTexto.ExigirTextoLibre(d.Descripcion, "CAMPO_DESCRIPCION", 500);
            // Un descuento de 0 no descuenta nada. El escalonado puede tener base 0 si
            // descuenta sobre el excedente (ValorExtra).
            var sinDescuento = d.Tipo == TipoDescuento.Escalonado
                ? d.Valor < 0 || (d.Valor == 0 && (d.ValorExtra ?? 0) <= 0)
                : d.Valor <= 0;
            if (sinDescuento) throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_VALOR"));
            if ((d.FechaInicioVigencia.HasValue && d.FechaInicioVigencia.Value.Year < 1900)
                || (d.FechaFinVigencia.HasValue && d.FechaFinVigencia.Value.Year < 1900))
                throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_FECHA_RANGO"));
            if (d.Tipo == TipoDescuento.Porcentaje && d.Valor > 100)
                throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_PORCENTAJE"));

            // Vigencia: el inicio no puede ser posterior al fin. Antes solo lo controlaba el
            // CustomValidator de Descuentos.aspx; con un rango invertido VigenteHoy() da
            // siempre false y el descuento no se ofrece nunca, sin aviso.
            if (!VigenciaValida(d.FechaInicioVigencia, d.FechaFinVigencia))
                throw new ExcepcionNegocio(Textos.T("ERR_DESCUENTO_VIGENCIA"));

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
