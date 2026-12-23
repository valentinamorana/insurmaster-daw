using System;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Cuotas vencidas (M-04) y registro del pago de una cuota. Con ?cuota=N muestra el
    // formulario de pago; si se llego desde la poliza (&de=poliza) al terminar vuelve a ella.
    // La BO vuelve a controlar permisos y reglas en cada operacion.
    public partial class CuotasVencidas : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_Cuota.PatenteRegistrarPago };

        private const string ClaveMensaje = "CuotaMensaje";
        private readonly BO_Cuota _bo = new BO_Cuota();

        private bool VieneDePoliza => Request.QueryString["de"] == "poliza";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            LblSub.Text = HttpUtility.HtmlEncode(T("CUOTAS_SUB_VENCIDAS", BO_Configuracion.Entero(BO_Cuota.ClaveDiasMora)));
            Cargar();
            if (int.TryParse(Request.QueryString["cuota"], out var id) && id > 0) PrepararPago(id);
            if (Session[ClaveMensaje] is string pendiente)
            {
                Session.Remove(ClaveMensaje);
                Mensaje(pendiente, "alert-success");
            }
        }

        private void Cargar()
        {
            var termino = TxtBuscar.Text.Trim();
            GridCuotas.DataSource = _bo.ListarVencidas().Where(c => Contiene(termino, c.NumeroPoliza, c.NombreCliente)).ToList();
            GridCuotas.DataBind();
        }

        protected void BtnFiltrar_Click(object sender, EventArgs e)
        {
            GridCuotas.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            GridCuotas.PageIndex = 0;
            Cargar();
        }

        protected void GridCuotas_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridCuotas.PageIndex = e.NewPageIndex;
            Cargar();
        }

        // ---- Pago ----

        private void PrepararPago(int id)
        {
            try
            {
                var c = _bo.ObtenerParaPagar(id);
                HfId.Value = id.ToString();
                LblPagoTitulo.Text = HttpUtility.HtmlEncode(T("CUOTAS_TIT_PAGO", c.Numero, c.TotalCuotas, c.NumeroPoliza));
                LitCliente.Text = c.NombreCliente;
                LitVence.Text = Formato.Fecha(c.FechaVencimiento);
                LitImporte.Text = Formato.Moneda(c.Importe);
                DdlMedio.Items.Clear();
                DdlMedio.Items.Add(new ListItem(T("LBL_SELECCIONAR"), ""));
                foreach (var m in Enum.GetValues(typeof(MedioPago)))
                    DdlMedio.Items.Add(new ListItem(TCodigo("MEDIOPAGO_", m.ToString()), m.ToString()));
                LnkCancelar.NavigateUrl = VieneDePoliza ? "PolizaDetalle.aspx?id=" + c.PolizaId : "CuotasVencidas.aspx";
                // D-04: un pago registrado no se deshace.
                BtnPagar.OnClientClick = ConfirmarAccion(new Confirmacion
                {
                    Titulo = T("CUOTAS_BTN_PAGAR"),
                    Mensaje = T("CUOTAS_CONFIRMAR_PAGAR"),
                    Boton = T("CUOTAS_BTN_PAGAR"),
                    Irreversible = true,
                    GrupoValidacion = "Pago"
                }.Con(T("CONFIRMAR_LBL_POLIZA"), c.NumeroPoliza)
                 .Con(T("CUOTAS_COL_NUMERO"), c.Numero + "/" + c.TotalCuotas)
                 .Con(T("CUOTAS_COL_IMPORTE"), Formato.Moneda(c.Importe)));
                PnlPago.Visible = true;
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnPagar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                Enum.TryParse(DdlMedio.SelectedValue, out MedioPago medio);
                var c = _bo.ObtenerParaPagar(LeerId(HfId.Value));
                var reactivada = _bo.RegistrarPago(c.Id, medio);
                var texto = T(reactivada ? "CUOTAS_MSG_PAGADA_REACTIVADA" : "CUOTAS_MSG_PAGADA", c.Numero, c.TotalCuotas, c.NumeroPoliza);
                // Post/Redirect/Get: F5 repite la consulta y no el pago.
                if (VieneDePoliza) Session["PolizaMensaje_" + c.PolizaId] = new[] { texto, "alert-success" };
                else Session[ClaveMensaje] = texto;
                Response.Redirect(VieneDePoliza ? "PolizaDetalle.aspx?id=" + c.PolizaId : "CuotasVencidas.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected static string Atraso(object cuota) => Formato.Numero(((Cuota)cuota).DiasDeAtraso(DateTime.Today));
        protected static string EstadoCss(object v) => EstadoVisual.Css(v);

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
