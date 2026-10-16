using System;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class ActivarPolizaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private EstadoPoliza _estadoAnterior;
        private DateTime? _fechaActivacionAnterior;
        // Ejecutar borra FechaSuspension: sin guardarla, deshacer la reactivacion
        // dejaba una poliza Suspendida sin fecha de suspension.
        private DateTime? _fechaSuspensionAnterior;
        public TipoEndoso TipoEndoso => TipoEndoso.Activar;
        public string Descripcion => Textos.T("ENDOSO_DESC_ACTIVAR");
        public int? EndosoId { get; private set; }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada || p.Estado == EstadoPoliza.Anulada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_ACTIVAR_CANCELADA"));
            // Reactivar es el inverso de suspender. Sobre una poliza que ya estaba
            // vigente no cambiaba nada y aun asi dejaba un endoso en el historial.
            if (p.Estado != EstadoPoliza.Suspendida)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_ACTIVAR_NO_SUSPENDIDA"));

            _estadoAnterior = p.Estado;
            _fechaActivacionAnterior = p.FechaActivacion;
            _fechaSuspensionAnterior = p.FechaSuspension;

            p.Estado = EstadoPoliza.Vigente;
            p.FechaActivacion = DateTime.Now;
            p.FechaSuspension = null;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.Activar,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                DatosAnteriores = $"Estado={_estadoAnterior}",
                DatosNuevos = $"Estado=Vigente"
            });
        }

        public void Deshacer(Poliza p)
        {
            p.Estado = _estadoAnterior;
            p.FechaActivacion = _fechaActivacionAnterior;
            p.FechaSuspension = _fechaSuspensionAnterior;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
