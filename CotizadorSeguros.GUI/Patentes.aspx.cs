using System;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Patentes : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_PATENTE" };

        private const string Modal = "modalPatente";

        private readonly BO_Patente _bo = new BO_Patente();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var origen = DdlFiltroOrigen.SelectedValue;
            var lista = _bo.ListarPatentes()
                .Where(p => Contiene(texto, p.Codigo, p.Nombre))
                .Where(p => origen == "" || p.EsSistema == (origen == "S"))
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = T("LBL_RESULTADOS", lista.Count);
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroOrigen.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        // Busqueda de texto libre: el termino tiene que aparecer en alguno de los campos.
        private static bool Contiene(string termino, params string[] campos) =>
            termino.Length == 0
            || campos.Any(c => c != null && c.IndexOf(termino, StringComparison.OrdinalIgnoreCase) >= 0);

        // ---- Abrir el dialogo ----

        protected void BtnNueva_Click(object sender, EventArgs e)
        {
            PrepararAlta();
            AbrirModal(Modal);
        }

        private void PrepararAlta()
        {
            HfId.Value = "0";
            TxtCodigo.Text = TxtNombre.Text = "";
            TxtCodigo.Enabled = true;
            LblCodigoFijo.Visible = false;
            Etiquetar(tituloModal, "PATENTES_TIT_NUEVA");
            Etiquetar(BtnGuardar, "PATENTES_BTN_CREAR");
            PanelErrorModal.Visible = false;
        }

        private void PrepararEdicion(Patente patente)
        {
            HfId.Value = patente.Id.ToString();
            TxtCodigo.Text = patente.Codigo;
            TxtNombre.Text = patente.Nombre;

            // El codigo de una patente del sistema esta escrito en el PatentesRequeridas
            // de alguna pagina: cambiarlo la dejaria inaccesible para todos.
            TxtCodigo.Enabled = !patente.EsSistema;
            LblCodigoFijo.Visible = patente.EsSistema;

            Etiquetar(tituloModal, "PATENTES_TIT_EDITAR");
            Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
            PanelErrorModal.Visible = false;
        }

        // ---- Guardar ----

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }

            try
            {
                int id = int.Parse(HfId.Value);
                if (id > 0)
                {
                    _bo.ActualizarPatente(id, TxtCodigo.Text, TxtNombre.Text);
                    Mensaje(T("PATENTES_MSG_ACTUALIZADA"), "alert-success");
                }
                else
                {
                    _bo.CrearPatente(TxtCodigo.Text, TxtNombre.Text);
                    Mensaje(T("PATENTES_MSG_CREADA"), "alert-success");
                }
                Cargar();   // el dialogo no se reabre: queda cerrado tras guardar
            }
            catch (Exception ex)
            {
                // El rechazo se muestra dentro del dialogo, que vuelve con lo que
                // el usuario habia cargado.
                PanelErrorModal.Visible = true;
                PanelErrorModal.Controls.Clear();
                PanelErrorModal.Controls.Add(new System.Web.UI.LiteralControl(
                    System.Web.HttpUtility.HtmlEncode(ex.Message)));
                AbrirModal(Modal);
            }
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            int id = int.Parse(e.CommandArgument.ToString());
            try
            {
                if (e.CommandName == "Editar")
                {
                    var patente = _bo.ObtenerComponente(id) as Patente;
                    if (patente == null) return;
                    PrepararEdicion(patente);
                    AbrirModal(Modal);
                }
                else if (e.CommandName == "Baja")
                {
                    _bo.Baja(id);
                    Mensaje(T("PATENTES_MSG_BAJA"), "alert-success");
                    Cargar();
                }
            }
            catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
