<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Default.aspx.cs" Inherits="CotizadorSeguros.GUI.Default" ClaveTitulo="DASHBOARD_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="dashboard-hero text-center mb-4">
        <h2 class="mb-1"><%: T("DASHBOARD_TIT") %></h2>
        <p class="lead text-muted mb-1"><%: T("DASHBOARD_LBL_BIENVENIDO") %>, <strong><%: Session["NombreUsuario"] %></strong></p>
        <p class="small text-muted mb-0"><%= Icono("reloj", 14) %> <%: DateTime.Now.ToString(FormatoFecha) %></p>
    </div>

    <% if (!string.IsNullOrEmpty(AvisoBackup)) { %>
        <div class="alert <%: AvisoBackupCss %> alert-dismissible fade show" role="status">
            <%: AvisoBackup %>
            <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="<%: T("BTN_CERRAR") %>"></button>
        </div>
    <% } %>

    <% if ((UsuarioTienePatente("VER_BITACORA") || UsuarioTienePatente("WEBMASTER")) && CotizadorSeguros.BO.VerificadorIntegridad.UltimasDiferencias.Count > 0) { %>
        <div class="alert alert-danger" role="alert">
            <h3 class="h5 alert-heading mb-2"><%: T("DASHBOARD_LBL_INTEGRIDAD") %></h3>
            <table class="table table-sm table-borderless align-middle mb-2 small">
                <thead><tr><th style="width: 38%;"><%: T("DASHBOARD_COL_DONDE") %></th><th><%: T("DASHBOARD_COL_QUE_PASO") %></th></tr></thead>
                <tbody>
                <% foreach (var diff in CotizadorSeguros.BO.VerificadorIntegridad.UltimasDiferencias) { %>
                    <tr>
                        <td class="text-nowrap"><strong><%= System.Web.HttpUtility.HtmlEncode(diff.Ubicacion) %></strong></td>
                        <td><%= System.Web.HttpUtility.HtmlEncode(diff.Problema) %></td>
                    </tr>
                <% } %>
                </tbody>
            </table>
            <details class="mb-2 small">
                <summary class="text-muted"><%: T("DASHBOARD_LBL_DETALLE") %></summary>
                <ul class="mb-0 mt-1">
                    <% foreach (var diff in CotizadorSeguros.BO.VerificadorIntegridad.UltimasDiferencias) { %>
                        <li><code><%= System.Web.HttpUtility.HtmlEncode(diff.Descripcion) %></code></li>
                    <% } %>
                </ul>
            </details>
            <form runat="server" id="FormReset" class="d-inline">
                <a href="Bitacora.aspx?modulo=Integridad" class="btn btn-sm btn-outline-danger me-2"><%: T("MENU_BITACORA") %></a>
                <% if (UsuarioTienePatente("WEBMASTER")) { %>
                    <asp:Button ID="BtnRestablecer" runat="server" Text="Aceptar cambios" data-i18n="DASHBOARD_BTN_ACEPTAR"
                        CssClass="btn btn-sm btn-warning"
                        OnClick="BtnRestablecer_Click" />
                <% } %>
            </form>
        </div>
    <% } %>


    <%-- ---------- Indicadores ---------- --%>
    <% if (Indicadores.Count > 0) { %>
    <div class="row g-3 justify-content-center mb-4">
        <% foreach (var kpi in Indicadores) { %>
            <div class="col-6 col-md-4 col-lg">
                <a href="<%: kpi.Url %>" class="card kpi h-100 text-center text-decoration-none">
                    <div class="card-body">
                        <div class="icono-circulo mx-auto mb-2"><%= Icono(kpi.Icono) %></div>
                        <div class="kpi-valor"><%: kpi.Valor %></div>
                        <div class="kpi-titulo"><%: kpi.Titulo %></div>
                    </div>
                </a>
            </div>
        <% } %>
    </div>
    <% } %>

    <%-- ---------- Modulos principales ---------- --%>
    <div class="row g-3 justify-content-center mb-4">
        <% if (UsuarioTienePatente("ABM_CLIENTE")) { %>
            <div class="col-md-6 col-lg-4">
                <div class="card tarjeta-modulo h-100 text-center">
                    <div class="card-body d-flex flex-column align-items-center">
                        <div class="icono-circulo mb-3"><%= Icono("clientes") %></div>
                        <h3 class="h5 card-title"><%: T("MENU_CLIENTES") %></h3>
                        <p class="text-muted flex-grow-1"><%: T("DASHBOARD_LBL_CLIENTES_DESC") %></p>
                        <a href="Clientes.aspx" class="btn btn-primary"><%: T("BTN_ADMINISTRAR") %></a>
                    </div>
                </div>
            </div>
        <% } %>

        <% if (UsuarioTienePatente("COTIZAR")) { %>
            <div class="col-md-6 col-lg-4">
                <div class="card tarjeta-modulo h-100 text-center">
                    <div class="card-body d-flex flex-column align-items-center">
                        <div class="icono-circulo mb-3"><%= Icono("cotizaciones") %></div>
                        <h3 class="h5 card-title"><%: T("MENU_COTIZACIONES") %></h3>
                        <p class="text-muted flex-grow-1"><%: T("DASHBOARD_LBL_COTIZACIONES_DESC") %></p>
                        <div class="d-flex flex-wrap gap-2 justify-content-center">
                            <a href="Cotizar.aspx" class="btn btn-primary"><%: T("COTIZACIONES_BTN_NUEVA") %></a>
                            <a href="Cotizaciones.aspx" class="btn btn-outline-primary"><%: T("DASHBOARD_BTN_VER_COTIZACIONES") %></a>
                        </div>
                    </div>
                </div>
            </div>
        <% } %>

        <% if (UsuarioTienePatente("EMITIR_POLIZA") || UsuarioTienePatente("ENDOSAR_POLIZA")) { %>
            <div class="col-md-6 col-lg-4">
                <div class="card tarjeta-modulo h-100 text-center">
                    <div class="card-body d-flex flex-column align-items-center">
                        <div class="icono-circulo mb-3"><%= Icono("polizas") %></div>
                        <h3 class="h5 card-title"><%: T("MENU_POLIZAS") %></h3>
                        <p class="text-muted flex-grow-1"><%: T("DASHBOARD_LBL_POLIZAS_DESC") %></p>
                        <a href="Polizas.aspx" class="btn btn-primary"><%: T("MENU_POLIZAS") %></a>
                    </div>
                </div>
            </div>
        <% } %>
    </div>

    <%-- ---------- Graficos ---------- --%>
    <% if (SvgPorMes.Length > 0 || SvgPorZona.Length > 0) { %>
    <div class="row g-3 justify-content-center align-items-start mb-4">
        <% if (SvgPorMes.Length > 0) { %>
        <div class="<%= SvgPorZona.Length > 0 ? "col-lg-7" : "col-lg-8" %>">
            <div class="card">
                <div class="card-body">
                    <h3 id="tituloGraficoMes" class="h6 fw-semibold mb-0 text-center"><%: T(MuestraCotizaciones && MuestraPolizas ? "DASHBOARD_GRAF_MES" : MuestraCotizaciones ? "DASHBOARD_GRAF_MES_COT" : "DASHBOARD_GRAF_MES_POL") %></h3>
                    <p class="small text-muted text-center mb-2"><%: T("DASHBOARD_GRAF_MES_SUB", 6) %></p>
                    <%= SvgPorMes %>
                    <details class="grafico-datos">
                        <summary><%: T("DASHBOARD_VER_DATOS") %></summary>
                        <table class="table table-sm mb-0 mt-2">
                            <thead><tr><th scope="col"><%: T("DASHBOARD_COL_MES") %></th>
                                <% if (MuestraCotizaciones) { %><th scope="col" class="text-end"><%: T("MENU_COTIZACIONES") %></th><% } %>
                                <% if (MuestraPolizas) { %><th scope="col" class="text-end"><%: T("DASHBOARD_LBL_POLIZAS_EMITIDAS") %></th><% } %></tr></thead>
                            <tbody>
                            <% foreach (var f in PorMes) { %>
                                <tr><td><%: f.Mes %></td>
                                    <% if (MuestraCotizaciones) { %><td class="text-end"><%: f.Cotizaciones %></td><% } %>
                                    <% if (MuestraPolizas) { %><td class="text-end"><%: f.Polizas %></td><% } %></tr>
                            <% } %>
                            </tbody>
                        </table>
                    </details>
                </div>
            </div>
        </div>
        <% } %>
        <% if (SvgPorZona.Length > 0) { %>
        <div class="<%= SvgPorMes.Length > 0 ? "col-lg-5" : "col-lg-8" %>">
            <div class="card">
                <div class="card-body">
                    <h3 id="tituloGraficoZona" class="h6 fw-semibold mb-0 text-center"><%: T("DASHBOARD_GRAF_ZONA") %></h3>
                    <p class="small text-muted text-center mb-2"><%: T("DASHBOARD_GRAF_ZONA_SUB") %></p>
                    <%= SvgPorZona %>
                    <details class="grafico-datos">
                        <summary><%: T("DASHBOARD_VER_DATOS") %></summary>
                        <table class="table table-sm mb-0 mt-2">
                            <thead><tr><th scope="col"><%: T("CLIENTES_LBL_ZONA") %></th><th scope="col" class="text-end"><%: T("MENU_CLIENTES") %></th></tr></thead>
                            <tbody>
                            <% foreach (var z in PorZona) { %>
                                <tr><td><%: z.Zona %></td><td class="text-end"><%: z.Clientes %></td></tr>
                            <% } %>
                            </tbody>
                        </table>
                    </details>
                </div>
            </div>
        </div>
        <% } %>
    </div>
    <% } %>

    <div class="row g-4 justify-content-center">
        <%-- ---------- Accesos rapidos ---------- --%>
        <% var accesos = Accesos(); if (accesos.Count > 0) { %>
        <div class="<%= Actividad.Count > 0 ? "col-lg-6" : "col-lg-10" %>">
            <h3 class="h6 text-uppercase text-muted fw-semibold text-center mb-3"><%: T("DASHBOARD_LBL_ACCESOS") %></h3>
            <div class="row g-2 justify-content-center">
                <% foreach (var a in accesos) { %>
                    <div class="col-6 col-sm-4 <%= Actividad.Count > 0 ? "" : "col-lg-3" %>">
                        <a href="<%: a.Url %>" class="card acceso-rapido h-100 text-center text-decoration-none">
                            <div class="card-body py-3">
                                <div class="mb-1"><%= Icono(a.Icono, 22) %></div>
                                <div class="small fw-semibold"><%: a.Titulo %></div>
                            </div>
                        </a>
                    </div>
                <% } %>
            </div>
        </div>
        <% } %>

        <%-- ---------- Actividad reciente ---------- --%>
        <% if (Actividad.Count > 0) { %>
        <div class="col-lg-6">
            <h3 class="h6 text-uppercase text-muted fw-semibold text-center mb-3"><%: T("DASHBOARD_LBL_ACTIVIDAD") %></h3>
            <div class="card">
                <ul class="list-group list-group-flush small">
                    <% foreach (var ev in Actividad) { %>
                        <li class="list-group-item d-flex justify-content-between align-items-center gap-2">
                            <span class="text-truncate">
                                <strong><%: TEnum(ev.TipoEvento) %></strong>
                                <span class="text-muted">· <%: TModulo(ev.Modulo) %><%: string.IsNullOrEmpty(ev.NombreUsuario) ? "" : " · " + ev.NombreUsuario %></span>
                            </span>
                            <span class="text-muted text-nowrap"><%: ev.Fecha.ToString(FormatoFechaHora) %></span>
                        </li>
                    <% } %>
                </ul>
                <div class="card-footer text-center bg-white">
                    <a href="Bitacora.aspx" class="small"><%: T("DASHBOARD_BTN_VER_BITACORA") %></a>
                </div>
            </div>
        </div>
        <% } %>
    </div>
</asp:Content>
