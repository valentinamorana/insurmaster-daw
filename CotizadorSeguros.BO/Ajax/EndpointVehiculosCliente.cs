using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CotizadorSeguros.BO.Ajax
{
    // A-02: vehiculos activos del cliente elegido en Cotizar, sin recargar la pagina
    // (VehiculosCliente.ashx + Scripts/vehiculos-cliente.js). Solo devuelve
    // vehiculos del cliente pedido (BO_Vehiculo.ListarParaCotizar, que repite el
    // control de COTIZAR). Al calcular, BO_Cotizacion.Cotizar vuelve a controlar
    // que cada vehiculo elegido sea de ese cliente: no se confia en el navegador.
    public sealed class EndpointVehiculosCliente : EndpointAjax
    {
        public const int Maximo = 30;

        protected override string Patente => BO_Cotizacion.PatenteCotizar;
        protected override string ClaveLimite => "AjaxVehiculosCliente";
        public override int MaxPorMinuto => Maximo;

        protected override RespuestaAjax Atender(PedidoAjax p)
        {
            if (!int.TryParse(p.Dato("clienteId"), NumberStyles.None, CultureInfo.InvariantCulture, out var clienteId) || clienteId <= 0)
                return Error(400, Textos.T("COTIZAR_VAL_CLIENTE"));
            if (!Permitir(p)) return ErrorLimite();

            var vehiculos = new BO_Vehiculo().ListarParaCotizar(clienteId);
            var lista = vehiculos.Select(v => new Dictionary<string, object>
            {
                { "id", v.Id },
                { "patente", v.Patente },
                { "marca", v.Marca },
                { "modelo", v.Modelo },
                { "anio", v.AnioFabricacion },
                { "tipo", SujetoIdioma.Actual.TraducirCodigo("TIPOVEHICULO_", v.TipoVehiculo) },
                { "texto", BO_Vehiculo.TextoParaElegir(v) }
            }).ToList();

            return Ok(new Dictionary<string, object>
            {
                { "clienteId", clienteId },
                { "vehiculos", lista },
                { "mensaje", lista.Count == 0
                    ? Textos.T("COTIZAR_LBL_SIN_VEHICULOS")
                    : Textos.T("COTIZAR_MSG_VEHICULOS_CARGADOS", lista.Count) }
            });
        }
    }
}
