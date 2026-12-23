using System;
using System.Linq;
using System.ServiceModel;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Identidad;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Clientes : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_CLIENTE" };

        private const string Modal = "modalCliente";
        private const string ModalImportar = "modalImportar";

        private readonly BO_Cliente _bo = new BO_Cliente();
        private readonly BO_FactorRiesgo _boFactor = new BO_FactorRiesgo();

        protected void Page_Load(object sender, EventArgs e)
        {
            ConfigurarRenaperAjax();
            // Sin filtro el export trae a todos los clientes: se pide confirmacion.
            BtnExportar.OnClientClick =
                "if (document.getElementById('" + TxtBuscar.ClientID + "').value.trim() === '' && " +
                "document.getElementById('" + DdlFiltroValidado.ClientID + "').value === '') " +
                "return confirm('" + System.Web.HttpUtility.JavaScriptStringEncode(T("CLIENTES_CONFIRMAR_EXPORTAR_TODOS")) + "'); " +
                "return true;";

            if (!IsPostBack)
            {
                CargarZonas();
                Cargar();
            }
        }

        protected void GridClientes_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridClientes.PageIndex = e.NewPageIndex;
            Cargar();
        }

        private void CargarZonas()
        {
            DdlCp.Items.Clear();
            var seleccione = new ListItem(T("CLIENTES_LBL_SELECCIONE_ZONA"), "");
            seleccione.Attributes[AtributoClave] = "CLIENTES_LBL_SELECCIONE_ZONA";
            DdlCp.Items.Add(seleccione);
            foreach (var z in _boFactor.ListarPorTipo(TipoFactor.Zona).OrderBy(x => x.Clave))
            {
                var label = $"{z.Clave} (x{z.Multiplicador:0.00})";
                DdlCp.Items.Add(new ListItem(label, z.Clave));
            }
        }

        // Clientes que coinciden con los filtros de busqueda (lo que muestra la grilla).
        private System.Collections.Generic.List<Cliente> Filtrados()
        {
            var texto = TxtBuscar.Text.Trim();
            var validado = DdlFiltroValidado.SelectedValue;
            return _bo.Listar()
                .Where(c => Contiene(texto, c.Apellido, c.Nombre, c.Dni, c.Email))
                .Where(c => validado == "" || c.Validado == (validado == "1"))
                .ToList();
        }

        private void Cargar()
        {
            var lista = Ordenar(GridClientes, Filtrados(), OrdenClientes);
            GridClientes.DataSource = lista;
            GridClientes.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
        }

        // Columnas por las que se puede ordenar la grilla (ver PaginaTraducible.Ordenar).
        private static readonly System.Collections.Generic.Dictionary<string, Func<Cliente, object>> OrdenClientes =
            new System.Collections.Generic.Dictionary<string, Func<Cliente, object>>
            {
                ["Dni"] = c => long.TryParse(c.Dni, out var n) ? n : 0L,
                ["Nombre"] = c => c.NombreCompleto,
                ["Edad"] = c => c.Edad,
                ["Email"] = c => c.Email
            };

        protected void GridClientes_Sorting(object sender, GridViewSortEventArgs e)
        {
            AlternarOrden(GridClientes, e.SortExpression);
            Cargar();
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            GridClientes.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroValidado.SelectedIndex = 0;
            GridClientes.PageIndex = 0;
            Cargar();
        }

        // Ayuda visual: marca el campo antes de guardar. La regla (edad entre 18 y 120)
        // es de negocio y la define BO_Cliente, que la vuelve a controlar en el alta,
        // la modificacion y el import XML.
        protected void CvalFechaNac_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = TryFecha(args.Value, out var fecha) && BO_Cliente.EdadValida(fecha);
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                var idCliente = LeerId(HfId.Value);
                var c = idCliente > 0
                    ? _bo.ObtenerPorId(idCliente) ?? throw new ExcepcionNegocio(T("ERR_DATOS_PANTALLA"))
                    : new Cliente();
                c.Dni = TxtDni.Text.Trim();
                c.Nombre = TxtNombre.Text.Trim();
                c.Apellido = TxtApellido.Text.Trim();
                if (TryFecha(TxtFechaNac.Text, out var f)) c.FechaNacimiento = f;
                c.Email = string.IsNullOrWhiteSpace(TxtEmail.Text) ? null : TxtEmail.Text.Trim();
                c.Telefono = string.IsNullOrWhiteSpace(TxtTelefono.Text) ? null : TxtTelefono.Text.Trim();
                c.Direccion = string.IsNullOrWhiteSpace(TxtDireccion.Text) ? null : TxtDireccion.Text.Trim();
                c.CodigoPostal = string.IsNullOrWhiteSpace(DdlCp.SelectedValue) ? null : DdlCp.SelectedValue;
                c.AntecedentesNegativos = ChkAntecedentes.Checked;
                c.RequiereAprobacionEspecial = ChkAprobacionEspecial.Checked;

                // Validado lo decide la BO (BO_Cliente.Guardar): vuelve a consultar el
                // padron sobre el DNI que realmente se guarda. Ni la consulta AJAX del
                // navegador ni un campo del formulario alcanzan para validar al cliente.
                _bo.Guardar(c, HfVersion.Value, out var identidad);
                var motivoSinValidar = (string)null;
                if (identidad == ResultadoIdentidad.NoEncontrada) motivoSinValidar = "CLIENTES_MSG_SIN_VALIDAR_NO_ENCONTRADO";
                else if (identidad == ResultadoIdentidad.Fallecido) motivoSinValidar = "CLIENTES_MSG_SIN_VALIDAR_FALLECIDO";
                else if (identidad == ResultadoIdentidad.SinServicio) motivoSinValidar = "CLIENTES_MSG_SIN_VALIDAR_SIN_SERVICIO";

                if (motivoSinValidar == null) Mensaje(T("CLIENTES_MSG_GUARDADO"), "alert-success");
                else Mensaje(T("CLIENTES_MSG_GUARDADO") + " " + T(motivoSinValidar), "alert-warning");
                LimpiarForm();
                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(MensajeError(ex));
                AbrirModal(Modal);
            }
        }

        protected void BtnRenaper_Click(object sender, EventArgs e)
        {
            var dni = TxtDni.Text.Trim();
            if (dni.Length == 0)
            {
                EstadoRenaper("CLIENTES_MSG_RENAPER_SIN_DNI", "text-muted");
                AbrirModal(Modal);
                return;
            }

            // Misma consulta que Renaper.ashx (BO_Cliente.ConsultarIdentidad: patente,
            // formato del DNI y bitacora); aca ademas se completan los datos del padron.
            ResultadoIdentidad identidad;
            PersonaIdentidad persona;
            try
            {
                identidad = _bo.ConsultarIdentidad(dni, out persona);
            }
            catch (ExcepcionNegocio ex)
            {
                EstadoRenaper(null, "text-danger", ex.Message);
                AbrirModal(Modal);
                return;
            }

            if (identidad == ResultadoIdentidad.Verificada || identidad == ResultadoIdentidad.Fallecido)
            {
                TxtNombre.Text = persona.Nombre;
                TxtApellido.Text = persona.Apellido;
                TxtFechaNac.Text = Formato.TextoFecha(persona.FechaNacimiento);
            }

            switch (identidad)
            {
                case ResultadoIdentidad.Verificada:
                    EstadoRenaper("CLIENTES_MSG_RENAPER_VERIFICADO", "text-success");
                    break;
                case ResultadoIdentidad.Fallecido:
                    EstadoRenaper("CLIENTES_MSG_RENAPER_FALLECIDO", "text-danger");
                    break;
                case ResultadoIdentidad.NoEncontrada:
                    EstadoRenaper("CLIENTES_MSG_RENAPER_NO_ENCONTRADO", "text-danger");
                    break;
                default:
                    EstadoRenaper("CLIENTES_MSG_RENAPER_NO_DISPONIBLE", "text-warning");
                    break;
            }

            AbrirModal(Modal);
        }

        // La consulta al padron la hace la BO a traves de IServicioIdentidad (RF-05):
        // la pagina ya no conoce el proxy SOAP ni su URL. La usa el import XML.
        private static ResultadoIdentidad ConsultarIdentidad(string dni) => ServicioIdentidad.Consultar(dni);

        // A-01: datos para Scripts/renaper.js (consulta sin recargar). Los textos van
        // traducidos; los ids son los de los campos que completa.
        private void ConfigurarRenaperAjax()
        {
            var a = BtnRenaper.Attributes;
            a["data-renaper-url"] = ResolveUrl("~/Renaper.ashx");
            a["data-renaper-dni"] = TxtDni.ClientID;
            a["data-renaper-nombre"] = TxtNombre.ClientID;
            a["data-renaper-apellido"] = TxtApellido.ClientID;
            a["data-renaper-fecha"] = TxtFechaNac.ClientID;
            a["data-renaper-estado"] = LblRenaper.ClientID;
            a["data-txt-consultando"] = T("CLIENTES_MSG_RENAPER_CONSULTANDO");
            a["data-txt-sin-dni"] = T("CLIENTES_MSG_RENAPER_SIN_DNI");
            a["data-txt-error"] = T("AJAX_ERR_GENERAL");
        }

        // Recibe la clave del texto: la etiqueta se traduce en PreRender y el
        // Text queda como texto de respaldo. Sin clave, muestra el texto tal cual
        // (un error de la BO ya traducido).
        private void EstadoRenaper(string clave, string css, string texto = null)
        {
            if (clave != null) Etiquetar(LblRenaper, clave);
            else LblRenaper.Attributes.Remove(AtributoClave);
            LblRenaper.Text = System.Web.HttpUtility.HtmlEncode(texto ?? T(clave));
            LblRenaper.CssClass = "small " + css;
        }

        protected void BtnExportar_Click(object sender, EventArgs e)
        {
            Response.Clear();
            Response.ContentType = "application/xml";
            Response.AddHeader("Content-Disposition", $"attachment;filename=clientes_{DateTime.Now:yyyyMMdd_HHmm}.xml");
            // Solo los clientes del filtro actual (si se busco uno, se exporta ese).
            _bo.ExportarXml(Response.OutputStream, Filtrados());
            Response.Flush();
            Response.SuppressContent = true;
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void BtnImportar_Click(object sender, EventArgs e)
        {
            if (!FileXml.HasFile)
            {
                ErrorEnImportar(T("CLIENTES_MSG_IMPORTAR_SIN_ARCHIVO"));
                AbrirModal(ModalImportar);
                return;
            }
            try
            {
                // Un cliente que el archivo trae como validado se vuelve a consultar en
                // el padron: el import no es una forma de saltear la validacion.
                var cantidad = _bo.ImportarXml(FileXml.PostedFile.InputStream,
                    dni => ConsultarIdentidad(dni) == ResultadoIdentidad.Verificada, out var avisos);
                Mensaje(T("CLIENTES_MSG_IMPORTADOS", cantidad)
                        + (avisos.Count == 0 ? "" : " " + string.Join(" ", avisos.Take(5)) + (avisos.Count > 5 ? " (+" + (avisos.Count - 5) + ")" : "")),
                    avisos.Count == 0 ? "alert-success" : "alert-warning");
                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnImportar(MensajeError(ex));
                AbrirModal(ModalImportar);
            }
        }

        private void ErrorEnImportar(string texto)
        {
            PanelErrorImportar.Visible = true;
            PanelErrorImportar.Controls.Clear();
            PanelErrorImportar.Controls.Add(new System.Web.UI.LiteralControl(
                System.Web.HttpUtility.HtmlEncode(texto)));
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            LimpiarForm();
            AbrirModal(Modal);
        }

        protected void GridClientes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page" || e.CommandName == "Sort") return;   // paginado y orden: los manejan PageIndexChanging y Sorting
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "EditarCliente")
            {
                var c = _bo.ObtenerPorId(id);
                if (c == null) return;
                HfId.Value = c.Id.ToString();
                HfVersion.Value = Concurrencia.Version(c);
                TxtDni.Text = c.Dni;
                TxtNombre.Text = c.Nombre;
                TxtApellido.Text = c.Apellido;
                TxtFechaNac.Text = Formato.TextoFecha(c.FechaNacimiento);
                TxtEmail.Text = c.Email;
                TxtTelefono.Text = c.Telefono;
                TxtDireccion.Text = c.Direccion;
                var match = DdlCp.Items.FindByValue(c.CodigoPostal ?? "");
                DdlCp.SelectedValue = match != null ? match.Value : "";
                TxtSiniestros.Text = c.CantidadSiniestros.ToString();
                ChkAntecedentes.Checked = c.AntecedentesNegativos;
                ChkAprobacionEspecial.Checked = c.RequiereAprobacionEspecial;
                Etiquetar(tituloModal, "CLIENTES_TIT_EDITAR", c.Id);
                PhPestanas.Visible = true;
                Cambios.Mostrar("Cliente", c.Id);
                Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                PanelErrorModal.Visible = false;
                LimpiarEstadoRenaper();
                AbrirModal(Modal);
            }
            else if (e.CommandName == "EliminarCliente")
            {
                try { _bo.Baja(id); Mensaje(T("CLIENTES_MSG_BAJA"), "alert-success"); Cargar(); }
                catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            }
        }

        private void LimpiarForm()
        {
            HfId.Value = "0";
            HfVersion.Value = "";
            TxtDni.Text = TxtNombre.Text = TxtApellido.Text = TxtFechaNac.Text = "";
            TxtEmail.Text = TxtTelefono.Text = TxtDireccion.Text = "";
            if (DdlCp.Items.Count > 0) DdlCp.SelectedIndex = 0;
            TxtSiniestros.Text = "0";
            ChkAntecedentes.Checked = ChkAprobacionEspecial.Checked = false;
            Etiquetar(tituloModal, "CLIENTES_TIT_NUEVO");
            PhPestanas.Visible = false;
            Etiquetar(BtnGuardar, "CLIENTES_BTN_CREAR");
            PanelErrorModal.Visible = false;
            LimpiarEstadoRenaper();
        }

        private void LimpiarEstadoRenaper()
        {
            LblRenaper.Attributes.Remove(AtributoClave);
            LblRenaper.Text = "";
            LblRenaper.CssClass = "small";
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
