using System;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class BackupRestore : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "WEBMASTER" };

        private readonly BO_Backup _bo = new BO_Backup();
        private readonly BO_Restore _boRestore = new BO_Restore();

        protected void Page_Load(object sender, EventArgs e)
        {
            BtnBackup.OnClientClick = "return confirm('" + HttpUtility.JavaScriptStringEncode(T("BACKUP_CONFIRMAR_BACKUP")) + "');";

            if (!IsPostBack)
            {
                // Default del TextBox: la ruta default del SQL Server (sirve en
                // Linux containers y Windows). Si el server no lo expone, dejar
                // vacio para que el webmaster cargue su path.
                TxtDirectorio.Text = _bo.DirectorioBackup();
                TxtIntervaloLogin.Text = _bo.IntervaloLoginMinutos().ToString();
                Cargar();
            }
        }

        protected void BtnBackup_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                var path = _bo.HacerBackupFull(TxtDirectorio.Text);
                Mensaje(T("BACKUP_MSG_OK", path), "alert-success");
                Cargar();
            }
            catch (Exception ex)
            {
                Mensaje(T("BACKUP_MSG_ERROR", MensajeError(ex)), "alert-danger");
            }
        }

        protected void BtnActualizar_Click(object sender, EventArgs e) => Cargar();

        protected void BtnGuardarIntervalo_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                var minutos = int.Parse(TxtIntervaloLogin.Text.Trim());
                _bo.GuardarIntervaloLogin(minutos);
                Mensaje(T("BACKUP_MSG_INTERVALO_OK", minutos), "alert-success");
            }
            catch (Exception ex) when (ex is ExcepcionNegocio || ex is FormatException || ex is OverflowException)
            {
                Mensaje(ex is ExcepcionNegocio ? MensajeError(ex) : T("BACKUP_VAL_INTERVALO"), "alert-danger");
            }
        }

        protected void GridBackups_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridBackups.PageIndex = e.NewPageIndex;
            Cargar();
        }

        protected void GridBackups_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Restaurar") return;

            // El acceso WEBMASTER ya esta garantizado por PaginaSegura.OnInit.
            var path = Convert.ToString(e.CommandArgument);
            try
            {
                _boRestore.RestaurarFull(path);
                Mensaje(T("BACKUP_MSG_RESTORE_OK", path), "alert-success");
                Cargar();
            }
            catch (Exception ex)
            {
                Mensaje(T("BACKUP_MSG_RESTORE_ERROR", MensajeError(ex)), "alert-danger");
            }
        }

        protected string ConfirmarRestaurar()
        {
            return "return confirm('" + HttpUtility.JavaScriptStringEncode(T("BACKUP_CONFIRMAR_RESTORE")) + "');";
        }

        private void Cargar()
        {
            try
            {
                var backups = _bo.Listar();
                GridBackups.DataSource = backups;
                GridBackups.DataBind();

                // Hace cuanto se hizo el ultimo backup y cuando toca el proximo automatico.
                DateTime? ultimo = backups.Count == 0 ? (DateTime?)null : backups.Max(b => b.FechaBackup);
                var textoUltimo = ultimo.HasValue
                    ? T("BACKUP_LBL_ULTIMO", ultimo.Value.ToString(FormatoFechaHora), BO_Backup.HaceCuanto(ultimo.Value))
                    : T("BACKUP_LBL_SIN_BACKUPS");
                var proximo = BO_Backup.ProximoBackupAutomatico(ultimo);
                var textoProximo = proximo <= DateTime.Now
                    ? T("BACKUP_LBL_PROXIMO_YA")
                    : T("BACKUP_LBL_PROXIMO", proximo.ToString(FormatoFechaHora));
                LblUltimoBackup.Text = HttpUtility.HtmlEncode(textoUltimo + " " + textoProximo);
            }
            catch (Exception ex)
            {
                Mensaje(T("BACKUP_MSG_LISTAR_ERROR", MensajeError(ex)), "alert-warning");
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
