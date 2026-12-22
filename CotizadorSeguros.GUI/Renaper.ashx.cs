using CotizadorSeguros.BO.Ajax;

namespace CotizadorSeguros.GUI
{
    // A-01: consulta al padron sin recargar Clientes.aspx (Scripts/renaper.js).
    // POST del propio sitio, sesion, ABM_CLIENTE (tambien en la BO), DNI de 8 a 10
    // digitos y hasta 20 consultas por minuto por sesion: ver EndpointRenaper.
    public class RenaperHandler : ManejadorAjax
    {
        protected override EndpointAjax CrearEndpoint() => new EndpointRenaper();
    }
}
