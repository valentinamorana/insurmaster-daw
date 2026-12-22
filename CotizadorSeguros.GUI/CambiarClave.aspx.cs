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
        private const string ClaveErrores = "CambiarClaveErrores";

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
