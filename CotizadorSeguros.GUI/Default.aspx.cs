using System;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Default : PaginaTraducible
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SesionSeguridad.HaySesion)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            BtnRestablecer.OnClientClick = "return confirm('" + System.Web.HttpUtility.JavaScriptStringEncode(T("DASHBOARD_CONFIRMAR_ACEPTAR")) + "');";

            // Cada vez que el admin carga el Dashboard recorremos las 5 tablas
            // protegidas y refrescamos VerificadorIntegridad.UltimasDiferencias.
            // Es barato (5 SELECTs + hashes en memoria) y elimina la necesidad
            // de reiniciar la app para detectar tampering en vivo.
            if (UsuarioTienePatente("VER_BITACORA") || UsuarioTienePatente("WEBMASTER"))
            {
                VerificadorIntegridad.Verificar();
            }
        }

        protected void BtnRestablecer_Click(object sender, EventArgs e)
        {
            if (!UsuarioTienePatente("WEBMASTER")) return;  // doble check defensivo
            VerificadorIntegridad.RecalcularTodo();
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                "Webmaster reseteo baseline de DVH/DVV. Los datos actuales quedan como referencia.",
                SeveridadBitacora.Warning);
            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);
    }
}
