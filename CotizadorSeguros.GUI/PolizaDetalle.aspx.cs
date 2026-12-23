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
        private readonly BO_Cuota _boCuota = new BO_Cuota();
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
            if (PolizaId <= 0)
            {
                Response.Redirect("Polizas.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (IsPostBack) return;
            // Antes de leer la poliza: puede cambiarle el estado.
            var suspendida = ControlarMora();
            CargarTodo();
            if (suspendida) Mensaje(T("CUOTAS_MSG_SUSPENDIDA"), "alert-warning");
            MostrarMensajePendiente();
        }

        // Mora (M-04): el control diario, adelantado para esta poliza. Si falla, la pantalla
        // se muestra igual y el control diario lo reintenta.
        private bool ControlarMora()
        {
            try { return _boCuota.ControlarMora(PolizaId); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[PolizaDetalle] control de mora: " + ex);
                return false;
            }
        }

        // D-04: cancelar la poliza y deshacer un endoso se confirman en el modal, con
        // el numero de poliza a la vista y una casilla para habilitar el boton.
        private void ConfirmacionesDe(string numeroPoliza)
        {
            BtnCancelar.OnClientClick = ConfirmarAccion(new Confirmacion
            {
                Titulo = T("POLIZADETALLE_BTN_CANCELAR_POL"),
                Mensaje = T("POLIZADETALLE_CONFIRMAR_CANCELAR"),
                Consecuencia = T("POLIZADETALLE_CONFIRMAR_CANCELAR_CONSEC"),
                Boton = T("POLIZADETALLE_BTN_CANCELAR_POL"),
                Irreversible = true,
                GrupoValidacion = "CancelarPoliza"
            }.Con(T("CONFIRMAR_LBL_POLIZA"), numeroPoliza));
            BtnDeshacer.OnClientClick = ConfirmarAccion(new Confirmacion
            {
                Titulo = T("POLIZADETALLE_BTN_DESHACER"),
                Mensaje = T("POLIZADETALLE_CONFIRMAR_DESHACER"),
                Boton = T("POLIZADETALLE_BTN_DESHACER"),
                PideCasilla = true
            }.Con(T("CONFIRMAR_LBL_POLIZA"), numeroPoliza));
        }

        private void CargarTodo()
        {
            // Antes que los datos: si otro endosa en el medio, la version queda vieja y la
            // BO rechaza (al reves se aceptaria un endoso sobre datos que no se vieron).
            VersionMostrada = _bo.VersionDe(PolizaId);
            var p = _bo.ObtenerPorId(PolizaId);
            if (p == null)
            {
                Response.Redirect("Polizas.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // Label.Text no codifica: todo dato que viene de la base pasa por HtmlEncode.
            LitNumero.Text = HttpUtility.HtmlEncode(p.NumeroPoliza);
            ConfirmacionesDe(p.NumeroPoliza);
            // Estado efectivo: una poliza con la vigencia terminada se muestra Vencida.
            LitEstado.Text = HttpUtility.HtmlEncode(TEnum(BO_Poliza.EstadoEfectivo(p)));
            LitEstado.CssClass = EstadoVisual.Css(BO_Poliza.EstadoEfectivo(p));
            LitCliente.Text = HttpUtility.HtmlEncode(p.Cliente?.NombreCompleto ?? "-");
            LitProducto.Text = HttpUtility.HtmlEncode(p.Producto?.Nombre ?? "-");
            LitCobertura.Text = HttpUtility.HtmlEncode(p.TipoCobertura?.Nombre ?? "-");
            LitVigencia.Text = Formato.Fecha(p.FechaInicio) + " - " + Formato.Fecha(p.FechaFin);
            LitPrima.Text = Formato.Moneda(p.Prima);
            var meses = BO_Poliza.MesesDeVigencia(p);
            Etiquetar(LitEtiquetaPeriodo, "POLIZADETALLE_LBL_TOTAL_PERIODO", meses);
            LitTotalPeriodo.Text = Formato.Moneda(BO_Poliza.PrimaDelPeriodo(p.Prima, meses));
            // Los endosos solo se ofrecen a quien puede hacerlos (el servidor los
            // rechazaba igual, pero el operador veia botones que no podia usar).
            PanelEndosos.Visible = UsuarioTienePatente("ENDOSAR_POLIZA");
            LnkSiniestro.Visible = UsuarioTienePatente(BO_Siniestro.PatenteDenunciar);
            LnkSiniestro.NavigateUrl = "Siniestros.aspx?poliza=" + p.Id;
            LitFormaPago.Text = HttpUtility.HtmlEncode(TCodigo("FORMAPAGO_", p.FormaPago));

            GridVeh.DataSource = p.Vehiculos;
            GridVeh.DataBind();

            GridCuotas.DataSource = _boCuota.ListarPorPoliza(p.Id);
            GridCuotas.DataBind();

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

        protected void GridCuotas_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridCuotas.PageIndex = e.NewPageIndex;
            GridCuotas.DataSource = _boCuota.ListarPorPoliza(PolizaId);
            GridCuotas.DataBind();
        }

        protected static string CuotaCss(object c) => EstadoVisual.Css(((Cuota)c).EstadoAl(DateTime.Today));
        protected static string CuotaEstado(object c) => SujetoIdioma.Actual.TraducirCodigo("ESTADOCUOTA_", ((Cuota)c).EstadoAl(DateTime.Today));
        protected static string CuotaMedio(object c) =>
            ((Cuota)c).MedioPago is MedioPago m ? SujetoIdioma.Actual.TraducirCodigo("MEDIOPAGO_", m) : "-";
        protected bool CuotaPagable(object c) =>
            UsuarioTienePatente(BO_Cuota.PatenteRegistrarPago) && ((Cuota)c).Estado != EstadoCuota.Pagada && ((Cuota)c).EsExigible;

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

        // ---- Endosos: Post/Redirect/Get ----
        // Cada endoso termina en una redireccion a esta misma pagina: F5 repite el GET y
        // no el endoso. Ademas manda la version de la poliza que se mostro en pantalla: un
        // doble clic, un reenvio o la pestana de otro usuario llegan con una version vieja
        // y la BO los rechaza (ver BO_Poliza.VersionDe).

        // En ViewState (firmado y atado a la sesion). Sin version no se endosa: "?" no
        // coincide con ninguna.
        private string VersionMostrada
        {
            get { return ViewState["VersionPoliza"] as string ?? "?"; }
            set { ViewState["VersionPoliza"] = value; }
        }

        private string ClaveMensaje => "PolizaMensaje_" + PolizaId;

        // endoso: recibe la version mostrada y devuelve el mensaje de exito.
        private void Endosar(Func<string, string> endoso)
        {
            if (!PuedeEndosar()) return;
            try
            {
                Session[ClaveMensaje] = new[] { endoso(VersionMostrada), "alert-success" };
                VolverAMostrar();
            }
            catch (ExcepcionConcurrencia ex)
            {
                // La pantalla esta desactualizada: se recarga. Si el primer clic de un doble
                // clic ya dejo su mensaje de exito y todavia no se mostro, se conserva.
                if (Session[ClaveMensaje] == null) Session[ClaveMensaje] = new[] { ex.Message, "alert-warning" };
                VolverAMostrar();
            }
            catch (Exception ex)
            {
                // No se aplico nada: se muestra el motivo sin perder lo cargado.
                Mensaje(MensajeError(ex), "alert-danger");
                // Pudo dejar de ser deshacible (otro usuario endoso entre medio).
                ActualizarDeshacer();
            }
        }

        private void VolverAMostrar()
        {
            Response.Redirect("PolizaDetalle.aspx?id=" + PolizaId, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void MostrarMensajePendiente()
        {
            var pendiente = Session[ClaveMensaje] as string[];
            if (pendiente == null) return;
            Session.Remove(ClaveMensaje);
            Mensaje(pendiente[0], pendiente[1]);
        }

        protected void GridVeh_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "BajaVehiculo") return;
            int polizaVehiculoId = int.Parse(e.CommandArgument.ToString());
            Endosar(version =>
            {
                _bo.BajaVehiculoFlota(PolizaId, polizaVehiculoId, T("POLIZADETALLE_MOTIVO_BAJA_VEH"), Invoker, version);
                return T("POLIZADETALLE_MSG_VEH_BAJA");
            });
        }

        protected void BtnSuspender_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            Endosar(version =>
            {
                _bo.Suspender(PolizaId, TxtMotivoSusp.Text, Invoker, version);
                return T("POLIZADETALLE_MSG_SUSPENDIDA");
            });
        }

        protected void BtnReactivar_Click(object sender, EventArgs e)
        {
            Endosar(version =>
            {
                _bo.Reactivar(PolizaId, Invoker, version);
                return T("POLIZADETALLE_MSG_REACTIVADA");
            });
        }

        protected void BtnCancelar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            Endosar(version =>
            {
                _bo.Cancelar(PolizaId, TxtMotivoCanc.Text, Invoker, version);
                return T("POLIZADETALLE_MSG_CANCELADA");
            });
        }

        protected void BtnRenovar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            Endosar(version =>
            {
                int meses; int.TryParse(TxtMesesRenov.Text, out meses);
                _bo.Renovar(PolizaId, meses, Invoker, version);
                return T("POLIZADETALLE_MSG_RENOVADA", meses);
            });
        }

        protected void BtnCambiarCob_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            Endosar(version =>
            {
                _bo.CambiarCobertura(PolizaId, int.Parse(DdlNuevaCobertura.SelectedValue), Invoker, version);
                return T("POLIZADETALLE_MSG_COB_CAMBIADA");
            });
        }

        protected void BtnAltaVeh_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            Endosar(version =>
            {
                _bo.AltaVehiculoFlota(PolizaId, int.Parse(DdlVehiculoAlta.SelectedValue), Invoker, version);
                return T("POLIZADETALLE_MSG_VEH_AGREGADO");
            });
        }

        protected void BtnDeshacer_Click(object sender, EventArgs e)
        {
            Endosar(version =>
            {
                var deshecho = _bo.DeshacerUltimoEndoso(PolizaId, InvokerSiExiste, version);
                OlvidarInvokerSiVacio();
                return T("POLIZADETALLE_MSG_ENDOSO_DESHECHO", deshecho.Descripcion);
            });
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
