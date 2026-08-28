using System;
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

        private static readonly Dictionary<string, string> EtiquetaPorTipo = new Dictionary<string, string>
        {
            { "Edad",                "Edad" },
            { "Zona",                "Zona" },
            { "AntiguedadVehiculo",  "Antiguedad Vehiculo" },
            { "TipoVehiculo",        "Tipo Vehiculo" },
            { "Antecedentes",        "Antecedentes" },
            { "Historial",           "Historial" }
        };

        private static readonly Dictionary<string, string> HintPorTipo = new Dictionary<string, string>
        {
            { "Edad",                "Rango en anos. Ej. \"18-25\", \"26-35\", \"66+\"." },
            { "Zona",                "Codigo de zona. Ej. CABA, GBA, INTERIOR, RURAL." },
            { "AntiguedadVehiculo",  "Rango en anos del vehiculo. Ej. \"0-3\", \"4-7\", \"16+\"." },
            { "TipoVehiculo",        "Categoria del vehiculo en mayusculas. Ej. SEDAN, SUV, MOTO." },
            { "Antecedentes",        "Cantidad de siniestros. Ej. \"0\", \"1\", \"2\", \"4+\"." },
            { "Historial",           "Codigo de historial. \"LIMPIO\" o \"CON_OBS\"." }
        };

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                if (string.IsNullOrEmpty(HfTipoActivo.Value)) HfTipoActivo.Value = "Edad";
                HfId.Value = "0";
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

                int id = int.Parse(HfId.Value);
                var f = id > 0 ? _bo.ObtenerPorId(id) : new FactorRiesgo();
                f.Tipo = tipo;
                f.Clave = (TxtClave.Text ?? string.Empty).Trim();
                if (tipo == TipoFactor.Zona || tipo == TipoFactor.TipoVehiculo || tipo == TipoFactor.Historial)
                {
                    f.Clave = f.Clave.ToUpperInvariant();
                }

                decimal mult;
                decimal.TryParse(TxtMult.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out mult);
                f.Multiplicador = mult;
                f.Descripcion = string.IsNullOrWhiteSpace(TxtDesc.Text) ? null : TxtDesc.Text.Trim();

                if (f.Id == 0) _bo.Alta(f);
                else _bo.Modificar(f);

                Mensaje(f.Id == 0 ? "Factor creado." : "Factor actualizado.", "alert-success");
                CargarGrilla();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(ex.Message);
                AbrirModal(Modal);
            }
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            LimpiarForm();
            tituloModal.InnerText = "Nuevo factor";
            BtnGuardar.Text = "Crear factor";
            PanelErrorModal.Visible = false;
            AbrirModal(Modal);
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var f = _bo.ObtenerPorId(id);
                if (f == null) return;
                HfId.Value = f.Id.ToString();
                TxtClave.Text = f.Clave;
                TxtMult.Text = f.Multiplicador.ToString(CultureInfo.InvariantCulture);
                TxtDesc.Text = f.Descripcion;
                tituloModal.InnerText = "Editar: " + f.Clave;
                BtnGuardar.Text = "Guardar cambios";
                PanelErrorModal.Visible = false;
                AbrirModal(Modal);
            }
            else if (e.CommandName == "Eliminar")
            {
                try { _bo.Baja(id); Mensaje("Factor dado de baja.", "alert-success"); CargarGrilla(); }
                catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
            }
        }

        private void CargarGrilla()
        {
            var tipo = ParseTipo(HfTipoActivo.Value);
            Grid.DataSource = _bo.ListarPorTipo(tipo);
            Grid.DataBind();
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

            LitTipoFormulario.Text = EtiquetaPorTipo[clave];
            LitTipoGrilla.Text = EtiquetaPorTipo[clave];
            LitHintClave.Text = HintPorTipo.ContainsKey(clave) ? HintPorTipo[clave] : "";

            bool esZona = clave == "Zona";
            PanelMapa.Visible = esZona;
            PanelLeafletAssets.Visible = esZona;
            if (esZona)
            {
                var factores = _bo.ListarPorTipo(TipoFactor.Zona);
                var conteos = _boCliente.ConteoPorZona();
                ZonasJson = MapaZonas.ConstruirCarga(factores, conteos);
            }
        }

        private void LimpiarForm()
        {
            HfId.Value = "0";
            TxtClave.Text = "";
            TxtMult.Text = "";
            TxtDesc.Text = "";
        }

        private static TipoFactor ParseTipo(string value)
        {
            return Enum.TryParse(value, out TipoFactor t) ? t : TipoFactor.Edad;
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
