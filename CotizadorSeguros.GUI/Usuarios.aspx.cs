using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Usuarios : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_USUARIO" };

        private const string Modal = "modalUsuario";

        private readonly BO_Usuario _bo = new BO_Usuario();
        private readonly BO_Patente _boPatente = new BO_Patente();

        private bool EsAlta => HfId.Value == "0";

        // Activo o bloqueado (por intentos o a mano: aca se muestran igual).
        protected static string CssUsuario(object bloqueado) => EstadoVisual.CssUsuario(Convert.ToBoolean(bloqueado), true);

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
            var filtradas = _bo.Listar()
                .Where(u => Contiene(texto, u.NombreUsuario, u.Email))
                .Where(u => estado == "" || u.Bloqueado == (estado == "B"))
                .Where(u => familiaId == 0 || u.Componentes.Any(c => c.Id == familiaId));
            var lista = Ordenar(Grid, filtradas, OrdenUsuarios);
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
        }

        private static readonly Dictionary<string, Func<Usuario, object>> OrdenUsuarios =
            new Dictionary<string, Func<Usuario, object>>
            {
                ["Usuario"] = u => u.NombreUsuario,
                ["Estado"] = u => u.Bloqueado,
                ["UltimoAcceso"] = u => u.UltimoAcceso
            };

        protected void Grid_Sorting(object sender, GridViewSortEventArgs e)
        {
            AlternarOrden(Grid, e.SortExpression);
            Cargar();
        }

        private void CargarFamiliasFiltro()
        {
            DdlFiltroFamilia.Items.Clear();
            var todas = new ListItem(T("LBL_TODOS"), "");
            todas.Attributes[AtributoClave] = "LBL_TODOS";
            DdlFiltroFamilia.Items.Add(todas);
            foreach (var f in _boPatente.ListarFamilias())
                DdlFiltroFamilia.Items.Add(new ListItem(TComponente(f), f.Id.ToString()));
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

        // Al usuario solo se le asignan familias: la asignacion de patentes sueltas
        // se quito del formulario.
        private void CargarComponentes(List<int> seleccionados = null)
        {
            seleccionados = seleccionados ?? new List<int>();

            ChkFamilias.Items.Clear();
            foreach (var f in _boPatente.ListarFamilias())
                ChkFamilias.Items.Add(new ListItem(TComponente(f), f.Id.ToString())
                {
                    Selected = seleccionados.Contains(f.Id)
                });
        }

        // Chips de la columna Asignaciones (Repeater del markup). Familia y patente
        // suelta se ven distinto a proposito: son las dos formas de colgar a un
        // usuario del arbol, y en texto plano ("Operador, VER_BITACORA") no habia
        // manera de saber cual era cual. Label.Text no escapa: se codifica aca.
        protected string TextoChip(object item)
        {
            var c = item as CotizadorSeguros.Entity.Componente;
            if (c == null) return "";
            return HttpUtility.HtmlEncode(c.EsFamilia ? TComponente(c) : c.Codigo);
        }

        // "Sin asignar" solo cuando el usuario no tiene ningun componente.
        protected bool SinAsignaciones(object componentes)
        {
            var lista = componentes as IEnumerable<CotizadorSeguros.Entity.Componente>;
            return lista != null && !lista.Any();
        }

        // ---- Abrir el dialogo ----

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            HfId.Value = "0";
            HfVersion.Value = "";
            TxtUsuario.Text = TxtEmail.Text = TxtContrasena.Text = "";
            TxtUsuario.Enabled = true;
            Etiquetar(ayudaContrasena, "USUARIOS_LBL_AYUDA_CONTRASENA");
            Etiquetar(tituloModal, "USUARIOS_TIT_NUEVO");
            PhPestanas.Visible = false;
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
                int id = LeerId(HfId.Value);

                if (id > 0)
                {
                    _bo.Modificar(id, TxtEmail.Text.Trim(), TxtContrasena.Text, componentes, HfVersion.Value);
                    // Igual que en CambiarClave: la propia sesion sigue, las demas se cierran.
                    if (id == SesionSeguridad.IdUsuario) RenovarSelloSeguro();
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
                ErrorEnDialogo(MensajeError(ex));
                AbrirModal(Modal);
            }
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page" || e.CommandName == "Sort") return;   // paginado y orden: los manejan PageIndexChanging y Sorting
            int id = int.Parse(e.CommandArgument.ToString());
            try
            {
                if (e.CommandName == "Editar")
                {
                    var u = _bo.ObtenerPorId(id);
                    if (u == null) return;
                    HfId.Value = u.Id.ToString();
                    HfVersion.Value = Concurrencia.Version(u);
                    TxtUsuario.Text = u.NombreUsuario;
                    TxtUsuario.Enabled = false;     // el nombre de usuario es la identidad
                    TxtEmail.Text = u.Email;
                    TxtContrasena.Text = "";
                    Etiquetar(ayudaContrasena, "USUARIOS_LBL_AYUDA_CONTRASENA_EDITAR");
                    Etiquetar(tituloModal, "USUARIOS_TIT_EDITAR", u.NombreUsuario);
                    PhPestanas.Visible = true;
                    Cambios.Mostrar("Usuario", u.Id);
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
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        // El cambio ya se guardo: si releer el usuario falla, no se informa como error
        // (la sesion se cerrara en el proximo pedido y se entra con la clave nueva).
        private static void RenovarSelloSeguro()
        {
            try { SesionSeguridad.RenovarSello(); }
            catch (System.Data.SqlClient.SqlException ex) { System.Diagnostics.Trace.TraceError("[RenovarSello] " + ex.Message); }
        }

        private List<int> ComponentesSeleccionados()
        {
            var ids = ChkFamilias.Items.Cast<ListItem>()
                   .Where(i => i.Selected)
                   .Select(i => int.Parse(i.Value))
                   .ToList();

            // Un usuario que ya tenia patentes sueltas (asignadas antes de quitar
            // esa opcion) las conserva al editarlo: el formulario ya no las muestra
            // y sin esto se le borrarian sin aviso.
            int id = LeerId(HfId.Value);
            if (id > 0)
            {
                var u = _bo.ObtenerPorId(id);
                if (u != null) ids.AddRange(u.Componentes.Where(c => !c.EsFamilia).Select(c => c.Id));
            }
            return ids;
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
