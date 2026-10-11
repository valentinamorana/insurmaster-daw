using System;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class CancelarPolizaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly string _motivo;
        private EstadoPoliza _estadoAnterior;
        private DateTime? _fechaCancelacionAnterior;
        private string _motivoAnterior;

        public TipoEndoso TipoEndoso => TipoEndoso.Cancelar;
        public string Descripcion => string.IsNullOrEmpty(_motivo)
            ? Textos.T("ENDOSO_DESC_CANCELAR")
            : Textos.T("ENDOSO_DESC_CANCELAR_MOTIVO", _motivo);
        public int? EndosoId { get; private set; }

        public CancelarPolizaCommand(string motivo)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_CANCELAR_MOTIVO"));
            _motivo = motivo;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_YA_CANCELADA"));

            _estadoAnterior = p.Estado;
            _fechaCancelacionAnterior = p.FechaCancelacion;
            _motivoAnterior = p.MotivoCancelacion;

            p.Estado = EstadoPoliza.Cancelada;
            p.FechaCancelacion = DateTime.Now;
            p.MotivoCancelacion = _motivo;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.Cancelar,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                Motivo = _motivo,
                DatosAnteriores = $"Estado={_estadoAnterior}",
                DatosNuevos = "Estado=Cancelada"
            });
        }

        public void Deshacer(Poliza p)
        {
            p.Estado = _estadoAnterior;
            p.FechaCancelacion = _fechaCancelacionAnterior;
            p.MotivoCancelacion = _motivoAnterior;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
