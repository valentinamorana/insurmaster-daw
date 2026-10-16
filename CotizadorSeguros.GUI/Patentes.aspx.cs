using System;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Las patentes las define el sistema: cada una nace con la funcionalidad que la
    // controla (el PatentesRequeridas de una pagina, el menu, una regla del negocio).
    // Una patente creada desde aca no habilitaba nada, porque ningun codigo la
    // consultaba. Por eso la pantalla solo permite consultarlas, ver a quien estan
    // asignadas y cambiar su nombre descriptivo; lo configurable son las familias.
    public partial class Patentes : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_PATENTE" };

        private const string Modal = "modalPatente";

        private readonly BO_Patente _bo = new BO_Patente();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var origen = DdlFiltroOrigen.SelectedValue;
            var lista = _bo.ListarPatentes()
                .Where(p => Contiene(texto, p.Codigo, p.Nombre))
                .Where(p => origen == "" || p.EsSistema == (origen == "S"))
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroOrigen.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        // Familias que la incluyen y usuarios que la tienen asignada directamente.
        protected string DescribirUso(Componente patente)
        {
            var familias = _bo.FamiliasQueContienen(patente.Id);
            var usuarios = _bo.UsuariosConComponente(patente.Id);
            if (familias.Count == 0 && usuarios.Count == 0) return T("PATENTES_LBL_SIN_ASIGNAR");
            var partes = new System.Collections.Generic.List<string>();
            if (familias.Count > 0) partes.Add(T("PATENTES_LBL_FAMILIAS", string.Join(", ", familias)));
            if (usuarios.Count > 0) partes.Add(T("PATENTES_LBL_USUARIOS", string.Join(", ", usuarios)));
            return string.Join(" · ", partes);
        }

        // ---- Abrir el dialogo ----

        private void PrepararEdicion(Patente patente)
        {
            HfId.Value = patente.Id.ToString();
            TxtCodigo.Text = patente.Codigo;   // solo lectura: lo usa el codigo fuente
            TxtNombre.Text = patente.Nombre;
            PanelErrorModal.Visible = false;
        }

        // ---- Guardar ----

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }

            try
            {
                int id = int.Parse(HfId.Value);
                if (id <= 0) return;
                _bo.ActualizarNombrePatente(id, TxtNombre.Text);
                Mensaje(T("PATENTES_MSG_ACTUALIZADA"), "alert-success");
                Cargar();   // el dialogo no se reabre: queda cerrado tras guardar
            }
            catch (Exception ex)
            {
                // El rechazo se muestra dentro del dialogo, que vuelve con lo que
                // el usuario habia cargado.
                PanelErrorModal.Visible = true;
                PanelErrorModal.Controls.Clear();
                PanelErrorModal.Controls.Add(new System.Web.UI.LiteralControl(
                    System.Web.HttpUtility.HtmlEncode(MensajeError(ex))));
                AbrirModal(Modal);
            }
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            int id = int.Parse(e.CommandArgument.ToString());
            try
            {
                if (e.CommandName == "Editar")
                {
                    var patente = _bo.ObtenerComponente(id) as Patente;
                    if (patente == null) return;
                    PrepararEdicion(patente);
                    AbrirModal(Modal);
                }
                else if (e.CommandName == "Baja")
                {
                    _bo.Baja(id);
                    Mensaje(T("PATENTES_MSG_BAJA"), "alert-success");
                    Cargar();
                }
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
