<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Default.aspx.cs" Inherits="CotizadorSeguros.GUI.Default" ClaveTitulo="DASHBOARD_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-1"><%: T("DASHBOARD_TIT") %></h2>
    <p class="lead text-muted"><%: T("DASHBOARD_LBL_BIENVENIDO") %>, <strong><%: Session["NombreUsuario"] %></strong></p>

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

    <div class="row g-3 mb-4 mt-2">
        <% if (UsuarioTienePatente("ABM_CLIENTE")) { %>
            <div class="col-md-4">
                <div class="card tarjeta-modulo h-100">
                    <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("MENU_CLIENTES") %></h3></div>
                    <div class="card-body text-center d-flex flex-column">
                        <p class="flex-grow-1"><%: T("DASHBOARD_LBL_CLIENTES_DESC") %></p>
                        <a href="Clientes.aspx" class="btn btn-primary"><%: T("BTN_ADMINISTRAR") %></a>
                    </div>
                </div>
            </div>
        <% } %>

        <% if (UsuarioTienePatente("COTIZAR")) { %>
            <div class="col-md-4">
                <div class="card tarjeta-modulo h-100">
                    <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("MENU_COTIZACIONES") %></h3></div>
                    <div class="card-body text-center d-flex flex-column">
                        <p class="flex-grow-1"><%: T("DASHBOARD_LBL_COTIZACIONES_DESC") %></p>
                        <div class="d-flex gap-2 justify-content-center">
                            <a href="Cotizar.aspx" class="btn btn-primary"><%: T("COTIZACIONES_BTN_NUEVA") %></a>
                            <a href="Cotizaciones.aspx" class="btn btn-outline-primary"><%: T("DASHBOARD_BTN_VER_COTIZACIONES") %></a>
                        </div>
                    </div>
                </div>
            </div>
        <% } %>

        <% if (UsuarioTienePatente("EMITIR_POLIZA") || UsuarioTienePatente("ENDOSAR_POLIZA")) { %>
            <div class="col-md-4">
                <div class="card tarjeta-modulo h-100">
                    <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("MENU_POLIZAS") %></h3></div>
                    <div class="card-body text-center d-flex flex-column">
                        <p class="flex-grow-1"><%: T("DASHBOARD_LBL_POLIZAS_DESC") %></p>
                        <a href="Polizas.aspx" class="btn btn-primary"><%: T("MENU_POLIZAS") %></a>
                    </div>
                </div>
            </div>
        <% } %>
    </div>

    <h3 class="h5 mt-4 mb-2 text-muted"><%: T("MENU_CATALOGOS") %></h3>
    <div class="row g-3">
        <% if (UsuarioTienePatente("ABM_PRODUCTO")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong><%: T("MENU_PRODUCTOS") %></strong></div>
                    <div class="card-body text-center">
                        <a href="Productos.aspx" class="btn btn-outline-primary btn-sm"><%: T("BTN_ADMINISTRAR") %></a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePatente("ABM_COBERTURA")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong><%: T("MENU_COBERTURAS") %></strong></div>
                    <div class="card-body text-center">
                        <a href="Coberturas.aspx" class="btn btn-outline-primary btn-sm"><%: T("BTN_ADMINISTRAR") %></a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePatente("ABM_FACTOR")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong><%: T("MENU_FACTORES") %></strong></div>
                    <div class="card-body text-center">
                        <a href="FactoresRiesgo.aspx" class="btn btn-outline-primary btn-sm"><%: T("BTN_ADMINISTRAR") %></a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePatente("ABM_DESCUENTO")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong><%: T("MENU_DESCUENTOS") %></strong></div>
                    <div class="card-body text-center">
                        <a href="Descuentos.aspx" class="btn btn-outline-primary btn-sm"><%: T("BTN_ADMINISTRAR") %></a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePatente("ABM_USUARIO")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong><%: T("MENU_USUARIOS") %></strong></div>
                    <div class="card-body text-center">
                        <a href="Usuarios.aspx" class="btn btn-outline-primary btn-sm"><%: T("BTN_ADMINISTRAR") %></a>
                    </div>
                </div>
            </div>
        <% } %>
    </div>
</asp:Content>
