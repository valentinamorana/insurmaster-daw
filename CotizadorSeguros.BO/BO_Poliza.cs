using System;
using System.Collections.Generic;
using CotizadorSeguros.BO.Endosos;
using CotizadorSeguros.BO.Factories;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Poliza
    {
        private readonly DAL_Poliza _dal = new DAL_Poliza();
        private readonly DAL_Cotizacion _dalCot = new DAL_Cotizacion();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();

        public List<Poliza> Listar() => _dal.Listar();
        public Poliza ObtenerPorId(int id) => _dal.ObtenerPorId(id);
        public Poliza ObtenerPorNumero(string numero) => _dal.ObtenerPorNumero(numero);

        public Poliza Emitir(int cotizacionId, string formaPago = "CONTADO")
        {
            var c = _dalCot.ObtenerPorId(cotizacionId);
            if (c == null) throw new ExcepcionNegocio("Cotizacion no existe");

            // Validaciones
            if (c.Estado != EstadoCotizacion.Activa) throw new ExcepcionNegocio("Cotizacion no esta activa");
            if (c.VigenteHasta < DateTime.Today) throw new ExcepcionNegocio("Cotizacion vencida");

            var poliza = PolizaFactory.CrearDesdeCotizacion(c, formaPago);
            _dal.Alta(poliza);
            poliza.DVH = VerificadorIntegridad.CalcularDVH(poliza);
            _dal.ActualizarDVH(poliza.Id, poliza.DVH);
            VerificadorIntegridad.RecalcularDVVPoliza();

            _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = poliza.Id,
                TipoEndoso = TipoEndoso.Activar,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                Motivo = "Emision",
                DatosNuevos = $"NumeroPoliza={poliza.NumeroPoliza};Prima={poliza.Prima:F2}"
            });

            _dalCot.ActualizarEstado(cotizacionId, EstadoCotizacion.Convertida, Auditoria.UsuarioActual());
            var cActualizada = _dalCot.ObtenerPorId(cotizacionId, incluirRelaciones: false);
            if (cActualizada != null)
            {
                cActualizada.DVH = VerificadorIntegridad.CalcularDVH(cActualizada);
                _dalCot.ActualizarDVH(cotizacionId, cActualizada.DVH);
            }
            VerificadorIntegridad.RecalcularDVVCotizacion();

            BO_Bitacora.LogEmision(poliza.Id, poliza.NumeroPoliza, poliza.Prima);
            return poliza;
        }

        // ========== ENDOSOS ==========

        public void EjecutarEndoso(int polizaId, IPolizaCommand comando, PolizaCommandInvoker invoker = null)
        {
            var poliza = _dal.ObtenerPorId(polizaId);
            if (poliza == null) throw new ExcepcionNegocio("Poliza no existe");
            if (invoker != null) invoker.EjecutarComando(comando, poliza);
            else comando.Ejecutar(poliza);

            poliza.DVH = VerificadorIntegridad.CalcularDVH(poliza);
            _dal.ActualizarDVH(polizaId, poliza.DVH);
            VerificadorIntegridad.RecalcularDVVPoliza();

            BO_Bitacora.LogEndoso(comando.GetType().Name, polizaId,
                $"poliza={poliza.NumeroPoliza ?? polizaId.ToString()} estado={poliza.Estado}");
        }

        public IPolizaCommand DeshacerUltimoEndoso(int polizaId, PolizaCommandInvoker invoker)
        {
            if (invoker == null) throw new ExcepcionEndoso("Invoker requerido para deshacer.");
            var poliza = _dal.ObtenerPorId(polizaId);
            if (poliza == null) throw new ExcepcionNegocio("Poliza no existe");
            var deshecho = invoker.DeshacerUltimo(poliza);

            poliza.DVH = VerificadorIntegridad.CalcularDVH(poliza);
            _dal.ActualizarDVH(polizaId, poliza.DVH);
            VerificadorIntegridad.RecalcularDVVPoliza();

            BO_Bitacora.Log(TipoEventoBitacora.Endoso, "Poliza",
                $"Reversion de endoso {deshecho?.GetType().Name} en Poliza #{polizaId}",
                SeveridadBitacora.Warning);
            return deshecho;
        }

        // Helpers que crean comandos directamente sin necesidad de Invoker (useful para llamadas one-shot)

        public void Suspender(int polizaId, string motivo) =>
            EjecutarEndoso(polizaId, new SuspenderPolizaCommand(motivo));

        public void Reactivar(int polizaId) =>
            EjecutarEndoso(polizaId, new ActivarPolizaCommand());

        public void Cancelar(int polizaId, string motivo) =>
            EjecutarEndoso(polizaId, new CancelarPolizaCommand(motivo));

        public void Renovar(int polizaId, int meses) =>
            EjecutarEndoso(polizaId, new RenovarPolizaCommand(meses));

        public void CambiarCobertura(int polizaId, int nuevoTipoCoberturaId) =>
            EjecutarEndoso(polizaId, new CambiarCoberturaCommand(nuevoTipoCoberturaId));

        public void AltaVehiculoFlota(int polizaId, int vehiculoId, decimal primaVehiculo) =>
            EjecutarEndoso(polizaId, new AltaVehiculoFlotaCommand(vehiculoId, primaVehiculo));

        public void BajaVehiculoFlota(int polizaId, int polizaVehiculoId, string motivo) =>
            EjecutarEndoso(polizaId, new BajaVehiculoFlotaCommand(polizaVehiculoId, motivo));

        public List<EndosoPoliza> ListarEndosos(int polizaId) => _dalEndoso.ListarPorPoliza(polizaId);
    }
}
