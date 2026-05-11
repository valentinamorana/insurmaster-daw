using System;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    public partial class Usuarios : System.Web.UI.Page
    {
        private readonly BO_Usuario _bo = new BO_Usuario();
        private readonly BO_Permiso _boPermiso = new BO_Permiso();
        private readonly DAL.DAL_Usuario _dalUsuario = new DAL.DAL_Usuario();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            if (!IsPostBack)
            {
                CargarFamilias();
                Cargar();
            }
        }

        private void Cargar() { Grid.DataSource = _bo.Listar(); Grid.DataBind(); }

        private void CargarFamilias()
        {
            DdlFamilia.Items.Clear();
            DdlFamilia.Items.Add(new ListItem("(sin asignar)", "0"));
            foreach (var f in _boPermiso.ListarFamilias())
                DdlFamilia.Items.Add(new ListItem(f.Nombre, f.Id.ToString()));
        }

        protected void BtnAlta_Click(object sender, EventArgs e)
        {
            try
            {
                int id = _bo.Alta(TxtUsuario.Text.Trim(), TxtEmail.Text.Trim(), TxtPassword.Text);
                int famId = int.Parse(DdlFamilia.SelectedValue);
                if (famId > 0) _bo.AsignarComponente(id, famId);

                Mensaje("Usuario creado.", "alert-success");
                TxtUsuario.Text = TxtEmail.Text = TxtPassword.Text = "";
                Cargar();
            }
            catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id = int.Parse(e.CommandArgument.ToString());
            try
            {
                if (e.CommandName == "Desbloquear")
                {
                    _bo.Desbloquear(id);
                    Mensaje("Usuario desbloqueado.", "alert-success");
                }
                else if (e.CommandName == "Baja")
                {
                    _dalUsuario.Baja(id, Auditoria.UsuarioActual());
                    Mensaje("Usuario dado de baja.", "alert-success");
                }
                Cargar();
            }
            catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
