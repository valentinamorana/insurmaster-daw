using System;
using System.Linq;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Productos : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_PRODUCTO" };

        private const string Modal = "modalProducto";

        private readonly BO_Producto _bo = new BO_Producto();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var tipo = DdlFiltroTipo.SelectedValue;
            var lista = _bo.Listar()
                .Where(p => Contiene(texto, p.Nombre, p.TipoSeguro, p.Descripcion))
                .Where(p => tipo == "" || p.TipoSeguro == tipo)
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroTipo.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            Limpiar();
            AbrirModal(Modal);
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }

            try
            {
                int id = LeerId(HfId.Value);
                var p = id > 0 ? _bo.ObtenerPorId(id) : new Producto();
                if (p == null) throw new CotizadorSeguros.Entity.ExcepcionNegocio(T("ERR_DATOS_PANTALLA"));
                p.Nombre = TxtNombre.Text.Trim();
                p.TipoSeguro = DdlTipoSeguro.SelectedValue;
                if (!TryDecimal(TxtPrima.Text, out var primaBase)) throw new ExcepcionNegocio(T("PRODUCTOS_VAL_PRIMA_FORMATO"));
                p.PrimaBase = primaBase;
                p.EdadMinima = int.Parse(TxtEdadMin.Text);
                p.EdadMaxima = int.Parse(TxtEdadMax.Text);
                p.AnioMinimoVehiculo = int.Parse(TxtAnioMin.Text);
                p.Descripcion = TxtDesc.Text;

                if (p.Id == 0) { _bo.Alta(p); Mensaje(T("PRODUCTOS_MSG_CREADO"), "alert-success"); }
                else { _bo.Modificar(p, HfVersion.Value); Mensaje(T("PRODUCTOS_MSG_ACTUALIZADO"), "alert-success"); }

                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(MensajeError(ex));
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
                    var p = _bo.ObtenerPorId(id);
                    if (p == null) return;
                    HfId.Value = p.Id.ToString();
                    HfVersion.Value = Concurrencia.Version(p);
                    TxtNombre.Text = p.Nombre;
                    if (DdlTipoSeguro.Items.FindByValue(p.TipoSeguro) != null) DdlTipoSeguro.SelectedValue = p.TipoSeguro;
                    TxtPrima.Text = TextoDecimal(p.PrimaBase);
                    TxtEdadMin.Text = p.EdadMinima.ToString();
                    TxtEdadMax.Text = p.EdadMaxima.ToString();
                    TxtAnioMin.Text = p.AnioMinimoVehiculo.ToString();
                    TxtDesc.Text = p.Descripcion;
                    Etiquetar(tituloModal, "PRODUCTOS_TIT_EDITAR", p.Nombre);
                    Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                    PanelErrorModal.Visible = false;
                    AbrirModal(Modal);
                }
                else if (e.CommandName == "Eliminar")
                {
                    _bo.Baja(id);
                    Mensaje(T("PRODUCTOS_MSG_BAJA"), "alert-success");
                    Cargar();
                }
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private void Limpiar()
        {
            HfId.Value = "0";
            HfVersion.Value = "";
            TxtNombre.Text = TxtPrima.Text = TxtDesc.Text = "";
            TxtEdadMin.Text = "18"; TxtEdadMax.Text = "75"; TxtAnioMin.Text = "1990";
            DdlTipoSeguro.SelectedIndex = 0;
            Etiquetar(tituloModal, "PRODUCTOS_TIT_NUEVO");
            Etiquetar(BtnGuardar, "PRODUCTOS_BTN_CREAR");
            PanelErrorModal.Visible = false;
        }

        private void ErrorEnDialogo(string texto)
        {
            PanelErrorModal.Visible = true;
            PanelErrorModal.Controls.Clear();
            PanelErrorModal.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
