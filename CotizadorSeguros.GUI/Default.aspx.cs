using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // Cada vez que el admin carga el Dashboard recorremos las 5 tablas
            // protegidas y refrescamos VerificadorIntegridad.UltimasDiferencias.
            // Es barato (5 SELECTs + hashes en memoria) y elimina la necesidad
            // de reiniciar la app para detectar tampering en vivo.
            if (UsuarioTienePermiso("VER_BITACORA") || UsuarioTienePermiso("WEBMASTER"))
            {
                VerificadorIntegridad.Verificar();
            }
        }

        protected void BtnResetBaseline_Click(object sender, EventArgs e)
        {
            if (!UsuarioTienePermiso("WEBMASTER")) return;  // doble check defensivo
            VerificadorIntegridad.RecalcularTodo();
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                "Webmaster reseteo baseline de DVH/DVV. Los datos actuales quedan como referencia.",
                SeveridadBitacora.Warning);
            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected bool UsuarioTienePermiso(string codigo)
        {
            var permisos = Session["Permisos"] as List<Componente>;
            if (permisos == null || string.IsNullOrEmpty(codigo)) return false;
            return permisos.Any(p => p.TienePermiso(codigo));
        }
    }
}
