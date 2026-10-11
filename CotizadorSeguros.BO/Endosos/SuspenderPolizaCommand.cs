using System;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class SuspenderPolizaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly string _motivo;
        private EstadoPoliza _estadoAnterior;
        private DateTime? _fechaSuspensionAnterior;

        public TipoEndoso TipoEndoso => TipoEndoso.Suspender;
        public string Descripcion => string.IsNullOrEmpty(_motivo)
            ? Textos.T("ENDOSO_DESC_SUSPENDER")
            : Textos.T("ENDOSO_DESC_SUSPENDER_MOTIVO", _motivo);
        public int? EndosoId { get; private set; }

        public SuspenderPolizaCommand(string motivo) { _motivo = motivo; }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado != EstadoPoliza.Vigente && p.Estado != EstadoPoliza.Renovada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_SUSPENDER_NO_VIGENTE"));

            _estadoAnterior = p.Estado;
            _fechaSuspensionAnterior = p.FechaSuspension;

            p.Estado = EstadoPoliza.Suspendida;
            p.FechaSuspension = DateTime.Now;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.Suspender,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                Motivo = _motivo,
                DatosAnteriores = $"Estado={_estadoAnterior}",
                DatosNuevos = "Estado=Suspendida"
            });
        }

        public void Deshacer(Poliza p)
        {
            p.Estado = _estadoAnterior;
            p.FechaSuspension = _fechaSuspensionAnterior;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
