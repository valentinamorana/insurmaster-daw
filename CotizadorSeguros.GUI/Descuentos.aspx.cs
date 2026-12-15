using System;
using System.Linq;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Descuentos : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_DESCUENTO" };

        private const string Modal = "modalDescuento";

        private readonly BO_Descuento _bo = new BO_Descuento();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var tipo = DdlFiltroTipo.SelectedValue;
            var lista = _bo.Listar()
                .Where(d => Contiene(texto, d.Codigo, d.Nombre, d.Descripcion))
                .Where(d => tipo == "" || ((int)d.Tipo).ToString() == tipo)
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

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                int id = LeerId(HfId.Value);
                var d = id > 0 ? _bo.ObtenerPorId(id) : new Descuento();
                if (d == null) throw new ExcepcionNegocio(T("ERR_DATOS_PANTALLA"));
                d.Codigo = TxtCodigo.Text;   // BO_Descuento lo normaliza (trim + mayusculas)
                d.Nombre = TxtNombre.Text.Trim();
                d.Tipo = (TipoDescuento)int.Parse(DdlTipo.SelectedValue);
                d.Valor = ParseDec(TxtValor.Text) ?? 0m;
                d.ValorExtra = ParseDec(TxtValorExtra.Text);
                d.MontoMinimo = ParseDec(TxtMontoMin.Text);
                d.FechaInicioVigencia = ParseDate(TxtFIni.Text);
                d.FechaFinVigencia = ParseDate(TxtFFin.Text);
                d.RequiereAprobacion = ChkAprob.Checked;
                d.Descripcion = TxtDesc.Text;
                if (d.Id == 0) _bo.Alta(d); else _bo.Modificar(d, HfVersion.Value);
                Mensaje(T("DESCUENTOS_MSG_GUARDADO"), "alert-success");
                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(MensajeError(ex));
                AbrirModal(Modal);
            }
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            Limpiar();
            AbrirModal(Modal);
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var d = _bo.ObtenerPorId(id); if (d == null) return;
                HfId.Value = d.Id.ToString();
                HfVersion.Value = Concurrencia.Version(d);
                TxtCodigo.Text = d.Codigo;
                TxtNombre.Text = d.Nombre;
                DdlTipo.SelectedValue = ((int)d.Tipo).ToString();
                TxtValor.Text = TextoDecimal(d.Valor);
                TxtValorExtra.Text = TextoDecimal(d.ValorExtra);
                TxtMontoMin.Text = TextoDecimal(d.MontoMinimo);
                TxtFIni.Text = d.FechaInicioVigencia?.ToString(FormatoFecha);
                TxtFFin.Text = d.FechaFinVigencia?.ToString(FormatoFecha);
                ChkAprob.Checked = d.RequiereAprobacion;
                TxtDesc.Text = d.Descripcion;
                Etiquetar(tituloModal, "DESCUENTOS_TIT_EDITAR", d.Id);
                Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                AbrirModal(Modal);
            }
            else if (e.CommandName == "Eliminar")
            {
                try { _bo.Baja(id); Mensaje(T("DESCUENTOS_MSG_BAJA"), "alert-success"); Cargar(); }
                catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            }
        }

        protected void CvalVigencia_ServerValidate(object source, ServerValidateEventArgs args)
        {
            bool okIni = TryFecha(TxtFIni.Text, out var ini);
            bool okFin = TryFecha(TxtFFin.Text, out var fin);

            // Una fecha valida pero anterior a 1900 tiene su propio mensaje. La clave
            // se fija en cada validacion porque queda en el ViewState.
            Etiquetar((WebControl)source, FechaAnteriorA1900(TxtFIni.Text) || FechaAnteriorA1900(TxtFFin.Text)
                ? "ERR_DESCUENTO_FECHA_RANGO" : "DESCUENTOS_VAL_VIGENCIA");

            if ((!okIni && !string.IsNullOrWhiteSpace(TxtFIni.Text)) ||
                (!okFin && !string.IsNullOrWhiteSpace(TxtFFin.Text)))
            {
                args.IsValid = false;
                return;
            }

            // Formato: responsabilidad de la pantalla. La regla inicio <= fin es de
            // negocio y vive en BO_Descuento (que la vuelve a controlar al guardar).
            args.IsValid = BO_Descuento.VigenciaValida(okIni ? ini : (DateTime?)null, okFin ? fin : (DateTime?)null);
        }

        private static decimal? ParseDec(string s)
        {
            return LeerDecimal(s);
        }
        private static DateTime? ParseDate(string s)
        {
            DateTime d;
            if (!string.IsNullOrWhiteSpace(s) && TryFecha(s, out d)) return d;
            return null;
        }

        private void Limpiar()
        {
            HfId.Value = "0";
            HfVersion.Value = "";
            TxtCodigo.Text = TxtNombre.Text = TxtValor.Text = TxtValorExtra.Text = TxtMontoMin.Text = "";
            TxtFIni.Text = TxtFFin.Text = TxtDesc.Text = "";
            ChkAprob.Checked = false; DdlTipo.SelectedIndex = 0;
            Etiquetar(tituloModal, "DESCUENTOS_TIT_NUEVO");
            Etiquetar(BtnGuardar, "DESCUENTOS_BTN_CREAR");
            PanelErrorModal.Visible = false;
        }

        private void ErrorEnDialogo(string texto)
        {
            PanelErrorModal.Visible = true;
            PanelErrorModal.Controls.Clear();
            PanelErrorModal.Controls.Add(new System.Web.UI.LiteralControl(
                System.Web.HttpUtility.HtmlEncode(texto)));
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
