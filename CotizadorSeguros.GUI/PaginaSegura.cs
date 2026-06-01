using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public abstract class PaginaSegura : Page
    {
        protected abstract string[] PermisosRequeridos { get; }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);

            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            var requeridos = PermisosRequeridos;
            if (requeridos != null && requeridos.Length > 0 &&
                !requeridos.Any(UsuarioTienePermiso))
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
        }

        // Mismo patron que Default.aspx.cs / Site.Master.cs
        protected bool UsuarioTienePermiso(string codigo)
        {
            var permisos = Session["Permisos"] as List<Componente>;
            if (permisos == null || string.IsNullOrEmpty(codigo)) return false;
            return permisos.Any(p => p.TienePermiso(codigo));
        }
    }
}
