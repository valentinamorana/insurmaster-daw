using System;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Builders;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Vehiculos : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_VEHICULO" };

        private const string Modal = "modalVehiculo";

        private readonly BO_Vehiculo _boVeh = new BO_Vehiculo();
        private readonly BO_Cliente _boCli = new BO_Cliente();

        // Catalogo marca -> modelos para el script que filtra el datalist de modelos.
        protected string CatalogoJson => CatalogoVehiculos.ComoJson();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                int clienteId;
                if (!int.TryParse(Request.QueryString["cliente"], out clienteId))
                {
                    VolverAClientes();
                    return;
                }
                HfClienteId.Value = clienteId.ToString();
                var c = _boCli.ObtenerPorId(clienteId);
                if (c == null || !c.Activo)
                {
                    VolverAClientes();
                    return;
                }
                // Label.Text no codifica: nombre y DNI los carga el usuario.
                LblCliente.Text = System.Web.HttpUtility.HtmlEncode(c.NombreCompleto + " (DNI " + c.Dni + ")");
                CargarTiposFiltro();
                CargarAnios();
                CargarMarcas();
                Cargar();
            }
        }

        private const int AnioMinimo = 1950;

        // Del proximo anio a 1950, el mas nuevo primero, con una primera opcion vacia
        // (VEHICULOS_LBL_SELECCIONE, valor "") para que RfvAnio (InitialValue="")
        // exija elegir uno. El rango real lo sigue validando BO_Vehiculo.
        private void CargarAnios()
        {
            DdlAnio.Items.Clear();
            var seleccione = new ListItem(T("VEHICULOS_LBL_SELECCIONE"), "");
            seleccione.Attributes[AtributoClave] = "VEHICULOS_LBL_SELECCIONE";
            DdlAnio.Items.Add(seleccione);
            for (var anio = DateTime.Now.Year + 1; anio >= AnioMinimo; anio--)
            {
                var texto = anio.ToString(CultureInfo.InvariantCulture);
                DdlAnio.Items.Add(new ListItem(texto, texto));
            }
        }

        // Sugerencias del datalist de marcas. Los valores van codificados: el
        // catalogo es fijo, pero el Literal no codifica nada por si solo.
        private void CargarMarcas()
        {
            var opciones = new System.Text.StringBuilder();
            foreach (var marca in CatalogoVehiculos.Marcas)
                opciones.Append("<option value=\"").Append(System.Web.HttpUtility.HtmlEncode(marca)).Append("\"></option>");
            LitMarcas.Text = opciones.ToString();
        }

        // En edicion: si el anio guardado no esta en la lista (fuera del rango
        // actual), se agrega para no perderlo ni mostrar otro.
        private void SeleccionarAnio(int anio)
        {
            var valor = anio.ToString(CultureInfo.InvariantCulture);
            if (DdlAnio.Items.FindByValue(valor) == null)
                DdlAnio.Items.Add(new ListItem(valor, valor));
            DdlAnio.SelectedValue = valor;
        }

        private void VolverAClientes()
        {
            Response.Redirect("Clientes.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        private void Cargar()
        {
            // El campo oculto se puede editar desde el navegador.
            int clienteId;
            if (!int.TryParse(HfClienteId.Value, out clienteId)) { VolverAClientes(); return; }
            var texto = TxtBuscar.Text.Trim();
            var tipo = DdlFiltroTipo.SelectedValue;
            var lista = _boVeh.ListarPorCliente(clienteId)
                .Where(v => Contiene(texto, v.Patente, v.Marca, v.Modelo, v.NumeroMotor, v.NumeroChasis))
                .Where(v => tipo == "" || v.TipoVehiculo == tipo)
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
        }

        // El combo de filtro reutiliza los tipos del formulario de alta, mas "Todos".
        private void CargarTiposFiltro()
        {
            DdlFiltroTipo.Items.Clear();
            var todos = new ListItem(T("LBL_TODOS"), "");
            todos.Attributes[AtributoClave] = "LBL_TODOS";
            DdlFiltroTipo.Items.Add(todos);
            foreach (ListItem item in DdlTipo.Items)
            {
                var copia = new ListItem(TCodigo("TIPOVEHICULO_", item.Value), item.Value);
                copia.Attributes[AtributoClave] = item.Attributes[AtributoClave];
                DdlFiltroTipo.Items.Add(copia);
            }
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroTipo.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                int clienteId, id;
                if (!int.TryParse(HfClienteId.Value, out clienteId) || !int.TryParse(HfVehId.Value, out id))
                {
                    VolverAClientes();
                    return;
                }
                int anio; int.TryParse(DdlAnio.SelectedValue, NumberStyles.None, CultureInfo.InvariantCulture, out anio);
                // Builder: el alta parte de un vehiculo nuevo del cliente; la
                // modificacion, del guardado (conserva lo que el formulario no edita).
                // La normalizacion (mayusculas, opcionales vacios) la hace el builder.
                VehiculoBuilder builder;
                if (id > 0)
                {
                    var existente = _boVeh.ObtenerPorId(id);
                    // HfVehId se puede editar: el vehiculo tiene que ser del cliente de la pantalla.
                    if (existente == null || existente.ClienteId != clienteId)
                    {
                        Mensaje(T("ERR_DATOS_PANTALLA"), "alert-danger");
                        Cargar();
                        return;
                    }
                    builder = VehiculoBuilder.Desde(existente);
                }
                else
                {
                    builder = new VehiculoBuilder().ConCliente(clienteId).ComoNuevo();
                }
                var v = builder
                    .ConDatosBasicos(TxtPatente.Text, TxtMarca.Text, TxtModelo.Text, anio)
                    .ConIdentificadores(TxtMotor.Text, TxtChasis.Text)
                    .ConTipo(DdlTipo.SelectedValue)
                    .ConValores(ParseDec(TxtValorMercado.Text), null)
                    .Build();

                if (v.Id == 0) _boVeh.Alta(v);
                else _boVeh.Modificar(v, HfVersion.Value);

                Mensaje(T("VEHICULOS_MSG_GUARDADO"), "alert-success");
                Limpiar();
                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(MensajeError(ex));
                AbrirModal(Modal);
            }
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            Limpiar();
            AbrirModal(Modal);
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var v = _boVeh.ObtenerPorId(id); if (v == null) return;
                HfVehId.Value = v.Id.ToString();
                HfVersion.Value = Concurrencia.Version(v);
                TxtPatente.Text = v.Patente;
                // Marca y modelo van tal cual, esten o no en el catalogo: el datalist solo sugiere.
                TxtMarca.Text = v.Marca;
                TxtModelo.Text = v.Modelo;
                SeleccionarAnio(v.AnioFabricacion);
                if (DdlTipo.Items.FindByValue(v.TipoVehiculo) != null) DdlTipo.SelectedValue = v.TipoVehiculo;
                TxtMotor.Text = v.NumeroMotor;
                TxtChasis.Text = v.NumeroChasis;
                TxtValorMercado.Text = TextoDecimalNumber(v.ValorMercado, "0.##");
                Etiquetar(tituloModal, "VEHICULOS_TIT_EDITAR", v.Id);
                PhPestanas.Visible = true;
                Cambios.Mostrar("Vehiculo", v.Id);
                Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                PanelErrorModal.Visible = false;
                AbrirModal(Modal);
            }
            else if (e.CommandName == "Eliminar")
            {
                try { _boVeh.Baja(id); Mensaje(T("VEHICULOS_MSG_BAJA"), "alert-success"); Cargar(); }
                catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            }
        }

        private void Limpiar()
        {
            HfVehId.Value = "0";
            HfVersion.Value = "";
            TxtPatente.Text = TxtMarca.Text = TxtModelo.Text = "";
            DdlAnio.ClearSelection();   // vuelve a la primera opcion: "Seleccioná…" (valor "")
            TxtMotor.Text = TxtChasis.Text = TxtValorMercado.Text = "";
            DdlTipo.SelectedValue = "SEDAN";
            Etiquetar(tituloModal, "VEHICULOS_TIT_NUEVO");
            PhPestanas.Visible = false;
            Etiquetar(BtnGuardar, "VEHICULOS_BTN_CREAR");
            PanelErrorModal.Visible = false;
        }

        private static decimal? ParseDec(string s)
        {
            return LeerDecimal(s);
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
