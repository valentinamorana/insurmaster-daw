using CotizadorSeguros.BO.Ajax;

namespace CotizadorSeguros.GUI
{
    // A-02: vehiculos del cliente elegido en Cotizar.aspx sin recargar la pagina
    // (Scripts/vehiculos-cliente.js). POST del propio sitio, sesion, COTIZAR
    // (tambien en la BO) y limite por minuto: ver EndpointVehiculosCliente.
    public class VehiculosClienteHandler : ManejadorAjax
    {
        protected override EndpointAjax CrearEndpoint() => new EndpointVehiculosCliente();
    }
}
