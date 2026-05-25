using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class BackupRestore : System.Web.UI.Page
    {
        private readonly BO_Backup _bo = new BO_Backup();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            if (!UsuarioTienePermiso("WEBMASTER"))
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                // Default del TextBox: la ruta default del SQL Server (sirve en
                // Linux containers y Windows). Si el server no lo expone, dejar
                // vacio para que el webmaster cargue su path.
                try { TxtDirectorio.Text = _bo.ObtenerDirectorioDefault() ?? @"C:\Backups\CotizadorSeguros"; }
                catch { TxtDirectorio.Text = @"C:\Backups\CotizadorSeguros"; }
                Cargar();
            }
        }

        protected void BtnBackup_Click(object sender, EventArgs e)
        {
            try
            {
                var path = _bo.HacerBackupFull(TxtDirectorio.Text);
                Mensaje("Backup OK en: " + path, "alert-success");
                Cargar();
            }
            catch (Exception ex)
            {
                Mensaje("Error: " + ex.Message, "alert-danger");
            }
        }

        protected void BtnRefresh_Click(object sender, EventArgs e) => Cargar();

        private void Cargar()
        {
            try
            {
                GridBackups.DataSource = _bo.Listar();
                GridBackups.DataBind();
            }
            catch (Exception ex)
            {
                Mensaje("Error listando backups: " + ex.Message, "alert-warning");
            }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }

        protected bool UsuarioTienePermiso(string codigo)
        {
            var permisos = Session["Permisos"] as List<Componente>;
            if (permisos == null) return false;
            return permisos.Any(p => p.TienePermiso(codigo));
        }
    }
}
