namespace CotizadorSeguros.GUI
{
    public partial class Siniestros
    {
        protected global::System.Web.UI.WebControls.HiddenField HfId;
        protected global::System.Web.UI.WebControls.HiddenField HfPolizaId;
        protected global::System.Web.UI.WebControls.Panel PanelMensaje;
        protected global::System.Web.UI.WebControls.Panel PnlDenuncia;
        protected global::System.Web.UI.WebControls.Label LblDenunciaTitulo;
        protected global::System.Web.UI.WebControls.DropDownList DdlVehiculo;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator RfvVehiculo;
        protected global::System.Web.UI.WebControls.DropDownList DdlTipoDenuncia;
        protected global::System.Web.UI.WebControls.TextBox TxtFechaOcurrencia;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator RfvFecha;
        protected global::System.Web.UI.WebControls.CustomValidator CvFecha;
        protected global::System.Web.UI.WebControls.TextBox TxtMontoEstimado;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator RfvMonto;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator RevMonto;
        protected global::System.Web.UI.WebControls.TextBox TxtDescripcion;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator RfvDescripcion;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator RevDescripcion;
        protected global::System.Web.UI.WebControls.Button BtnDenunciar;
        protected global::System.Web.UI.WebControls.HyperLink LnkVolverPoliza;
        protected global::System.Web.UI.WebControls.Panel PnlFiltros;
        protected global::System.Web.UI.WebControls.DropDownList DdlEstado;
        protected global::System.Web.UI.WebControls.DropDownList DdlTipo;
        protected global::System.Web.UI.WebControls.TextBox TxtDesde;
        protected global::System.Web.UI.WebControls.TextBox TxtHasta;
        protected global::System.Web.UI.WebControls.TextBox TxtBuscar;
        protected global::System.Web.UI.WebControls.Button BtnFiltrar;
        protected global::System.Web.UI.WebControls.Button BtnLimpiar;
        protected global::System.Web.UI.WebControls.GridView GridSiniestros;
        protected global::System.Web.UI.WebControls.Panel PnlDetalle;
        protected global::System.Web.UI.WebControls.Label LblDetalleTitulo;
        protected global::System.Web.UI.WebControls.Literal LitCliente;
        protected global::System.Web.UI.WebControls.Literal LitPoliza;
        protected global::System.Web.UI.WebControls.Literal LitVehiculo;
        protected global::System.Web.UI.WebControls.Literal LitTipo;
        protected global::System.Web.UI.WebControls.Literal LitOcurrencia;
        protected global::System.Web.UI.WebControls.Literal LitDenuncia;
        protected global::System.Web.UI.WebControls.Literal LitEstimado;
        protected global::System.Web.UI.WebControls.Literal LitAprobado;
        protected global::System.Web.UI.WebControls.Literal LitDescripcion;
        protected global::System.Web.UI.WebControls.Panel PnlResolver;
        protected global::System.Web.UI.WebControls.Panel PnlMontoAprobado;
        protected global::System.Web.UI.WebControls.TextBox TxtMontoAprobado;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator RevAprobado;
        protected global::System.Web.UI.WebControls.TextBox TxtComentario;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator RfvComentario;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator RevComentario;
        protected global::System.Web.UI.WebControls.Button BtnEvaluar;
        protected global::System.Web.UI.WebControls.Button BtnAprobar;
        protected global::System.Web.UI.WebControls.Button BtnRechazar;
        protected global::System.Web.UI.WebControls.Button BtnPagar;
        protected global::System.Web.UI.WebControls.GridView GridHistorial;
    }
}
