using System;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    public partial class BackupRestore : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "WEBMASTER" };

        private readonly BO_Backup _bo = new BO_Backup();
        private readonly BO_Restore _boRestore = new BO_Restore();

        protected void Page_Load(object sender, EventArgs e)
        {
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
            if (!Page.IsValid) return;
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

        protected void BtnActualizar_Click(object sender, EventArgs e) => Cargar();

        protected void GridBackups_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Restaurar") return;

            // El acceso WEBMASTER ya esta garantizado por PaginaSegura.OnInit.
            var path = Convert.ToString(e.CommandArgument);
            try
            {
                _boRestore.RestaurarFull(path);
                Mensaje("Restore OK desde: " + path + ". Se recomienda cerrar sesion y volver a entrar.", "alert-success");
                Cargar();
            }
            catch (Exception ex)
            {
                Mensaje("Error en restore: " + ex.Message, "alert-danger");
            }
        }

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
    }
}
