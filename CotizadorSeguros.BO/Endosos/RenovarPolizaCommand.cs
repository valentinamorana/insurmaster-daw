using System;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class RenovarPolizaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly int _meses;
        private DateTime _fechaFinAnterior;
        private EstadoPoliza _estadoAnterior;

        public TipoEndoso TipoEndoso => TipoEndoso.Renovar;
        public string Descripcion => Textos.T("ENDOSO_DESC_RENOVAR", _meses);
        public int? EndosoId { get; private set; }

        public RenovarPolizaCommand(int meses)
        {
            if (meses <= 0 || meses > 24) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_RENOVAR_MESES"));
            _meses = meses;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_RENOVAR_CANCELADA"));

            _fechaFinAnterior = p.FechaFin;
            _estadoAnterior = p.Estado;

            p.FechaFin = p.FechaFin.AddMonths(_meses);
            p.Estado = EstadoPoliza.Renovada;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.Renovar,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                DatosAnteriores = $"FechaFin={_fechaFinAnterior:yyyy-MM-dd};Estado={_estadoAnterior}",
                DatosNuevos = $"FechaFin={p.FechaFin:yyyy-MM-dd};Estado=Renovada"
            });
        }

        public void Deshacer(Poliza p)
        {
            p.FechaFin = _fechaFinAnterior;
            p.Estado = _estadoAnterior;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
