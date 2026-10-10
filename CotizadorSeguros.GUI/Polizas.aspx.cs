using System;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Documentos;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Polizas : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "EMITIR_POLIZA", "ENDOSAR_POLIZA" };

        private readonly BO_Poliza _bo = new BO_Poliza();
        private readonly BO_Cotizacion _boCot = new BO_Cotizacion();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarEstadosFiltro();
                CargarListado();
                int cotId;
                if (int.TryParse(Request.QueryString["emitir"], out cotId) && cotId > 0)
                    PrepararEmision(cotId);
            }
        }

        private void CargarListado()
        {
            var texto = TxtBuscar.Text.Trim();
            var estado = DdlFiltroEstado.SelectedValue;
            var vigenteAl = DateTime.TryParse(TxtFiltroDesde.Text, out var fecha) ? fecha.Date : (DateTime?)null;
            var lista = _bo.Listar()
                .Where(p => Contiene(texto, p.NumeroPoliza, p.Cliente?.NombreCompleto, p.Cliente?.Dni, p.Producto?.Nombre))
                .Where(p => estado == "" || p.Estado.ToString() == estado)
                .Where(p => vigenteAl == null || (p.FechaInicio.Date <= vigenteAl && p.FechaFin.Date >= vigenteAl))
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = T("LBL_RESULTADOS", lista.Count);
        }

        private void CargarEstadosFiltro()
        {
            DdlFiltroEstado.Items.Clear();
            var todos = new ListItem(T("LBL_TODOS"), "");
            todos.Attributes[AtributoClave] = "LBL_TODOS";
            DdlFiltroEstado.Items.Add(todos);
            foreach (var nombre in Enum.GetNames(typeof(EstadoPoliza)))
                DdlFiltroEstado.Items.Add(new ListItem(nombre, nombre));
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            CargarListado();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = TxtFiltroDesde.Text = "";
            DdlFiltroEstado.SelectedIndex = 0;
            Grid.PageIndex = 0;
            CargarListado();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            CargarListado();
        }

        // Busqueda de texto libre: el termino tiene que aparecer en alguno de los campos.
        private static bool Contiene(string termino, params string[] campos) =>
            termino.Length == 0
            || campos.Any(c => c != null && c.IndexOf(termino, StringComparison.OrdinalIgnoreCase) >= 0);

        private void PrepararEmision(int cotId)
        {
            var c = _boCot.ObtenerPorId(cotId);
            if (c == null) { Mensaje(T("POLIZAS_MSG_COT_NO_ENCONTRADA"), "alert-danger"); return; }
            HfCotId.Value = c.Id.ToString();
            LitNumeroCot.Text = c.NumeroCotizacion;
            LitClienteCot.Text = c.Cliente?.NombreCompleto ?? "-";
            LitPrimaCot.Text = c.PrimaFinal.ToString("C2");
            PanelEmitir.Visible = true;
        }

        protected void BtnEmitir_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                int cotId = int.Parse(HfCotId.Value);
                var p = _bo.Emitir(cotId, DdlFormaPago.SelectedValue);
                Mensaje(T("POLIZAS_MSG_EMITIDA", p.NumeroPoliza), "alert-success");
                PanelEmitir.Visible = false;
                CargarListado();
            }
            catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
        }

        protected void BtnCancelarEmision_Click(object sender, EventArgs e) => PanelEmitir.Visible = false;

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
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
