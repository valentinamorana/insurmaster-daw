using System;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    // Cada usuario cambia su propia contraseña. No pide ninguna patente: alcanza
    // con tener sesion. A-01: si la contraseña la eligio otro (semilla o
    // administrador), PaginaSegura trae aca y no deja ir a otra pagina hasta
    // cambiarla. Un usuario de demo, solo en Debug, lo puede saltear.
    public partial class CambiarClave : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new string[0];

        private readonly BO_Usuario _bo = new BO_Usuario();
        private const string ClaveErrores = "CambiarClaveErrores";

        protected void Page_Load(object sender, EventArgs e)
        {
            var obligatorio = SesionSeguridad.DebeCambiarClave;
            PanelObligatorio.Visible = obligatorio;
            LnkCancelar.Visible = !obligatorio;
            BtnSaltear.Visible = obligatorio && BO_Usuario.PuedeSaltearCambioClave(SesionSeguridad.NombreUsuario);
        }

        protected void BtnSaltear_Click(object sender, EventArgs e)
        {
            var id = SesionSeguridad.IdUsuario;
            if (!id.HasValue) { DenegarAcceso("Login.aspx"); return; }
            try
            {
                _bo.SaltearCambioClave(id.Value);
                SesionSeguridad.ClaveCambiada();
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            var id = SesionSeguridad.IdUsuario;
            if (!id.HasValue) { DenegarAcceso("Login.aspx"); return; }

            try
            {
                // La contrasena actual se puede probar desde una sesion desatendida:
                // despues de 3 errores se cierra la sesion.
                var errores = Session[ClaveErrores] as int? ?? 0;
                if (TxtNueva.Text != TxtRepetir.Text) throw new CotizadorSeguros.Entity.ExcepcionNegocio(T("CAMBIARCLAVE_VAL_COINCIDEN"));
                try { _bo.CambiarPasswordPropia(id.Value, TxtActual.Text, TxtNueva.Text, SesionSeguridad.IdSesionActiva); }
                catch (CotizadorSeguros.Entity.ExcepcionNegocio ex) when (ex.Message == T("ERR_USUARIO_CONTRASENA_ACTUAL"))
                {
                    Session[ClaveErrores] = ++errores;
                    if (errores >= 3)
                    {
                        SesionSeguridad.Salir();
                        DenegarAcceso("Login.aspx");
                        return;
                    }
                    throw;
                }
                Session.Remove(ClaveErrores);
                SesionSeguridad.ClaveCambiada();
                PanelObligatorio.Visible = false;
                // La clave ya cambio: un error al releer el usuario no es un error del cambio.
                try { SesionSeguridad.RenovarSello(); }
                catch (System.Data.SqlClient.SqlException ex) { System.Diagnostics.Trace.TraceError("[RenovarSello] " + ex.Message); }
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
