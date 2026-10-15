using System;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    // Cada usuario cambia su propia contraseña. No pide ninguna patente: alcanza
    // con tener sesion (los usuarios sembrados nacen con contraseñas conocidas y
    // hasta ahora solo las podia cambiar un administrador desde el ABM).
    public partial class CambiarClave : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new string[0];

        private readonly BO_Usuario _bo = new BO_Usuario();

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            var id = SesionSeguridad.IdUsuario;
            if (!id.HasValue) { DenegarAcceso("Login.aspx"); return; }

            try
            {
                if (TxtNueva.Text != TxtRepetir.Text) throw new CotizadorSeguros.Entity.ExcepcionNegocio(T("CAMBIARCLAVE_VAL_COINCIDEN"));
                _bo.CambiarPasswordPropia(id.Value, TxtActual.Text, TxtNueva.Text);
                Mensaje(T("CAMBIARCLAVE_MSG_OK"), "alert-success");
                PanelFormulario.Visible = false;
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
