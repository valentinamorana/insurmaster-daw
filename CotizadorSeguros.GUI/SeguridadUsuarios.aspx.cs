using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Pantalla de seguridad del webmaster: bloqueo y desbloqueo manual de cuentas
    // (RF-01). Exige BLOQUEAR_USUARIO; la BO vuelve a controlarla en cada operacion.
    public partial class SeguridadUsuarios : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_Usuario.PatenteBloquearUsuario };

        private const string ModalBloquear = "modalBloquear";
        private const string ModalReiniciarDf = "modalReiniciarDf";

        private readonly BO_Usuario _boUsuario = new BO_Usuario();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) CargarUsuarios();
        }

        protected override void OnPreRender(EventArgs e)
        {
            MarcarPestanaActiva();
            base.OnPreRender(e);
        }

        // ---- Pestanas ----

        protected void Tab_Click(object sender, EventArgs e)
        {
            Vistas.ActiveViewIndex = int.Parse(((LinkButton)sender).CommandArgument);
            CargarVistaActiva();
        }

        private void CargarVistaActiva()
        {
            if (Vistas.ActiveViewIndex == 0) CargarUsuarios();
            else if (Vistas.ActiveViewIndex == 1) { PrepararFiltrosIntentos(); CargarIntentos(); }
            else if (Vistas.ActiveViewIndex == 2) CargarIps();
            else if (Vistas.ActiveViewIndex == 3) CargarSesiones();
        }

        private void MarcarPestanaActiva()
        {
            foreach (var tab in new[] { TabUsuarios, TabIntentos, TabIps, TabSesiones })
                tab.CssClass = "nav-link" + (tab.CommandArgument == Vistas.ActiveViewIndex.ToString() ? " active" : "");
        }

        // ---- Usuarios (RF-01) ----

        private void CargarUsuarios()
        {
            try
            {
                var lista = Ordenar(GridUsuarios, _boUsuario.ListarParaSeguridad(), OrdenUsuarios);
                _conDobleFactor = _boDobleFactor.UsuariosConDobleFactor();
                GridUsuarios.DataSource = lista;
                GridUsuarios.DataBind();
                LitTotalUsuarios.Text = HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private static readonly Dictionary<string, Func<Usuario, object>> OrdenUsuarios =
            new Dictionary<string, Func<Usuario, object>>
            {
                ["Usuario"] = u => u.NombreUsuario,
                ["Estado"] = u => u.Bloqueado,
                ["Intentos"] = u => u.IntentosFallidos,
                ["UltimoAcceso"] = u => u.UltimoAcceso
            };

        protected void GridUsuarios_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridUsuarios.PageIndex = e.NewPageIndex;
            CargarUsuarios();
        }

        protected void GridUsuarios_Sorting(object sender, GridViewSortEventArgs e)
        {
            AlternarOrden(GridUsuarios, e.SortExpression);
            CargarUsuarios();
        }

        protected bool EsPropio(object id) => id is int valor && valor == SesionSeguridad.IdUsuario;

        // Familias del usuario (el "rol"), en el idioma actual.
        protected string Roles(object item)
        {
            var u = item as Usuario;
            if (u == null) return "";
            var familias = u.Componentes.Where(c => c.EsFamilia).Select(TComponente).ToList();
            return familias.Count == 0 ? T("USUARIOS_LBL_SIN_ASIGNAR") : string.Join(", ", familias);
        }

        protected string EstadoTexto(object item)
        {
            var u = (Usuario)item;
            var clave = !u.Bloqueado ? "LBL_ACTIVO" : u.BloqueoManual ? "SEGUSR_LBL_BLOQUEO_MANUAL" : "SEGUSR_LBL_BLOQUEO_INTENTOS";
            return HttpUtility.HtmlEncode(T(clave));
        }

        protected static string EstadoIntento(object exitoso) => EstadoVisual.CssIntentoLogin(Convert.ToBoolean(exitoso));

        protected string CssBloqueoIp(object item) => EstadoVisual.CssBloqueoIp(Vigente(item));

        protected string EstadoCss(object item)
        {
            var u = (Usuario)item;
            return EstadoVisual.CssUsuario(u.Bloqueado, u.BloqueoManual);
        }

        protected void GridUsuarios_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page" || e.CommandName == "Sort") return;
            var id = LeerId(e.CommandArgument?.ToString());
            try
            {
                if (e.CommandName == "Bloquear")
                {
                    var u = _boUsuario.ObtenerPorId(id);
                    if (u == null) return;
                    HfUsuarioBloquear.Value = u.Id.ToString();
                    TxtMotivo.Text = "";
                    Etiquetar(tituloBloquear, "SEGUSR_TIT_BLOQUEAR", u.NombreUsuario);
                    AbrirModal(ModalBloquear);
                    return;
                }
                if (e.CommandName == "ReiniciarDobleFactor")
                {
                    var u = _boUsuario.ObtenerPorId(id);
                    if (u == null) return;
                    HfUsuarioDobleFactor.Value = u.Id.ToString();
                    TxtMotivoDf.Text = "";
                    Etiquetar(tituloReiniciarDf, "SEGUSR_TIT_REINICIAR_DF_DE", u.NombreUsuario);
                    AbrirModal(ModalReiniciarDf);
                    return;
                }
                if (e.CommandName == "Desbloquear")
                {
                    _boUsuario.DesbloquearManual(id);
                    Mensaje(T("SEGUSR_MSG_DESBLOQUEADO"), "alert-success");
                }
                CargarUsuarios();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnConfirmarBloqueo_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(ModalBloquear, limpiarValidacion: false); return; }
            try
            {
                _boUsuario.BloquearManual(LeerId(HfUsuarioBloquear.Value), TxtMotivo.Text);
                HfUsuarioBloquear.Value = "0";
                TxtMotivo.Text = "";
                Mensaje(T("SEGUSR_MSG_BLOQUEADO"), "alert-success");
                CargarUsuarios();
            }
            catch (Exception ex)
            {
                PanelErrorBloquear.Visible = true;
                PanelErrorBloquear.Controls.Clear();
                PanelErrorBloquear.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(MensajeError(ex))));
                AbrirModal(ModalBloquear);
            }
        }

        // ---- Doble factor (M-02) ----

        private readonly BO_DobleFactor _boDobleFactor = new BO_DobleFactor();
        private HashSet<int> _conDobleFactor = new HashSet<int>();

        protected bool TieneDobleFactor(object id) => id is int valor && _conDobleFactor.Contains(valor);

        protected string DobleFactorTexto(object item)
        {
            var u = (Usuario)item;
            if (_conDobleFactor.Contains(u.Id)) return T("SEGUSR_LBL_DF_ACTIVO");
            return BO_DobleFactor.Requiere(u) ? T("SEGUSR_LBL_DF_PENDIENTE") : T("SEGUSR_LBL_DF_NO_REQUIERE");
        }

        protected void BtnConfirmarReiniciarDf_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(ModalReiniciarDf, limpiarValidacion: false); return; }
            try
            {
                _boDobleFactor.Reiniciar(LeerId(HfUsuarioDobleFactor.Value), TxtMotivoDf.Text);
                HfUsuarioDobleFactor.Value = "0";
                TxtMotivoDf.Text = "";
                Mensaje(T("SEGUSR_MSG_DF_REINICIADO"), "alert-success");
                CargarUsuarios();
            }
            catch (Exception ex)
            {
                PanelErrorReiniciarDf.Visible = true;
                PanelErrorReiniciarDf.Controls.Clear();
                PanelErrorReiniciarDf.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(MensajeError(ex))));
                AbrirModal(ModalReiniciarDf);
            }
        }

        // ---- Intentos de login (RF-02) ----

        private readonly BO_IntentoLogin _boIntentos = new BO_IntentoLogin();

        // Los combos se llenan una vez (al entrar a la pestana); despues los mantiene el ViewState.
        private void PrepararFiltrosIntentos()
        {
            if (DdlIntUsuario.Items.Count > 0) return;
            DdlIntUsuario.Items.Add(new ListItem(T("LBL_TODOS"), ""));
            try
            {
                foreach (var u in _boUsuario.ListarParaSeguridad().OrderBy(x => x.NombreUsuario, StringComparer.OrdinalIgnoreCase))
                    DdlIntUsuario.Items.Add(new ListItem(u.NombreUsuario, u.Id.ToString()));
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }

            DdlIntMotivo.Items.Add(new ListItem(T("LBL_TODOS"), ""));
            foreach (MotivoIntentoLogin m in Enum.GetValues(typeof(MotivoIntentoLogin)))
                DdlIntMotivo.Items.Add(new ListItem(TEnum(m), m.ToString()));

            // Por defecto, los ultimos 7 dias.
            TxtIntDesde.Text = Formato.TextoFecha(DateTime.Today.AddDays(-6));
            TxtIntHasta.Text = Formato.TextoFecha(DateTime.Today);
        }

        private FiltroIntentoLogin FiltroIntentos()
        {
            var f = new FiltroIntentoLogin
            {
                Pagina = GridIntentos.PageIndex + 1,
                TamanioPagina = GridIntentos.PageSize
            };
            if (int.TryParse(DdlIntUsuario.SelectedValue, out var uid)) f.UsuarioId = uid;
            if (DdlIntResultado.SelectedValue == "1") f.Exitoso = true;
            else if (DdlIntResultado.SelectedValue == "0") f.Exitoso = false;
            if (Enum.TryParse(DdlIntMotivo.SelectedValue, out MotivoIntentoLogin motivo)
                && Enum.IsDefined(typeof(MotivoIntentoLogin), motivo)) f.Motivo = motivo;
            if (TryFecha(TxtIntDesde.Text, out var desde)) f.Desde = desde.Date;
            // "Hasta" es el dia completo.
            if (TryFecha(TxtIntHasta.Text, out var hasta)) f.Hasta = hasta.Date.AddDays(1);
            return f;
        }

        private void CargarIntentos()
        {
            try
            {
                var filtro = FiltroIntentos();
                var res = _boIntentos.Listar(filtro);
                GridIntentos.VirtualItemCount = res.Total;
                GridIntentos.DataSource = res.Intentos;
                GridIntentos.DataBind();
                GridTotales.DataSource = _boIntentos.TotalesPorUsuario(filtro);
                GridTotales.DataBind();
                LitTotalIntentos.Text = HttpUtility.HtmlEncode(T("LBL_RESULTADOS", res.Total));
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void CvalIntRango_ServerValidate(object source, ServerValidateEventArgs args)
        {
            bool okDesde = TryFecha(TxtIntDesde.Text, out var desde);
            bool okHasta = TryFecha(TxtIntHasta.Text, out var hasta);
            args.IsValid = (okDesde || string.IsNullOrWhiteSpace(TxtIntDesde.Text))
                        && (okHasta || string.IsNullOrWhiteSpace(TxtIntHasta.Text))
                        && (!(okDesde && okHasta) || desde <= hasta);
        }

        protected void BtnFiltrarIntentos_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            GridIntentos.PageIndex = 0;
            CargarIntentos();
        }

        protected void BtnLimpiarIntentos_Click(object sender, EventArgs e)
        {
            DdlIntUsuario.SelectedIndex = 0;
            DdlIntResultado.SelectedIndex = 0;
            DdlIntMotivo.SelectedIndex = 0;
            TxtIntDesde.Text = Formato.TextoFecha(DateTime.Today.AddDays(-6));
            TxtIntHasta.Text = Formato.TextoFecha(DateTime.Today);
            GridIntentos.PageIndex = 0;
            CargarIntentos();
        }

        protected void GridIntentos_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridIntentos.PageIndex = e.NewPageIndex;
            CargarIntentos();
        }

        protected void BtnPdfIntentos_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                var bytes = _boIntentos.ExportarPdf(FiltroIntentos());
                Response.Clear();
                Response.ContentType = "application/pdf";
                Response.AddHeader("Content-Disposition", $"attachment;filename=intentos_login_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
                Response.BinaryWrite(bytes);
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected string MotivoIntento(object item) =>
            item is IntentoLogin it ? BO.Documentos.GeneradorPdfIntentos.MotivoTexto(SujetoIdioma.Actual, it) : "";

        protected string NombreTotal(object item)
        {
            var t = item as TotalIntentosUsuario;
            if (t == null) return "";
            return t.UsuarioId.HasValue ? t.Usuario : T("SEGUSR_LBL_NO_USUARIO", t.Usuario);
        }

        // ---- IP bloqueadas (RF-03) ----

        private void CargarIps()
        {
            var lista = DetectorActividadSospechosa.ListarBloqueos();
            GridIps.DataSource = lista;
            GridIps.DataBind();
            LitTotalIps.Text = HttpUtility.HtmlEncode(T("SEGUSR_TOTAL_IPS", lista.Count(Vigente)));
        }

        protected void GridIps_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Levantar") return;
            try
            {
                DetectorActividadSospechosa.LevantarBloqueo(LeerId(e.CommandArgument?.ToString()));
                Mensaje(T("SEGUSR_MSG_IP_LEVANTADA"), "alert-success");
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            CargarIps();
        }

        protected static bool Vigente(object item)
        {
            var b = item as BloqueoIp;
            return b != null && b.VigenteEn(DateTime.Now);
        }

        protected string EstadoIp(object item)
        {
            var b = item as BloqueoIp;
            if (b == null) return "";
            if (Vigente(b)) return T("SEGUSR_LBL_IP_VIGENTE");
            return b.LevantadoPor.HasValue ? T("SEGUSR_LBL_IP_LEVANTADA", b.NombreLevantadoPor) : T("SEGUSR_LBL_IP_VENCIDA");
        }

        // ---- Sesiones activas (M-06) ----

        private readonly BO_SesionActiva _boSesiones = new BO_SesionActiva();

        private void CargarSesiones()
        {
            try
            {
                var lista = _boSesiones.ListarAbiertas();
                GridSesiones.DataSource = lista;
                GridSesiones.DataBind();
                LitTotalSesiones.Text = HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void GridSesiones_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridSesiones.PageIndex = e.NewPageIndex;
            CargarSesiones();
        }

        protected void GridSesiones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Page") return;
            try
            {
                var id = LeerId(e.CommandArgument?.ToString());
                if (e.CommandName == "CerrarSesion")
                {
                    _boSesiones.CerrarForzado(id);
                    Mensaje(T("SESIONES_MSG_CERRADA"), "alert-success");
                }
                else if (e.CommandName == "CerrarTodas")
                    Mensaje(T("SESIONES_MSG_CERRADAS", _boSesiones.CerrarTodasDeUsuario(id)), "alert-success");
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            CargarSesiones();
        }

        protected static bool EsSesionActual(object id) => id is int valor && valor == SesionSeguridad.IdSesionActiva;

        protected static string Navegador(object agente) => BO_SesionActiva.DescribirNavegador(agente as string);

        // ---- Mensajes ----

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
