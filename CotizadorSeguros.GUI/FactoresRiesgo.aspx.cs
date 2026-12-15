using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class FactoresRiesgo : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_FACTOR" };

        private const string Modal = "modalFactor";

        private readonly BO_FactorRiesgo _bo = new BO_FactorRiesgo();
        private readonly BO_Cliente _boCliente = new BO_Cliente();

        public string ZonasJson { get; private set; } = "{}";

        // Claves de traduccion de la etiqueta y de la ayuda de cada tipo.
        private static readonly Dictionary<string, string> EtiquetaPorTipo = new Dictionary<string, string>
        {
            { "Edad",                "FACTORES_LBL_EDAD" },
            { "Zona",                "FACTORES_LBL_ZONA" },
            { "AntiguedadVehiculo",  "FACTORES_LBL_ANTIGUEDAD" },
            { "TipoVehiculo",        "FACTORES_LBL_TIPO_VEHICULO" },
            { "Antecedentes",        "FACTORES_LBL_ANTECEDENTES" },
            { "Historial",           "FACTORES_LBL_HISTORIAL" }
        };

        private static readonly Dictionary<string, string> HintPorTipo = new Dictionary<string, string>
        {
            { "Edad",                "FACTORES_AYUDA_EDAD" },
            { "Zona",                "FACTORES_AYUDA_ZONA" },
            { "AntiguedadVehiculo",  "FACTORES_AYUDA_ANTIGUEDAD" },
            { "TipoVehiculo",        "FACTORES_AYUDA_TIPO_VEHICULO" },
            { "Antecedentes",        "FACTORES_AYUDA_ANTECEDENTES" },
            { "Historial",           "FACTORES_AYUDA_HISTORIAL" }
        };

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                if (string.IsNullOrEmpty(HfTipoActivo.Value)) HfTipoActivo.Value = "Edad";
                HfId.Value = "0";
                HfVersion.Value = "";
            }

            AjustarUiSegunTipo();

            if (!IsPostBack)
            {
                CargarGrilla();
            }
        }

        protected void Tab_Click(object sender, EventArgs e)
        {
            var btn = (LinkButton)sender;
            HfTipoActivo.Value = btn.CommandArgument;
            TxtBuscar.Text = "";
            Grid.PageIndex = 0;
            LimpiarForm();
            AjustarUiSegunTipo();
            CargarGrilla();
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                var tipo = ParseTipo(HfTipoActivo.Value);

                int id = LeerId(HfId.Value);
                var f = id > 0 ? _bo.ObtenerPorId(id) : new FactorRiesgo();
                if (f == null) throw new CotizadorSeguros.Entity.ExcepcionNegocio(T("ERR_DATOS_PANTALLA"));
                f.Tipo = tipo;
                // La normalizacion (trim, mayusculas en los codigos) y la validacion del
                // formato de la clave las hace BO_FactorRiesgo: valen para cualquier alta.
                f.Clave = TxtClave.Text;

                decimal mult;
                TryDecimal(TxtMult.Text, out mult);
                f.Multiplicador = mult;
                f.Descripcion = TxtDesc.Text;

                // Alta asigna el Id: hay que saber antes si era nuevo.
                var esNuevo = f.Id == 0;
                if (esNuevo) _bo.Alta(f);
                else _bo.Modificar(f, HfVersion.Value);

                Mensaje(esNuevo ? T("FACTORES_MSG_CREADO") : T("FACTORES_MSG_ACTUALIZADO"), "alert-success");
                CargarGrilla();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(MensajeError(ex));
                AbrirModal(Modal);
            }
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            LimpiarForm();
            Etiquetar(tituloModal, "FACTORES_TIT_NUEVO");
            Etiquetar(BtnGuardar, "FACTORES_BTN_CREAR");
            PanelErrorModal.Visible = false;
            AbrirModal(Modal);
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var f = _bo.ObtenerPorId(id);
                if (f == null) return;
                HfId.Value = f.Id.ToString();
                HfVersion.Value = Concurrencia.Version(f);
                TxtClave.Text = f.Clave;
                TxtMult.Text = TextoDecimalNumber(f.Multiplicador);
                TxtDesc.Text = f.Descripcion;
                Etiquetar(tituloModal, "FACTORES_TIT_EDITAR", f.Clave);
                Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                PanelErrorModal.Visible = false;
                AbrirModal(Modal);
            }
            else if (e.CommandName == "Eliminar")
            {
                try { _bo.Baja(id); Mensaje(T("FACTORES_MSG_BAJA"), "alert-success"); CargarGrilla(); }
                catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            }
        }

        private void CargarGrilla()
        {
            var tipo = ParseTipo(HfTipoActivo.Value);
            var texto = TxtBuscar.Text.Trim();
            var lista = _bo.ListarPorTipo(tipo)
                .Where(f => Contiene(texto, f.Clave, f.Descripcion))
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            CargarGrilla();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            Grid.PageIndex = 0;
            CargarGrilla();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            CargarGrilla();
        }

        private void AjustarUiSegunTipo()
        {
            var clave = HfTipoActivo.Value;
            if (!EtiquetaPorTipo.ContainsKey(clave)) clave = "Edad";

            // Estado visual de los tabs
            foreach (var btn in new[] { TabEdad, TabZona, TabAntig, TabTipoVeh, TabAntec, TabHist })
            {
                btn.CssClass = btn.CommandArgument == clave ? "nav-link active" : "nav-link";
            }

            var etiqueta = T(EtiquetaPorTipo[clave]);
            LitTipoFormulario.Text = T("FACTORES_LBL_TIPO", etiqueta);
            LitTipoGrilla.Text = T("FACTORES_TIT_GRILLA", etiqueta);
            LitHintClave.Text = HintPorTipo.ContainsKey(clave) ? T(HintPorTipo[clave]) : "";

            bool esZona = clave == "Zona";
            PanelMapa.Visible = esZona;
            PanelLeafletAssets.Visible = esZona;
        }

        // Los datos del mapa se arman al final del ciclo: en Load todavia no se
        // ejecuto el alta/edicion/baja del click, y el mapa mostraba las zonas de
        // antes del cambio hasta el proximo postback.
        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (!PanelMapa.Visible) return;
            var factores = _bo.ListarPorTipo(TipoFactor.Zona);
            var conteos = _boCliente.ConteoPorZona();
            ZonasJson = MapaZonas.ConstruirCarga(factores, conteos);
        }

        private void LimpiarForm()
        {
            HfId.Value = "0";
            HfVersion.Value = "";
            TxtClave.Text = "";
            TxtMult.Text = "";
            TxtDesc.Text = "";
        }

        private static TipoFactor ParseTipo(string value)
        {
            // Enum.TryParse acepta cualquier numero ("99"): solo valores definidos.
            return Enum.TryParse(value, out TipoFactor t) && Enum.IsDefined(typeof(TipoFactor), t) ? t : TipoFactor.Edad;
        }

        private void ErrorEnDialogo(string texto)
        {
            PanelErrorModal.Visible = true;
            PanelErrorModal.Controls.Clear();
            PanelErrorModal.Controls.Add(new System.Web.UI.LiteralControl(
                System.Web.HttpUtility.HtmlEncode(texto)));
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
