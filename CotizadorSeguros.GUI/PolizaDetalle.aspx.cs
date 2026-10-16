using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Documentos;
using CotizadorSeguros.BO.Endosos;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class PolizaDetalle : PaginaSegura
    {
        // Ver el detalle requiere poder emitir o endosar (mismo criterio que Polizas.aspx).
        // Las acciones de endoso ademas exigen ENDOSAR_POLIZA (ver PuedeEndosar()).
        protected override string[] PatentesRequeridas => new[] { "EMITIR_POLIZA", "ENDOSAR_POLIZA" };

        private readonly BO_Poliza _bo = new BO_Poliza();
        private readonly BO_TipoCobertura _boTC = new BO_TipoCobertura();
        private readonly BO_Vehiculo _boVeh = new BO_Vehiculo();

        private int PolizaId
        {
            get { int id; int.TryParse(Request.QueryString["id"], out id); return id; }
        }

        // Invoker del patron Command, uno por poliza y por sesion (Session es InProc:
        // los comandos guardan en memoria el estado previo que necesitan para
        // deshacer). Cada endoso de esta pagina pasa por el, asi el ultimo se puede
        // deshacer; BO_Poliza controla que siga siendo el ultimo endoso en la base.
        private string ClaveInvoker => "PolizaInvoker_" + PolizaId;

        // Para no acumular invokers en la sesion: se guardan los de las ultimas
        // polizas endosadas (los mas viejos se descartan) y uno que queda vacio
        // despues de deshacer se borra.
        private const int MaxInvokersEnSesion = 5;
        private const string ClaveOrdenInvokers = "PolizaInvokers_Orden";

        private PolizaCommandInvoker Invoker
        {
            get
            {
                var invoker = Session[ClaveInvoker] as PolizaCommandInvoker;
                if (invoker == null)
                {
                    invoker = new PolizaCommandInvoker(PolizaId);
                    Session[ClaveInvoker] = invoker;
                }
                RecordarInvoker();
                return invoker;
            }
        }

        // Pone esta poliza como la mas reciente y descarta los invokers que pasan el limite.
        private void RecordarInvoker()
        {
            var orden = Session[ClaveOrdenInvokers] as List<string> ?? new List<string>();
            orden.Remove(ClaveInvoker);
            orden.Add(ClaveInvoker);
            while (orden.Count > MaxInvokersEnSesion)
            {
                Session.Remove(orden[0]);
                orden.RemoveAt(0);
            }
            Session[ClaveOrdenInvokers] = orden;
        }

        private void OlvidarInvokerSiVacio()
        {
            var invoker = InvokerSiExiste;
            if (invoker == null || invoker.TieneComandosParaDeshacer) return;
            Session.Remove(ClaveInvoker);
            (Session[ClaveOrdenInvokers] as List<string>)?.Remove(ClaveInvoker);
        }

        // Sin crear el invoker: solo mirar la pagina no debe dejar nada en Session.
        private PolizaCommandInvoker InvokerSiExiste => Session[ClaveInvoker] as PolizaCommandInvoker;

        protected void Page_Load(object sender, EventArgs e)
        {
            BtnCancelar.OnClientClick = Confirmar("POLIZADETALLE_CONFIRMAR_CANCELAR");
            BtnDeshacer.OnClientClick = Confirmar("POLIZADETALLE_CONFIRMAR_DESHACER");
            if (PolizaId <= 0)
            {
                Response.Redirect("Polizas.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack) CargarTodo();
        }

        private void CargarTodo()
        {
            var p = _bo.ObtenerPorId(PolizaId);
            if (p == null)
            {
                Response.Redirect("Polizas.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // Label.Text no codifica: todo dato que viene de la base pasa por HtmlEncode.
            LitNumero.Text = HttpUtility.HtmlEncode(p.NumeroPoliza);
            // Estado efectivo: una poliza con la vigencia terminada se muestra Vencida.
            LitEstado.Text = HttpUtility.HtmlEncode(TEnum(BO_Poliza.EstadoEfectivo(p)));
            LitCliente.Text = HttpUtility.HtmlEncode(p.Cliente?.NombreCompleto ?? "-");
            LitProducto.Text = HttpUtility.HtmlEncode(p.Producto?.Nombre ?? "-");
            LitCobertura.Text = HttpUtility.HtmlEncode(p.TipoCobertura?.Nombre ?? "-");
            LitVigencia.Text = $"{p.FechaInicio:yyyy/MM/dd} - {p.FechaFin:yyyy/MM/dd}";
            LitPrima.Text = p.Prima.ToString("C2");
            var meses = BO_Poliza.MesesDeVigencia(p);
            Etiquetar(LitEtiquetaPeriodo, "POLIZADETALLE_LBL_TOTAL_PERIODO", meses);
            LitTotalPeriodo.Text = BO_Poliza.PrimaDelPeriodo(p.Prima, meses).ToString("C2");
            // Los endosos solo se ofrecen a quien puede hacerlos (el servidor los
            // rechazaba igual, pero el operador veia botones que no podia usar).
            PanelEndosos.Visible = UsuarioTienePatente("ENDOSAR_POLIZA");
            LitFormaPago.Text = HttpUtility.HtmlEncode(TCodigo("FORMAPAGO_", p.FormaPago));

            GridVeh.DataSource = p.Vehiculos;
            GridVeh.DataBind();

            GridVersiones.DataSource = _bo.ListarVersiones(p.Id);
            GridVersiones.DataBind();

            GridEndosos.DataSource = _bo.ListarEndosos(p.Id);
            GridEndosos.DataBind();
            ActualizarDeshacer();

            // Coberturas para cambio
            DdlNuevaCobertura.Items.Clear();
            foreach (var t in _boTC.Listar().Where(t => t.Id != p.TipoCoberturaId))
                DdlNuevaCobertura.Items.Add(new ListItem($"{t.Nombre} (+{t.PorcentajePrima}%)", t.Id.ToString()));

            // Vehiculos del cliente que NO esten ya en la poliza
            DdlVehiculoAlta.Items.Clear();
            var idsEnPoliza = new HashSet<int>(
                p.Vehiculos.Where(pv => !pv.FechaBaja.HasValue).Select(pv => pv.VehiculoId));
            foreach (var v in _boVeh.ListarPorCliente(p.ClienteId).Where(v => !idsEnPoliza.Contains(v.Id)))
                DdlVehiculoAlta.Items.Add(new ListItem($"{v.Patente} - {v.Marca} {v.Modelo}", v.Id.ToString()));
        }

        // Paginado de las grillas: solo se re-enlaza la grilla que cambia de pagina,
        // asi no se pierden las selecciones de los formularios de endoso.
        protected void GridVeh_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridVeh.PageIndex = e.NewPageIndex;
            GridVeh.DataSource = _bo.ObtenerPorId(PolizaId)?.Vehiculos;
            GridVeh.DataBind();
        }

        protected void GridVersiones_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridVersiones.PageIndex = e.NewPageIndex;
            GridVersiones.DataSource = _bo.ListarVersiones(PolizaId);
            GridVersiones.DataBind();
        }

        protected void GridEndosos_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridEndosos.PageIndex = e.NewPageIndex;
            GridEndosos.DataSource = _bo.ListarEndosos(PolizaId);
            GridEndosos.DataBind();
        }

        protected void GridVeh_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "BajaVehiculo")
            {
                if (!PuedeEndosar()) return;
                int polizaVehiculoId = int.Parse(e.CommandArgument.ToString());
                try
                {
                    _bo.BajaVehiculoFlota(PolizaId, polizaVehiculoId, T("POLIZADETALLE_MOTIVO_BAJA_VEH"), Invoker);
                    Mensaje(T("POLIZADETALLE_MSG_VEH_BAJA"), "alert-success");
                    CargarTodo();
                }
                catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            }
        }

        protected void BtnSuspender_Click(object sender, EventArgs e)
        {
            if (!PuedeEndosar()) return;
            if (!Page.IsValid) return;
            try { _bo.Suspender(PolizaId, TxtMotivoSusp.Text, Invoker); Mensaje(T("POLIZADETALLE_MSG_SUSPENDIDA"), "alert-success"); CargarTodo(); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnReactivar_Click(object sender, EventArgs e)
        {
            if (!PuedeEndosar()) return;
            try { _bo.Reactivar(PolizaId, Invoker); Mensaje(T("POLIZADETALLE_MSG_REACTIVADA"), "alert-success"); CargarTodo(); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnCancelar_Click(object sender, EventArgs e)
        {
            if (!PuedeEndosar()) return;
            if (!Page.IsValid) return;
            try { _bo.Cancelar(PolizaId, TxtMotivoCanc.Text, Invoker); Mensaje(T("POLIZADETALLE_MSG_CANCELADA"), "alert-success"); CargarTodo(); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnRenovar_Click(object sender, EventArgs e)
        {
            if (!PuedeEndosar()) return;
            if (!Page.IsValid) return;
            try
            {
                int meses; int.TryParse(TxtMesesRenov.Text, out meses);
                _bo.Renovar(PolizaId, meses, Invoker);
                Mensaje(T("POLIZADETALLE_MSG_RENOVADA", meses), "alert-success");
                CargarTodo();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnCambiarCob_Click(object sender, EventArgs e)
        {
            if (!PuedeEndosar()) return;
            if (!Page.IsValid) return;
            try
            {
                int nueva = int.Parse(DdlNuevaCobertura.SelectedValue);
                _bo.CambiarCobertura(PolizaId, nueva, Invoker);
                Mensaje(T("POLIZADETALLE_MSG_COB_CAMBIADA"), "alert-success");
                CargarTodo();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnAltaVeh_Click(object sender, EventArgs e)
        {
            if (!PuedeEndosar()) return;
            if (!Page.IsValid) return;
            try
            {
                int vid = int.Parse(DdlVehiculoAlta.SelectedValue);
                _bo.AltaVehiculoFlota(PolizaId, vid, Invoker);
                Mensaje(T("POLIZADETALLE_MSG_VEH_AGREGADO"), "alert-success");
                CargarTodo();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnDeshacer_Click(object sender, EventArgs e)
        {
            if (!PuedeEndosar()) return;
            try
            {
                var deshecho = _bo.DeshacerUltimoEndoso(PolizaId, InvokerSiExiste);
                OlvidarInvokerSiVacio();
                Mensaje(T("POLIZADETALLE_MSG_ENDOSO_DESHECHO", deshecho.Descripcion), "alert-success");
                CargarTodo();
            }
            catch (Exception ex)
            {
                Mensaje(MensajeError(ex), "alert-danger");
                // Pudo dejar de ser deshacible (otro usuario endoso entre medio).
                ActualizarDeshacer();
            }
        }

        // El boton aparece solo si hay algo que esta sesion pueda deshacer y el
        // usuario puede endosar. El servidor lo vuelve a controlar al hacer clic.
        private void ActualizarDeshacer()
        {
            BtnDeshacer.Visible = UsuarioTienePatente("ENDOSAR_POLIZA") && _bo.PuedeDeshacer(PolizaId, InvokerSiExiste);
        }

        protected void BtnPdf_Click(object sender, EventArgs e)
        {
            var p = _bo.ObtenerPorId(PolizaId);
            if (p == null) return;
            var bytes = new GeneradorPdfPoliza().Generar(p);
            Response.Clear();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", $"attachment;filename={p.NumeroPoliza}.pdf");
            Response.BinaryWrite(bytes);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }

        // Las operaciones de endoso exigen ENDOSAR_POLIZA, ademas del permiso de pagina.
        // Sin esto, un usuario que solo puede EMITIR (o que llega por postback manipulado)
        // podria suspender/cancelar/renovar/cambiar cobertura de cualquier poliza.
        private bool PuedeEndosar()
        {
            if (UsuarioTienePatente("ENDOSAR_POLIZA")) return true;
            Mensaje(T("POLIZADETALLE_MSG_SIN_PERMISO"), "alert-danger");
            return false;
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
