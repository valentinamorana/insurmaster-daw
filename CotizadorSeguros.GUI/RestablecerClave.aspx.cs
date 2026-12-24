using System;
using System.Web;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Link del correo de recuperacion (RF-07): ?t=<token>. Sin sesion.
    public partial class RestablecerClave : PaginaTraducible
    {
        private readonly BO_RecuperacionClave _bo = new BO_RecuperacionClave();

        private string Token => Request.QueryString["t"];

        protected void Page_Load(object sender, EventArgs e)
        {
            // El token va en la URL: que no salga en el Referer ni quede en caches.
            Response.AppendHeader("Referrer-Policy", "no-referrer");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            if (!IsPostBack && !_bo.TokenVigente(Token)) MostrarInvalido();
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                _bo.Restablecer(Token, TxtNueva.Text);
                PanelFormulario.Visible = false;
                Mensaje(T("RESTABLECER_MSG_LISTO"), "alert-success", LblMensaje);
            }
            catch (ExcepcionNegocio ex)
            {
                if (_bo.TokenVigente(Token)) Mensaje(ex.Message, "alert-danger", LblMensaje);   // politica: puede reintentar
                else MostrarInvalido();
            }
        }

        // Con el link vencido queda el mensaje del link, que dice que hacer.
        protected override void AvisarFormularioRechazado(string texto)
        {
            if (PanelFormulario.Visible) Mensaje(texto, "alert-danger", LblMensaje);
        }

        private void MostrarInvalido()
        {
            PanelFormulario.Visible = false;
            PhPedirOtro.Visible = true;
            Mensaje(T("ERR_RECUPERAR_TOKEN"), "alert-danger", LblMensaje);
        }
    }
}
