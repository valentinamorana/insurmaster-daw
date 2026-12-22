using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // ABM de idiomas y traducciones (maestro-detalle). Al guardar una traduccion
    // se vuelve a notificar al sujeto: la propia pantalla y el menu se
    // re-traducen en el mismo request, que es el observer funcionando.
    public partial class Idiomas : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_IDIOMA" };

        private const string ModalIdioma = "modalIdioma";
        private const string ModalTraduccion = "modalTraduccion";

        private readonly BO_Idioma _bo = new BO_Idioma();
        private List<string> _modulos;

        protected List<string> Modulos => _modulos ?? (_modulos = _bo.ListarModulos());

        // El campo oculto se puede editar desde el navegador: si no es un numero, ninguno.
        private int IdiomaSeleccionado => int.TryParse(HfIdiomaSel.Value, out var id) ? id : 0;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            CargarIdiomas();
            // Arranca mostrando las traducciones del idioma en uso.
            if (IdiomaActual != null) Seleccionar(IdiomaActual.Id);
        }

        // Sugerencias del campo Modulo del modal de traduccion (<datalist>): se
        // arman en cada request, despues de los eventos, para incluir un modulo
        // recien creado. Sin ViewState: no hace falta conservarlas entre postbacks.
        protected void Page_PreRender(object sender, EventArgs e)
        {
            RptModulos.DataSource = Modulos;
            RptModulos.DataBind();
        }

        // ---- Idiomas ----

        private void CargarIdiomas()
        {
            var conteos = _bo.ContarTraducciones();
            GridIdiomas.DataSource = _bo.Listar(incluirInactivos: true).Select(i => new
            {
                i.Id, i.Codigo, i.Nombre, i.EsDefecto, i.Activo,
                Total = conteos.TryGetValue(i.Id, out var c) ? c.Key : 0,
                Pendientes = conteos.TryGetValue(i.Id, out var p) ? p.Value : 0
            }).ToList();
            GridIdiomas.DataBind();
        }

        protected void GridIdiomas_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            var id = (int)GridIdiomas.DataKeys[e.Row.RowIndex].Value;
            if (id == IdiomaSeleccionado) e.Row.CssClass = "table-active";
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            LimpiarIdioma();
            AbrirModal(ModalIdioma);
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(ModalIdioma, limpiarValidacion: false); return; }
            try
            {
                // Los campos ocultos se pueden editar desde el navegador.
                if (!int.TryParse(HfId.Value, out var id))
                {
                    Response.Redirect("Idiomas.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                var idioma = id > 0 ? _bo.ObtenerPorId(id) : new Idioma();
                if (idioma == null) throw new ExcepcionNegocio(T("ERR_DATOS_PANTALLA"));
                idioma.Codigo = TxtCodigo.Text;
                idioma.Nombre = TxtNombre.Text;
                idioma.EsDefecto = ChkDefecto.Checked;
                idioma.Activo = ChkActivo.Checked;

                if (idioma.Id == 0)
                {
                    _bo.Alta(idioma, out var copiadas);
                    Mensaje(T("IDIOMAS_MSG_CREADO", copiadas), "alert-success");
                    Seleccionar(idioma.Id);
                }
                else
                {
                    _bo.Modificar(idioma);
                    Mensaje(T("IDIOMAS_MSG_GUARDADO"), "alert-success");
                }
                CargarIdiomas();
                SujetoIdioma.Actual.Notificar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(PanelErrorModal, MensajeError(ex));
                AbrirModal(ModalIdioma);
            }
        }

        protected void GridIdiomas_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            var id = int.Parse(e.CommandArgument.ToString());
            switch (e.CommandName)
            {
                case "Seleccionar":
                    Seleccionar(id);
                    CargarIdiomas();
                    break;

                case "Editar":
                    var idioma = _bo.ObtenerPorId(id);
                    if (idioma == null) return;
                    HfId.Value = idioma.Id.ToString();
                    TxtCodigo.Text = idioma.Codigo;
                    TxtNombre.Text = idioma.Nombre;
                    ChkDefecto.Checked = idioma.EsDefecto;
                    ChkActivo.Checked = idioma.Activo;
                    PanelErrorModal.Visible = false;
                    Etiquetar(tituloModalIdioma, "IDIOMAS_TIT_EDITAR", idioma.Nombre);
                    Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                    AbrirModal(ModalIdioma);
                    break;

                case "Defecto":
                    Intentar(() => { _bo.EstablecerDefecto(id); Mensaje(T("IDIOMAS_MSG_DEFECTO"), "alert-success"); });
                    CargarIdiomas();
                    break;

                case "Baja":
                    Intentar(() => { _bo.Baja(id); Mensaje(T("IDIOMAS_MSG_BAJA"), "alert-success"); });
                    if (id == IdiomaSeleccionado) Seleccionar(0);
                    CargarIdiomas();
                    break;
            }
        }

        private void LimpiarIdioma()
        {
            HfId.Value = "0";
            TxtCodigo.Text = TxtNombre.Text = "";
            ChkDefecto.Checked = false;
            ChkActivo.Checked = true;
            PanelErrorModal.Visible = false;
            Etiquetar(tituloModalIdioma, "IDIOMAS_TIT_NUEVO");
            Etiquetar(BtnGuardar, "IDIOMAS_BTN_CREAR");
        }

        // ---- Traducciones ----

        private void Seleccionar(int idiomaId)
        {
            HfIdiomaSel.Value = idiomaId.ToString();
            var idioma = idiomaId > 0 ? _bo.ObtenerPorId(idiomaId) : null;
            PanelTraducciones.Visible = idioma != null;
            if (idioma == null) return;

            Etiquetar(tituloTraducciones, "IDIOMAS_TIT_TRADUCCIONES_DE", idioma.Nombre);
            GridTraducciones.PageIndex = 0;
            CargarModulos();
            CargarTraducciones();
        }

        private void CargarModulos()
        {
            var actual = DdlModulo.SelectedValue;
            DdlModulo.Items.Clear();
            var todos = new ListItem(T("LBL_TODOS"), "");
            todos.Attributes[AtributoClave] = "LBL_TODOS";
            DdlModulo.Items.Add(todos);
            foreach (var modulo in Modulos) DdlModulo.Items.Add(modulo);
            if (DdlModulo.Items.FindByValue(actual) != null) DdlModulo.SelectedValue = actual;
        }

        private void CargarTraducciones()
        {
            GridTraducciones.DataSource = _bo.ListarTraducciones(IdiomaSeleccionado, DdlModulo.SelectedValue, TxtBuscar.Text);
            GridTraducciones.DataBind();
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            GridTraducciones.PageIndex = 0;
            CargarTraducciones();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            DdlModulo.SelectedIndex = 0;
            TxtBuscar.Text = "";
            GridTraducciones.PageIndex = 0;
            CargarTraducciones();
        }

        protected void GridTraducciones_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridTraducciones.PageIndex = e.NewPageIndex;
            CargarTraducciones();
        }

        protected void BtnNuevaTraduccion_Click(object sender, EventArgs e)
        {
            LimpiarTraduccion();
            AbrirModal(ModalTraduccion);
        }

        protected void BtnGuardarTraduccion_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(ModalTraduccion, limpiarValidacion: false); return; }
            try
            {
                if (!int.TryParse(HfTraduccionId.Value, out var id))
                {
                    Response.Redirect("Idiomas.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                var t = id > 0 ? _bo.ObtenerTraduccion(id) : new Traduccion { IdiomaId = IdiomaSeleccionado };
                if (t == null) throw new ExcepcionNegocio(T("ERR_DATOS_PANTALLA"));
                t.Clave = TxtClave.Text;
                t.Texto = TxtTexto.Text;
                t.Modulo = TxtModulo.Text;

                if (t.Id == 0) _bo.AltaTraduccion(t); else _bo.ModificarTraduccion(t);
                Mensaje(T("IDIOMAS_MSG_TRAD_GUARDADA"), "alert-success");

                _modulos = null;
                CargarModulos();
                CargarTraducciones();
                CargarIdiomas();
                // Aviso a los observers del request: si la traduccion es del idioma en
                // uso, la pantalla ya se ve con el texto nuevo.
                SujetoIdioma.Actual.Notificar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(PanelErrorModalTraduccion, MensajeError(ex));
                AbrirModal(ModalTraduccion);
            }
        }

        protected void GridTraducciones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            var id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var t = _bo.ObtenerTraduccion(id);
                if (t == null) return;
                HfTraduccionId.Value = t.Id.ToString();
                TxtClave.Text = t.Clave;
                TxtTexto.Text = t.Texto;
                TxtModulo.Text = t.Modulo;
                PanelErrorModalTraduccion.Visible = false;
                Etiquetar(tituloModalTraduccion, "IDIOMAS_TIT_EDITAR_TRAD", t.Clave);
                Etiquetar(BtnGuardarTraduccion, "BTN_GUARDAR_CAMBIOS");
                AbrirModal(ModalTraduccion);
            }
            else if (e.CommandName == "Eliminar")
            {
                Intentar(() => { _bo.EliminarTraduccion(id); Mensaje(T("IDIOMAS_MSG_TRAD_ELIMINADA"), "alert-success"); });
                CargarTraducciones();
                CargarIdiomas();
                SujetoIdioma.Actual.Notificar();
            }
        }

        private void LimpiarTraduccion()
        {
            HfTraduccionId.Value = "0";
            TxtClave.Text = TxtTexto.Text = "";
            TxtModulo.Text = DdlModulo.SelectedValue;
            PanelErrorModalTraduccion.Visible = false;
            Etiquetar(tituloModalTraduccion, "IDIOMAS_TIT_NUEVA_TRAD");
            Etiquetar(BtnGuardarTraduccion, "IDIOMAS_BTN_CREAR_TRAD");
        }

        protected string ConfirmarEliminar(object clave)
        {
            var texto = T("IDIOMAS_CONFIRMAR_ELIMINAR", (clave ?? "").ToString());
            return ConfirmarAccion(new Confirmacion { Mensaje = texto, Boton = T("BTN_ELIMINAR") });
        }

        // ---- Ayudas ----

        private void Intentar(Action accion)
        {
            try { accion(); }
            catch (ExcepcionNegocio ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private static void ErrorEnDialogo(Panel panel, string texto)
        {
            panel.Visible = true;
            panel.Controls.Clear();
            panel.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
