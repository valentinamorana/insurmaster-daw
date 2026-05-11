using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Site : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
        }

        protected bool UsuarioTienePermiso(string codigo)
        {
            var permisos = Session["Permisos"] as List<Componente>;
            if (permisos == null || string.IsNullOrEmpty(codigo)) return false;
            return permisos.Any(p => p.TienePermiso(codigo));
        }
    }
}
