using System;
using System.Collections.Generic;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    // Configuracion del sistema (RF-09): solo el webmaster. Cada valor se valida por
    // rango en el navegador (RangeValidator), en el servidor (Page.IsValid) y en la BO,
    // que ademas registra cada cambio en la bitacora.
    public partial class Configuracion : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_Configuracion.Patente };

        protected void Page_Load(object sender, EventArgs e)
        {
            VsConfig.HeaderText = T("CONFIG_REVISAR");
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            try
            {
                RptParametros.DataSource = BO_Configuracion.Listar();
                RptParametros.DataBind();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected string AyudaId(RepeaterItem item) => "ayuda_" + item.ItemIndex;

        protected void RptParametros_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (!(e.Item.DataItem is ParametroConfiguracion p)) return;
            var nombre = T(p.ClaveNombre);
            var unidad = T(p.ClaveUnidad);
            var txt = (TextBox)e.Item.FindControl("TxtValor");
            var rv = (RangeValidator)e.Item.FindControl("RvValor");
            var rfv = (RequiredFieldValidator)e.Item.FindControl("RfvValor");

            ((Label)e.Item.FindControl("LblNombre")).Text = HttpUtility.HtmlEncode(nombre);
            ((Literal)e.Item.FindControl("LitUnidad")).Text = unidad;
            ((Literal)e.Item.FindControl("LitAyuda")).Text =
                T(p.ClaveAyuda) + " " + T("CONFIG_RANGO", p.Minimo, p.Maximo, p.PorDefecto);

            txt.Text = p.Valor.ToString();
            txt.Attributes["min"] = p.Minimo.ToString();
            txt.Attributes["max"] = p.Maximo.ToString();
            txt.Attributes["aria-describedby"] = AyudaId(e.Item);

            var error = T("ERR_CONFIG_RANGO", nombre, p.Minimo, p.Maximo);
            rv.MinimumValue = p.Minimo.ToString();
            rv.MaximumValue = p.Maximo.ToString();
            rv.ErrorMessage = error;
            rfv.ErrorMessage = error;
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            Page.Validate("Config");
            if (!Page.IsValid) return;

            var valores = new Dictionary<string, string>();
            foreach (RepeaterItem item in RptParametros.Items)
                valores[((HiddenField)item.FindControl("HfClave")).Value] = ((TextBox)item.FindControl("TxtValor")).Text;
            try
            {
                var cambios = BO_Configuracion.Guardar(valores);
                Cargar();
                Mensaje(cambios.Count == 0 ? T("CONFIG_MSG_SIN_CAMBIOS") : T("CONFIG_MSG_GUARDADO", cambios.Count),
                        cambios.Count == 0 ? "alert-info" : "alert-success");
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnCorreoPrueba_Click(object sender, EventArgs e)
        {
            try { Mensaje(BO_CorreoPrueba.Enviar(), "alert-success"); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnRestaurar_Click(object sender, EventArgs e) => Cargar();

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
