using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Familias : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_FAMILIA" };

        private const string Modal = "modalFamilia";

        private readonly BO_Patente _bo = new BO_Patente();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var origen = DdlFiltroOrigen.SelectedValue;
            // El texto busca en el nombre de la familia y en los codigos de los permisos que otorga.
            var lista = _bo.ListarFamilias()
                .Where(f => Contiene(texto, new[] { f.Nombre }.Concat(f.PatentesEfectivas().Select(p => p.Codigo)).ToArray()))
                .Where(f => origen == "" || f.EsSistema == (origen == "S"))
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

        // ---- Abrir el dialogo ----

        protected void BtnNueva_Click(object sender, EventArgs e)
        {
            HfId.Value = "0";
            TxtNombre.Text = "";
            Etiquetar(tituloModal, "FAMILIAS_TIT_NUEVA");
            Etiquetar(BtnGuardar, "FAMILIAS_BTN_CREAR");
            PanelContenido.Visible = false;   // sin familia todavia no hay que componer
            PanelErrorModal.Visible = false;
            AbrirModal(Modal);
        }

        // Carga el dialogo completo sobre una familia existente: nombre y contenido.
        private bool PrepararEdicion(int familiaId)
        {
            var arbol = _bo.ListarTodos();
            var familia = arbol.OfType<Familia>().FirstOrDefault(f => f.Id == familiaId);
            if (familia == null) return false;

            HfId.Value = familia.Id.ToString();
            TxtNombre.Text = familia.Nombre;
            Etiquetar(tituloModal, "FAMILIAS_TIT_EDITAR", TComponente(familia));
            Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
            PanelErrorModal.Visible = false;
            PanelContenido.Visible = true;

            var hijos = familia.Hijos.Select(h => h.Id).ToList();

            Tildar(ChkPatentes,
                   arbol.OfType<Patente>().Select(p => new ListItem(p.Codigo, p.Id.ToString())),
                   hijos);

            // Solo se ofrecen las familias que no cierran un ciclo: si la candidata
            // ya contiene a esta, colgarla aca haria el recorrido infinito.
            var candidatas = arbol.OfType<Familia>()
                                  .Where(f => f.Id != familiaId && !f.ContieneA(familiaId))
                                  .Select(f => new ListItem(TComponente(f), f.Id.ToString()))
                                  .ToList();
            Tildar(ChkFamilias, candidatas, hijos);
            LblSinFamilias.Visible = candidatas.Count == 0;

            PublicarMapaDePermisos(arbol);
            return true;
        }

        // Cada casilla publica que patentes aporta si se la tilda. Una familia
        // aporta toda su rama ya aplanada, asi que el navegador solo tiene que
        // unir listas y no recorrer el arbol.
        //
        // Se indexa por el id que renderiza el CheckBoxList (ClientID + "_" +
        // indice) porque el control no emite el value del item en el HTML.
        private void PublicarMapaDePermisos(List<Componente> arbol)
        {
            var porId = arbol.ToDictionary(c => c.Id);
            var entradas = new List<string>();

            Action<CheckBoxList> agregar = lista =>
            {
                for (var i = 0; i < lista.Items.Count; i++)
                {
                    if (!porId.TryGetValue(int.Parse(lista.Items[i].Value), out var componente)) continue;

                    var codigos = componente.PatentesEfectivas()
                        .Select(p => "\"" + HttpUtility.JavaScriptStringEncode(p.Codigo) + "\"");
                    entradas.Add("\"" + lista.ClientID + "_" + i + "\":[" + string.Join(",", codigos) + "]");
                }
            };

            agregar(ChkPatentes);
            agregar(ChkFamilias);

            HfMapaPermisos.Value = "{" + string.Join(",", entradas) + "}";
        }

        private static void Tildar(CheckBoxList lista, IEnumerable<ListItem> items, List<int> seleccionados)
        {
            lista.Items.Clear();
            foreach (var item in items)
            {
                item.Selected = seleccionados.Contains(int.Parse(item.Value));
                lista.Items.Add(item);
            }
        }

        // ---- Guardar ----

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }

            // El campo oculto se puede editar desde el navegador.
            int id;
            if (!int.TryParse(HfId.Value, out id))
            {
                Response.Redirect("Familias.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            try
            {
                if (id > 0)
                {
                    // Nombre y contenido van juntos al BO, que los resuelve en una
                    // sola transaccion.
                    var seleccionados = Seleccionados(ChkPatentes).Concat(Seleccionados(ChkFamilias)).ToList();
                    _bo.GuardarFamilia(id, TxtNombre.Text, seleccionados);
                    Mensaje(T("FAMILIAS_MSG_ACTUALIZADA"), "alert-success");
                }
                else
                {
                    _bo.CrearFamilia(TxtNombre.Text);
                    Mensaje(T("FAMILIAS_MSG_CREADA"), "alert-success");
                }
                Cargar();
            }
            catch (Exception ex)
            {
                // El dialogo vuelve con el estado real y el motivo del rechazo.
                if (id > 0) PrepararEdicion(id);
                ErrorEnDialogo(MensajeError(ex));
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
                    if (PrepararEdicion(id)) AbrirModal(Modal);
                }
                else if (e.CommandName == "Baja")
                {
                    _bo.Baja(id);
                    Mensaje(T("FAMILIAS_MSG_BAJA"), "alert-success");
                    Cargar();
                }
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private static IEnumerable<int> Seleccionados(CheckBoxList lista)
        {
            return lista.Items.Cast<ListItem>()
                        .Where(i => i.Selected)
                        .Select(i => int.Parse(i.Value));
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
