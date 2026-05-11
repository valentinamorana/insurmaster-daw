using System;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Documentos;

namespace CotizadorSeguros.GUI
{
    public partial class Polizas : System.Web.UI.Page
    {
        private readonly BO_Poliza _bo = new BO_Poliza();
        private readonly BO_Cotizacion _boCot = new BO_Cotizacion();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                CargarListado();
                int cotId;
                if (int.TryParse(Request.QueryString["emitir"], out cotId) && cotId > 0)
                    PrepararEmision(cotId);
            }
        }

        private void CargarListado()
        {
            Grid.DataSource = _bo.Listar();
            Grid.DataBind();
        }

        private void PrepararEmision(int cotId)
        {
            var c = _boCot.ObtenerPorId(cotId);
            if (c == null) { Mensaje("Cotización no encontrada", "alert-danger"); return; }
            HfCotId.Value = c.Id.ToString();
            LitNumeroCot.Text = c.NumeroCotizacion;
            LitClienteCot.Text = c.Cliente?.NombreCompleto ?? "-";
            LitPrimaCot.Text = c.PrimaFinal.ToString("C2");
            PanelEmitir.Visible = true;
        }

        protected void BtnEmitir_Click(object sender, EventArgs e)
        {
            try
            {
                int cotId = int.Parse(HfCotId.Value);
                var p = _bo.Emitir(cotId, DdlFormaPago.SelectedValue);
                Mensaje($"Póliza {p.NumeroPoliza} emitida.", "alert-success");
                PanelEmitir.Visible = false;
                CargarListado();
            }
            catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
        }

        protected void BtnCancelarEmision_Click(object sender, EventArgs e) => PanelEmitir.Visible = false;

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "DescargarPdf")
            {
                var p = _bo.ObtenerPorId(id);
                if (p == null) return;
                var bytes = new GeneradorPdfPoliza().Generar(p);
                Response.Clear();
                Response.ContentType = "application/pdf";
                Response.AddHeader("Content-Disposition", $"attachment;filename={p.NumeroPoliza}.pdf");
                Response.BinaryWrite(bytes);
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
