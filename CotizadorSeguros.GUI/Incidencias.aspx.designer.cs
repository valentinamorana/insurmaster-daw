namespace CotizadorSeguros.GUI
{
    public partial class Incidencias
    {
        protected global::System.Web.UI.WebControls.HiddenField HfId;
        protected global::System.Web.UI.WebControls.Panel PanelMensaje;
        protected global::System.Web.UI.WebControls.Panel PnlFiltros;
        protected global::System.Web.UI.WebControls.DropDownList DdlEstado;
        protected global::System.Web.UI.WebControls.DropDownList DdlTipo;
        protected global::System.Web.UI.WebControls.DropDownList DdlSeveridad;
        protected global::System.Web.UI.WebControls.TextBox TxtDesde;
        protected global::System.Web.UI.WebControls.TextBox TxtHasta;
        protected global::System.Web.UI.WebControls.Button BtnFiltrar;
        protected global::System.Web.UI.WebControls.Button BtnLimpiar;
        protected global::System.Web.UI.WebControls.GridView GridIncidencias;
        protected global::System.Web.UI.WebControls.Panel PnlDetalle;
        protected global::System.Web.UI.WebControls.Label LblDetalleTitulo;
        protected global::System.Web.UI.WebControls.Literal LitTipo;
        protected global::System.Web.UI.WebControls.Literal LitOrigen;
        protected global::System.Web.UI.WebControls.Literal LitReportada;
        protected global::System.Web.UI.WebControls.Literal LitTiempo;
        protected global::System.Web.UI.WebControls.Literal LitDescripcion;
        protected global::System.Web.UI.WebControls.Literal LitAcciones;
        protected global::System.Web.UI.WebControls.Panel PnlCambioEstado;
        protected global::System.Web.UI.WebControls.DropDownList DdlNuevoEstado;
        protected global::System.Web.UI.WebControls.TextBox TxtComentario;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator RfvComentario;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator RevComentario;
        protected global::System.Web.UI.WebControls.TextBox TxtAcciones;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator RevAcciones;
        protected global::System.Web.UI.WebControls.Button BtnCambiarEstado;
        protected global::System.Web.UI.WebControls.Panel PnlAsignar;
        protected global::System.Web.UI.WebControls.DropDownList DdlResponsable;
        protected global::System.Web.UI.WebControls.Button BtnAsignar;
        protected global::System.Web.UI.WebControls.GridView GridHistorial;
    }
}
