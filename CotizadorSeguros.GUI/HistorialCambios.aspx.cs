using System;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Historial de cambios general (M-05): solo el webmaster. El de un cliente, vehiculo o
    // usuario esta en una pestana de su dialogo (CambiosRegistro.ascx).
    public partial class HistorialCambios : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_HistorialCambios.Patente };

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            DdlTabla.Items.Clear();
            DdlTabla.Items.Add(new ListItem(T("CAMBIOS_LBL_TODAS"), ""));
            foreach (var t in BO_HistorialCambios.Tablas) DdlTabla.Items.Add(new ListItem(BO_HistorialCambios.TablaTexto(t), t));
            DdlUsuario.Items.Clear();
            DdlUsuario.Items.Add(new ListItem(T("INCIDENCIAS_LBL_TODOS"), ""));
            foreach (var u in BO_HistorialCambios.ListarUsuarios()) DdlUsuario.Items.Add(new ListItem(u.Value, u.Key.ToString()));
            Cargar();
        }

        // null si una fecha no se entiende (ya mostro el mensaje).
        private FiltroCambios LeerFiltro()
        {
            var f = new FiltroCambios { Pagina = GridCambios.PageIndex + 1, TamanioPagina = GridCambios.PageSize };
            if (DdlTabla.SelectedValue != "") f.Tabla = DdlTabla.SelectedValue;
            if (int.TryParse(DdlUsuario.SelectedValue, out var u)) f.UsuarioId = u;
            if (TryFecha(TxtDesde.Text, out var desde)) f.Desde = desde;
            else if (!string.IsNullOrWhiteSpace(TxtDesde.Text)) { Mensaje(T("BITACORA_VAL_RANGO"), "alert-warning"); return null; }
            if (TryFecha(TxtHasta.Text, out var hasta)) f.Hasta = hasta;
            else if (!string.IsNullOrWhiteSpace(TxtHasta.Text)) { Mensaje(T("BITACORA_VAL_RANGO"), "alert-warning"); return null; }
            return f;
        }

        private void Cargar()
        {
            var f = LeerFiltro();
            if (f == null) return;
            try
            {
                var r = BO_HistorialCambios.Listar(f);
                GridCambios.VirtualItemCount = r.Total;   // la base devuelve solo la pagina pedida
                GridCambios.DataSource = r.Cambios;
                GridCambios.DataBind();
                LitTotal.Text = T("CAMBIOS_PDF_TOTAL", r.Total);
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnFiltrar_Click(object sender, EventArgs e)
        {
            GridCambios.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            DdlTabla.SelectedIndex = DdlUsuario.SelectedIndex = 0;
            TxtDesde.Text = TxtHasta.Text = "";
            GridCambios.PageIndex = 0;
            Cargar();
        }

        protected void GridCambios_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridCambios.PageIndex = e.NewPageIndex;
            Cargar();
        }

        protected void BtnPdf_Click(object sender, EventArgs e)
        {
            var f = LeerFiltro();
            if (f == null) return;
            byte[] bytes;
            try { bytes = BO_HistorialCambios.ExportarPdf(f); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); return; }
            Response.Clear();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", $"attachment;filename=historial_cambios_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
            Response.BinaryWrite(bytes);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }

        protected static string Usuario(object c) => BO_HistorialCambios.Usuario((AuditoriaCambio)c);
        protected static string Tabla(object c) => BO_HistorialCambios.TablaTexto(((AuditoriaCambio)c).Tabla);
        protected static string Campo(object c) => BO_HistorialCambios.CampoTexto((AuditoriaCambio)c);
        protected static string Antes(object c) => BO_HistorialCambios.Valor((AuditoriaCambio)c, ((AuditoriaCambio)c).ValorAnterior);
        protected static string Despues(object c) => BO_HistorialCambios.Valor((AuditoriaCambio)c, ((AuditoriaCambio)c).ValorNuevo);

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
