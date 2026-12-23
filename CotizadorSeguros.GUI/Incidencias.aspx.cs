using System;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Gestion de incidencias (RF-06): lista con filtros, detalle con historial, cambio
    // de estado con comentario obligatorio y responsable. Exige GESTIONAR_INCIDENCIAS;
    // la BO la vuelve a controlar en cada operacion.
    public partial class Incidencias : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_Incidencia.PatenteGestionar };

        private readonly BO_Incidencia _bo = new BO_Incidencia();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            LlenarFiltros();
            Cargar();
            // Link del correo de alerta (M-03).
            if (string.IsNullOrEmpty(Request.QueryString["id"])) return;
            HfId.Value = LeerId(Request.QueryString["id"]).ToString();
            MostrarDetalle();
        }

        private void LlenarFiltros()
        {
            Llenar(DdlEstado, Enum.GetValues(typeof(EstadoIncidencia)).Cast<object>(), VistaIncidencia.EstadoTexto);
            Llenar(DdlTipo, Enum.GetValues(typeof(TipoIncidencia)).Cast<object>(), VistaIncidencia.TipoTexto);
            Llenar(DdlSeveridad, Enum.GetValues(typeof(SeveridadBitacora)).Cast<object>(), VistaIncidencia.SeveridadTexto);
        }

        private void Llenar(DropDownList ddl, System.Collections.Generic.IEnumerable<object> valores, Func<object, string> texto)
        {
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem(T("INCIDENCIAS_LBL_TODOS"), ""));
            foreach (var v in valores) ddl.Items.Add(new ListItem(texto(v), v.ToString()));
        }

        private void Cargar()
        {
            var f = new FiltroIncidencia();
            if (Enum.TryParse(DdlEstado.SelectedValue, out EstadoIncidencia estado)) f.Estado = estado;
            if (Enum.TryParse(DdlTipo.SelectedValue, out TipoIncidencia tipo)) f.Tipo = tipo;
            if (Enum.TryParse(DdlSeveridad.SelectedValue, out SeveridadBitacora sev)) f.Severidad = sev;
            if (TryFecha(TxtDesde.Text, out var desde)) f.Desde = desde.Date;
            if (TryFecha(TxtHasta.Text, out var hasta)) f.Hasta = hasta.Date.AddDays(1);   // "hasta" inclusivo
            GridIncidencias.DataSource = _bo.Listar(f);
            GridIncidencias.DataBind();
        }

        protected void BtnFiltrar_Click(object sender, EventArgs e) => Cargar();

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            DdlEstado.SelectedIndex = DdlTipo.SelectedIndex = DdlSeveridad.SelectedIndex = 0;
            TxtDesde.Text = TxtHasta.Text = "";
            Cargar();
        }

        protected void GridIncidencias_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Ver") return;
            HfId.Value = LeerId(e.CommandArgument?.ToString()).ToString();
            MostrarDetalle();
        }

        private void MostrarDetalle()
        {
            try
            {
                var inc = _bo.ObtenerDetalle(LeerId(HfId.Value), out var historial);
                LblDetalleTitulo.Text = HttpUtility.HtmlEncode(inc.Numero + " · " + VistaIncidencia.Titulo(inc.Titulo)
                    + " · " + VistaIncidencia.EstadoTexto(inc.Estado));
                LitTipo.Text = VistaIncidencia.TipoTexto(inc.Tipo) + " · " + VistaIncidencia.SeveridadTexto(inc.Severidad);
                LitOrigen.Text = T("ORIGENINCIDENCIA_" + inc.Origen.ToString().ToUpperInvariant())
                    + (inc.Ocurrencias > 1 ? " · " + T("INCIDENCIAS_LBL_OCURRENCIAS", inc.Ocurrencias) : "");
                LitReportada.Text = inc.NombreReportadaPor ?? "-";
                LitTiempo.Text = TiempoTexto(inc);
                LitDescripcion.Text = inc.Descripcion ?? "";
                LitAcciones.Text = string.IsNullOrEmpty(inc.AccionesTomadas) ? "-" : inc.AccionesTomadas;

                DdlNuevoEstado.Items.Clear();
                foreach (EstadoIncidencia e in Enum.GetValues(typeof(EstadoIncidencia)))
                    if (BO_Incidencia.TransicionValida(inc.Estado, e))
                        DdlNuevoEstado.Items.Add(new ListItem(VistaIncidencia.EstadoTexto(e), e.ToString()));
                PnlCambioEstado.Visible = DdlNuevoEstado.Items.Count > 0;
                TxtComentario.Text = TxtAcciones.Text = "";

                DdlResponsable.Items.Clear();
                DdlResponsable.Items.Add(new ListItem(T("INCIDENCIAS_LBL_SIN_RESPONSABLE"), ""));
                foreach (var u in _bo.ListarResponsables())
                    DdlResponsable.Items.Add(new ListItem(u.NombreUsuario, u.Id.ToString()));
                var actual = inc.AsignadaA?.ToString() ?? "";
                if (DdlResponsable.Items.FindByValue(actual) != null) DdlResponsable.SelectedValue = actual;
                PnlAsignar.Visible = inc.Estado != EstadoIncidencia.Cerrada;

                GridHistorial.DataSource = historial;
                GridHistorial.DataBind();
                PnlDetalle.Visible = true;
            }
            catch (Exception ex)
            {
                PnlDetalle.Visible = false;
                Mensaje(MensajeError(ex), "alert-danger");
            }
        }

        // Tiempo de resolucion contra el objetivo de 4 horas.
        private string TiempoTexto(Incidencia inc)
        {
            if (!inc.TiempoResolucion.HasValue) return T("INCIDENCIAS_LBL_SIN_RESOLVER");
            var t = inc.TiempoResolucion.Value;
            var texto = $"{(int)t.TotalHours}:{t.Minutes:00} h";
            return texto + " · " + T(t.TotalMinutes <= BO_Incidencia.ObjetivoResolucionMinutos
                ? "INCIDENCIAS_LBL_EN_OBJETIVO" : "INCIDENCIAS_LBL_FUERA_OBJETIVO");
        }

        protected void BtnCambiarEstado_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { MostrarDetalle(); return; }
            try
            {
                var nuevo = (EstadoIncidencia)Enum.Parse(typeof(EstadoIncidencia), DdlNuevoEstado.SelectedValue);
                _bo.CambiarEstado(LeerId(HfId.Value), nuevo, TxtComentario.Text, TxtAcciones.Text);
                Mensaje(T("INCIDENCIAS_MSG_ESTADO"), "alert-success");
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            Cargar();
            MostrarDetalle();
        }

        protected void BtnAsignar_Click(object sender, EventArgs e)
        {
            try
            {
                int? responsable = int.TryParse(DdlResponsable.SelectedValue, out var r) ? r : (int?)null;
                _bo.Asignar(LeerId(HfId.Value), responsable, null);
                Mensaje(T("INCIDENCIAS_MSG_ASIGNADA"), "alert-success");
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            Cargar();
            MostrarDetalle();
        }

        protected static string EstadoTexto(object v) => VistaIncidencia.EstadoTexto(v);
        protected static string EstadoCss(object v) => VistaIncidencia.EstadoCss(v);
        protected static string TipoTexto(object v) => VistaIncidencia.TipoTexto(v);
        protected static string SeveridadTexto(object v) => VistaIncidencia.SeveridadTexto(v);
        protected static string Titulo(object v) => VistaIncidencia.Titulo(v);

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
