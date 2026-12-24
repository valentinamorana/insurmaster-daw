using System;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    // "¿Olvidaste tu contraseña?" (RF-07). Sin sesion. Contesta siempre lo mismo.
    public partial class RecuperarClave : PaginaTraducible
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (SesionSeguridad.HaySesion)
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            SelectorIdioma.Llenar(DdlIdioma, PhIdioma, Request, IdiomaActualId);
        }

        protected void BtnEnviar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            var url = UrlRestablecer();
            var mensaje = url == null
                ? T("RECUPERAR_MSG_ENVIADO")    // sin URL publica no se envia nada, pero se contesta igual
                : new BO_RecuperacionClave().Solicitar(TxtUsuario.Text, url);
            TxtUsuario.Text = "";
            PanelFormulario.Visible = false;
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert alert-info";   // pudo quedar en rojo por el aviso de abajo
            LblMensaje.Text = System.Web.HttpUtility.HtmlEncode(mensaje);
        }

        protected override void AvisarFormularioRechazado(string texto)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert alert-danger";
            LblMensaje.Text = System.Web.HttpUtility.HtmlEncode(texto);
        }

        // La direccion del link sale de la clave UrlPublica del Web.config. Armarla con el
        // Host del pedido permitiria a un atacante mandar links a SU sitio (envenenamiento
        // del Host): sin UrlPublica solo se acepta cuando el pedido es local (desarrollo).
        private string UrlRestablecer()
        {
            var publica = BO.Correo.ServicioCorreo.UrlPublica;
            if (publica != null) return publica + "/RestablecerClave.aspx";
            if (Request.IsLocal)
                return Request.Url.GetLeftPart(UriPartial.Authority) + ResolveUrl("~/RestablecerClave.aspx");
            System.Diagnostics.Trace.TraceError("[RecuperarClave] Falta la clave UrlPublica en el Web.config: no se envio el correo.");
            BO_Bitacora.Log(CotizadorSeguros.Entity.TipoEventoBitacora.Sistema, "Auth",
                "Recuperación de contraseña sin enviar: falta UrlPublica en el Web.config", CotizadorSeguros.Entity.SeveridadBitacora.Error);
            return null;
        }
    }
}
