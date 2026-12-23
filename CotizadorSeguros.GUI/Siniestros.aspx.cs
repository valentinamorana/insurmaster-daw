using System;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Siniestros (M-01): lista con filtros, detalle con historial y resolucion. Con
    // ?poliza=N (boton del detalle de la poliza) muestra ademas el formulario de denuncia.
    // La BO vuelve a controlar permisos y reglas en cada operacion.
    public partial class Siniestros : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_Siniestro.PatenteDenunciar, BO_Siniestro.PatenteResolver };

        private const string ClaveMensaje = "SiniestroMensaje";
        private readonly BO_Siniestro _bo = new BO_Siniestro();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            Llenar(DdlEstado, typeof(EstadoSiniestro), EstadoTexto, conTodos: true);
            Llenar(DdlTipo, typeof(TipoSiniestro), TipoTexto, conTodos: true);
            Cargar();

            if (int.TryParse(Request.QueryString["poliza"], out var poliza) && poliza > 0
                && UsuarioTienePatente(BO_Siniestro.PatenteDenunciar)) PrepararDenuncia(poliza);
            else if (int.TryParse(Request.QueryString["id"], out var id) && id > 0)
            {
                HfId.Value = id.ToString();
                MostrarDetalle();
            }

            if (Session[ClaveMensaje] is string pendiente)
            {
                Session.Remove(ClaveMensaje);
                Mensaje(pendiente, "alert-success");
            }
        }

        private void Llenar(DropDownList ddl, Type tipo, Func<object, string> texto, bool conTodos)
        {
            ddl.Items.Clear();
            if (conTodos) ddl.Items.Add(new ListItem(T("INCIDENCIAS_LBL_TODOS"), ""));
            foreach (var v in Enum.GetValues(tipo)) ddl.Items.Add(new ListItem(texto(v), v.ToString()));
        }

        // ---- Lista ----

        private void Cargar()
        {
            var f = new FiltroSiniestro();
            if (Enum.TryParse(DdlEstado.SelectedValue, out EstadoSiniestro estado)) f.Estado = estado;
            if (Enum.TryParse(DdlTipo.SelectedValue, out TipoSiniestro tipo)) f.Tipo = tipo;
            if (TryFecha(TxtDesde.Text, out var desde)) f.Desde = desde;
            if (TryFecha(TxtHasta.Text, out var hasta)) f.Hasta = hasta;
            var termino = TxtBuscar.Text.Trim();
            GridSiniestros.DataSource = _bo.Listar(f)
                .Where(s => Contiene(termino, s.Numero, s.NombreCliente, s.NumeroPoliza, s.PatenteVehiculo)).ToList();
            GridSiniestros.DataBind();
        }

        protected void BtnFiltrar_Click(object sender, EventArgs e)
        {
            GridSiniestros.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            DdlEstado.SelectedIndex = DdlTipo.SelectedIndex = 0;
            TxtDesde.Text = TxtHasta.Text = TxtBuscar.Text = "";
            GridSiniestros.PageIndex = 0;
            Cargar();
        }

        protected void GridSiniestros_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridSiniestros.PageIndex = e.NewPageIndex;
            Cargar();
        }

        protected void GridSiniestros_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Ver") return;
            HfId.Value = LeerId(e.CommandArgument?.ToString()).ToString();
            PnlDenuncia.Visible = false;
            MostrarDetalle();
        }

        // ---- Denuncia ----

        private void PrepararDenuncia(int polizaId)
        {
            try
            {
                var p = _bo.PolizaParaDenunciar(polizaId);
                HfPolizaId.Value = polizaId.ToString();
                LblDenunciaTitulo.Text = HttpUtility.HtmlEncode(T("SINIESTROS_TIT_DENUNCIA", p.NumeroPoliza));
                LnkVolverPoliza.NavigateUrl = "PolizaDetalle.aspx?id=" + polizaId;
                DdlVehiculo.Items.Clear();
                DdlVehiculo.Items.Add(new ListItem(T("LBL_SELECCIONAR"), ""));
                foreach (var v in p.Vehiculos.Where(v => v.Vehiculo != null))
                    DdlVehiculo.Items.Add(new ListItem($"{v.Vehiculo.Patente} - {v.Vehiculo.Marca} {v.Vehiculo.Modelo}", v.VehiculoId.ToString()));
                if (DdlVehiculo.Items.Count == 2) DdlVehiculo.SelectedIndex = 1;
                Llenar(DdlTipoDenuncia, typeof(TipoSiniestro), TipoTexto, conTodos: false);
                PnlDenuncia.Visible = true;
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void ValidarFecha(object source, ServerValidateEventArgs args) => args.IsValid = TryFecha(args.Value, out _);

        protected void BtnDenunciar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                TryFecha(TxtFechaOcurrencia.Text, out var fecha);
                TryDecimal(TxtMontoEstimado.Text, out var monto);   // sin monto valido, la BO lo rechaza
                Enum.TryParse(DdlTipoDenuncia.SelectedValue, out TipoSiniestro tipo);
                var s = _bo.Denunciar(LeerId(HfPolizaId.Value), LeerId(DdlVehiculo.SelectedValue), fecha, tipo, TxtDescripcion.Text, monto);
                // Post/Redirect/Get: F5 repite la consulta y no la denuncia.
                Session[ClaveMensaje] = T("SINIESTROS_MSG_DENUNCIADO", s.Numero);
                Response.Redirect("Siniestros.aspx?id=" + s.Id, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        // ---- Detalle y resolucion ----

        private void MostrarDetalle()
        {
            try
            {
                var s = _bo.ObtenerDetalle(LeerId(HfId.Value), out var historial);
                LblDetalleTitulo.Text = HttpUtility.HtmlEncode(s.Numero + " · " + EstadoTexto(s.Estado)
                    + (s.EsHistorico ? " · " + T("SINIESTROS_LBL_HISTORICO") : ""));
                LitCliente.Text = s.NombreCliente;
                LitPoliza.Text = s.NumeroPoliza ?? "-";
                LitVehiculo.Text = s.PatenteVehiculo ?? "-";
                LitTipo.Text = TipoTexto(s.Tipo);
                LitOcurrencia.Text = Formato.Fecha(s.FechaOcurrencia);
                LitDenuncia.Text = Formato.FechaHora(s.FechaDenuncia);
                LitEstimado.Text = s.MontoEstimado.HasValue ? Formato.Moneda(s.MontoEstimado) : "-";
                LitAprobado.Text = s.MontoAprobado.HasValue ? Formato.Moneda(s.MontoAprobado) : "-";
                LitDescripcion.Text = s.Descripcion;

                BtnEvaluar.Visible = BO_Siniestro.PuedePasarA(s, EstadoSiniestro.EnEvaluacion);
                BtnAprobar.Visible = PnlMontoAprobado.Visible = BO_Siniestro.PuedePasarA(s, EstadoSiniestro.Aprobado);
                BtnRechazar.Visible = BO_Siniestro.PuedePasarA(s, EstadoSiniestro.Rechazado);
                BtnPagar.Visible = BO_Siniestro.PuedePasarA(s, EstadoSiniestro.Pagado);
                PnlResolver.Visible = UsuarioTienePatente(BO_Siniestro.PatenteResolver)
                    && (BtnEvaluar.Visible || BtnAprobar.Visible || BtnRechazar.Visible || BtnPagar.Visible);
                BtnAprobar.OnClientClick = Confirmar(s, "SINIESTROS_BTN_APROBAR", "SINIESTROS_CONFIRMAR_APROBAR", "SINIESTROS_CONFIRMAR_APROBAR_CONSEC");
                BtnRechazar.OnClientClick = Confirmar(s, "SINIESTROS_BTN_RECHAZAR", "SINIESTROS_CONFIRMAR_RECHAZAR", null);
                BtnPagar.OnClientClick = Confirmar(s, "SINIESTROS_BTN_PAGAR", "SINIESTROS_CONFIRMAR_PAGAR", null);

                GridHistorial.DataSource = historial;
                GridHistorial.DataBind();
                PnlDetalle.Visible = true;
            }
            catch (Exception ex)
            {
                PnlDetalle.Visible = false;
                Mensaje(MensajeError(ex), "alert-danger");
            }
        }

        // D-04: aprobar, rechazar y pagar no tienen vuelta atras.
        private string Confirmar(Siniestro s, string boton, string mensaje, string consecuencia) => ConfirmarAccion(new Confirmacion
        {
            Titulo = T(boton),
            Mensaje = T(mensaje),
            Consecuencia = consecuencia == null ? null : T(consecuencia),
            Boton = T(boton),
            Irreversible = true,
            GrupoValidacion = "Resolver"
        }.Con(T("SINIESTROS_LBL_SINIESTRO"), s.Numero).Con(T("CONFIRMAR_LBL_POLIZA"), s.NumeroPoliza));

        protected void CambiarEstado_Command(object sender, CommandEventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                var nuevo = (EstadoSiniestro)Enum.Parse(typeof(EstadoSiniestro), (string)e.CommandArgument);
                decimal? monto = null;
                if (nuevo == EstadoSiniestro.Aprobado && TryDecimal(TxtMontoAprobado.Text, out var m)) monto = m;
                _bo.CambiarEstado(LeerId(HfId.Value), nuevo, TxtComentario.Text, monto);
                TxtComentario.Text = TxtMontoAprobado.Text = "";
                Mensaje(T("SINIESTROS_MSG_ESTADO"), "alert-success");
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            Cargar();
            MostrarDetalle();
        }

        protected static string EstadoTexto(object v) => SujetoIdioma.Actual.TraducirCodigo("ESTADOSINIESTRO_", v);
        protected static string TipoTexto(object v) => SujetoIdioma.Actual.TraducirCodigo("TIPOSINIESTRO_", v);
        protected static string EstadoCss(object v) => EstadoVisual.Css(v);

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
