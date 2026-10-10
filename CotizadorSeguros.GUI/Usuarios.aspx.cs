using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    public partial class Usuarios : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_USUARIO" };

        private const string Modal = "modalUsuario";

        private readonly BO_Usuario _bo = new BO_Usuario();
        private readonly BO_Patente _boPatente = new BO_Patente();

        private bool EsAlta => HfId.Value == "0";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarFamiliasFiltro();
                Cargar();
            }
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var estado = DdlFiltroEstado.SelectedValue;
            int.TryParse(DdlFiltroFamilia.SelectedValue, out var familiaId);
            var lista = _bo.Listar()
                .Where(u => Contiene(texto, u.NombreUsuario, u.Email))
                .Where(u => estado == "" || u.Bloqueado == (estado == "B"))
                .Where(u => familiaId == 0 || u.Componentes.Any(c => c.Id == familiaId))
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = T("LBL_RESULTADOS", lista.Count);
        }

        private void CargarFamiliasFiltro()
        {
            DdlFiltroFamilia.Items.Clear();
            var todas = new ListItem(T("LBL_TODOS"), "");
            todas.Attributes[AtributoClave] = "LBL_TODOS";
            DdlFiltroFamilia.Items.Add(todas);
            foreach (var f in _boPatente.ListarFamilias())
                DdlFiltroFamilia.Items.Add(new ListItem(f.Nombre, f.Id.ToString()));
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroEstado.SelectedIndex = 0;
            DdlFiltroFamilia.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        // Busqueda de texto libre: el termino tiene que aparecer en alguno de los campos.
        private static bool Contiene(string termino, params string[] campos) =>
            termino.Length == 0
            || campos.Any(c => c != null && c.IndexOf(termino, StringComparison.OrdinalIgnoreCase) >= 0);

        // Familias y patentes conviven en el mismo formulario: el usuario puede
        // arrancar con un rol completo, con permisos sueltos, o con los dos.
        private void CargarComponentes(List<int> seleccionados = null)
        {
            seleccionados = seleccionados ?? new List<int>();

            ChkFamilias.Items.Clear();
            foreach (var f in _boPatente.ListarFamilias())
                ChkFamilias.Items.Add(new ListItem(f.Nombre, f.Id.ToString())
                {
                    Selected = seleccionados.Contains(f.Id)
                });

            ChkPatentes.Items.Clear();
            foreach (var p in _boPatente.ListarPatentes())
                ChkPatentes.Items.Add(new ListItem(p.Codigo, p.Id.ToString())
                {
                    Selected = seleccionados.Contains(p.Id)
                });
        }

        // Familia y patente suelta se ven distinto a proposito: son las dos formas
        // de colgar a un usuario del arbol, y en texto plano ("Operador,
        // VER_BITACORA") no habia manera de saber cual era cual.
        protected string ChipsAsignaciones(object componentes)
        {
            var lista = componentes as IEnumerable<CotizadorSeguros.Entity.Componente>;
            if (lista == null) return "";

            var chips = lista.Select(c => c.EsFamilia
                ? "<span class=\"badge bg-primary-subtle text-primary-emphasis border border-primary-subtle me-1 mb-1\">" +
                  HttpUtility.HtmlEncode(c.Nombre) + "</span>"
                : "<span class=\"badge bg-light text-dark border me-1 mb-1\">" +
                  HttpUtility.HtmlEncode(c.Codigo) + "</span>")
                .ToList();

            return chips.Count == 0
                ? "<span class=\"text-muted small\">" + HttpUtility.HtmlEncode(T("USUARIOS_LBL_SIN_ASIGNAR")) + "</span>"
                : string.Join("", chips);
        }

        // ---- Abrir el dialogo ----

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            HfId.Value = "0";
            TxtUsuario.Text = TxtEmail.Text = TxtContrasena.Text = "";
            TxtUsuario.Enabled = true;
            Etiquetar(ayudaContrasena, "USUARIOS_LBL_AYUDA_CONTRASENA");
            Etiquetar(tituloModal, "USUARIOS_TIT_NUEVO");
            Etiquetar(BtnGuardar, "USUARIOS_BTN_CREAR");
            PanelErrorModal.Visible = false;
            CargarComponentes();
            AbrirModal(Modal);
        }

        // La contrasena solo es obligatoria al crear: al editar, dejarla vacia
        // significa "no la toques".
        protected void CvContrasena_Validate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = !EsAlta || !string.IsNullOrWhiteSpace(args.Value);
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }

            try
            {
                var componentes = ComponentesSeleccionados();
                int id = int.Parse(HfId.Value);

                if (id > 0)
                {
                    _bo.Modificar(id, TxtEmail.Text.Trim(), TxtContrasena.Text, componentes);
                    Mensaje(T("USUARIOS_MSG_ACTUALIZADO"), "alert-success");
                }
                else
                {
                    _bo.Alta(TxtUsuario.Text.Trim(), TxtEmail.Text.Trim(), TxtContrasena.Text, componentes);
                    Mensaje(T("USUARIOS_MSG_CREADO"), "alert-success");
                }
                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(ex.Message);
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
                    var u = _bo.ObtenerPorId(id);
                    if (u == null) return;
                    HfId.Value = u.Id.ToString();
                    TxtUsuario.Text = u.NombreUsuario;
                    TxtUsuario.Enabled = false;     // el nombre de usuario es la identidad
                    TxtEmail.Text = u.Email;
                    TxtContrasena.Text = "";
                    Etiquetar(ayudaContrasena, "USUARIOS_LBL_AYUDA_CONTRASENA_EDITAR");
                    Etiquetar(tituloModal, "USUARIOS_TIT_EDITAR", u.NombreUsuario);
                    Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                    PanelErrorModal.Visible = false;
                    CargarComponentes(u.Componentes.Select(c => c.Id).ToList());
                    AbrirModal(Modal);
                    return;
                }

                if (e.CommandName == "Desbloquear")
                {
                    _bo.Desbloquear(id);
                    Mensaje(T("USUARIOS_MSG_DESBLOQUEADO"), "alert-success");
                }
                else if (e.CommandName == "Baja")
                {
                    _bo.Baja(id);
                    Mensaje(T("USUARIOS_MSG_BAJA"), "alert-success");
                }
                Cargar();
            }
            catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
        }

        private List<int> ComponentesSeleccionados()
        {
            return ChkFamilias.Items.Cast<ListItem>()
                   .Concat(ChkPatentes.Items.Cast<ListItem>())
                   .Where(i => i.Selected)
                   .Select(i => int.Parse(i.Value))
                   .ToList();
        }

        // ---- Mensajes ----

        private void ErrorEnDialogo(string texto)
        {
            PanelErrorModal.Visible = true;
            PanelErrorModal.Controls.Clear();
            PanelErrorModal.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
