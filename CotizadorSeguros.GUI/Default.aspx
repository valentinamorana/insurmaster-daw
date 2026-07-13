<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Default.aspx.cs" Inherits="CotizadorSeguros.GUI.Default" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-1">Dashboard</h2>
    <p class="lead text-muted">Bienvenido, <strong><%= Session["NombreUsuario"] %></strong></p>

    <% if ((UsuarioTienePermiso("VER_BITACORA") || UsuarioTienePermiso("WEBMASTER")) && CotizadorSeguros.BO.VerificadorIntegridad.UltimasDiferencias.Count > 0) { %>
        <div class="alert alert-danger" role="alert">
            <h5 class="alert-heading mb-2">Integridad comprometida</h5>
            <table class="table table-sm table-borderless align-middle mb-2 small">
                <thead><tr><th style="width: 38%;">Dónde</th><th>Qué pasó</th></tr></thead>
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
                <summary class="text-muted">Detalle técnico</summary>
                <ul class="mb-0 mt-1">
                    <% foreach (var diff in CotizadorSeguros.BO.VerificadorIntegridad.UltimasDiferencias) { %>
                        <li><code><%= System.Web.HttpUtility.HtmlEncode(diff.Descripcion) %></code></li>
                    <% } %>
                </ul>
            </details>
            <form runat="server" id="FormReset" class="d-inline">
                <a href="Bitacora.aspx?modulo=Integridad" class="btn btn-sm btn-outline-danger me-2">Bitacora</a>
                <% if (UsuarioTienePermiso("WEBMASTER")) { %>
                    <asp:Button ID="BtnRestablecer" runat="server" Text="Aceptar cambios"
                        CssClass="btn btn-sm btn-warning"
                        OnClientClick="return confirm('Aceptar los datos actuales como correctos?');"
                        OnClick="BtnRestablecer_Click" />
                <% } %>
            </form>
        </div>
    <% } %>

    <div class="row g-3 mb-4 mt-2">
        <% if (UsuarioTienePermiso("ABM_CLIENTE")) { %>
            <div class="col-md-4">
                <div class="card border-info h-100">
                    <div class="card-header bg-info text-white"><h5 class="card-title mb-0">Clientes</h5></div>
                    <div class="card-body text-center d-flex flex-column">
                        <p class="flex-grow-1">ABM y consulta de clientes</p>
                        <a href="Clientes.aspx" class="btn btn-info text-white">Administrar</a>
                    </div>
                </div>
            </div>
        <% } %>

        <% if (UsuarioTienePermiso("COTIZAR")) { %>
            <div class="col-md-4">
                <div class="card border-success h-100">
                    <div class="card-header bg-success text-white"><h5 class="card-title mb-0">Cotizar</h5></div>
                    <div class="card-body text-center d-flex flex-column">
                        <p class="flex-grow-1">Generar nueva cotización (individual o flota)</p>
                        <a href="Cotizar.aspx" class="btn btn-success">Cotizar</a>
                    </div>
                </div>
            </div>
        <% } %>

        <% if (UsuarioTienePermiso("EMITIR_POLIZA") || UsuarioTienePermiso("ENDOSAR_POLIZA")) { %>
            <div class="col-md-4">
                <div class="card border-warning h-100">
                    <div class="card-header bg-warning"><h5 class="card-title mb-0">Pólizas</h5></div>
                    <div class="card-body text-center d-flex flex-column">
                        <p class="flex-grow-1">Emitir, endosar y consultar pólizas</p>
                        <a href="Polizas.aspx" class="btn btn-warning">Pólizas</a>
                    </div>
                </div>
            </div>
        <% } %>
    </div>

    <h5 class="mt-4 mb-2 text-muted">Catálogos</h5>
    <div class="row g-3">
        <% if (UsuarioTienePermiso("ABM_PRODUCTO")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong>Productos</strong></div>
                    <div class="card-body text-center">
                        <a href="Productos.aspx" class="btn btn-secondary btn-sm">Administrar</a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePermiso("ABM_COBERTURA")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong>Tipos de Cobertura</strong></div>
                    <div class="card-body text-center">
                        <a href="Coberturas.aspx" class="btn btn-secondary btn-sm">Administrar</a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePermiso("ABM_FACTOR")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong>Factores de Riesgo</strong></div>
                    <div class="card-body text-center">
                        <a href="FactoresRiesgo.aspx" class="btn btn-secondary btn-sm">Administrar</a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePermiso("ABM_DESCUENTO")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong>Descuentos</strong></div>
                    <div class="card-body text-center">
                        <a href="Descuentos.aspx" class="btn btn-secondary btn-sm">Administrar</a>
                    </div>
                </div>
            </div>
        <% } %>
        <% if (UsuarioTienePermiso("ABM_USUARIO")) { %>
            <div class="col-md-3">
                <div class="card h-100">
                    <div class="card-header"><strong>Usuarios</strong></div>
                    <div class="card-body text-center">
                        <a href="Usuarios.aspx" class="btn btn-secondary btn-sm">Administrar</a>
                    </div>
                </div>
            </div>
        <% } %>
    </div>
</asp:Content>
