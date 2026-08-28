<%@ Page Title="Bitacora" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Bitacora.aspx.cs" Inherits="CotizadorSeguros.GUI.Bitacora" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Bitacora del sistema</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <div class="card mb-3">
        <div class="card-header"><h5 class="card-title mb-0">Filtros</h5></div>
        <div class="card-body">
            <div class="row g-3">
                <div class="col-md-3">
                    <label class="form-label">Desde</label>
                    <asp:TextBox ID="TxtDesde" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-md-3">
                    <label class="form-label">Hasta (exclusivo)</label>
                    <asp:TextBox ID="TxtHasta" runat="server" CssClass="form-control" TextMode="Date" />
                    <asp:CustomValidator ID="CvalRango" runat="server"
                        OnServerValidate="CvalRango_ServerValidate"
                        ErrorMessage="Rango de fechas inválido" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitFiltro" />
                </div>
                <div class="col-md-2">
                    <label class="form-label">Severidad</label>
                    <asp:DropDownList ID="DdlSeveridad" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="(todas)" />
                        <asp:ListItem Value="Info" />
                        <asp:ListItem Value="Warning" />
                        <asp:ListItem Value="Error" />
                        <asp:ListItem Value="Critical" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-2">
                    <label class="form-label">Tipo evento</label>
                    <asp:DropDownList ID="DdlTipoEvento" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="(todos)" />
                        <asp:ListItem Value="LoginOk" />
                        <asp:ListItem Value="LoginFail" />
                        <asp:ListItem Value="Logout" />
                        <asp:ListItem Value="Alta" />
                        <asp:ListItem Value="Modificacion" />
                        <asp:ListItem Value="Baja" />
                        <asp:ListItem Value="Emision" />
                        <asp:ListItem Value="Endoso" />
                        <asp:ListItem Value="CambioPermiso" />
                        <asp:ListItem Value="Sistema" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-2">
                    <label class="form-label">Modulo</label>
                    <asp:DropDownList ID="DdlModulo" runat="server" CssClass="form-select" />
                </div>
                <div class="col-md-3">
                    <label class="form-label">Usuario (id)</label>
                    <asp:TextBox ID="TxtUsuarioId" runat="server" CssClass="form-control" TextMode="Number" />
                    <asp:RangeValidator ID="RvUsuarioId" runat="server" ControlToValidate="TxtUsuarioId"
                        Type="Integer" MinimumValue="1" MaximumValue="2147483647"
                        ErrorMessage="Id inválido" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitFiltro" />
                </div>
                <div class="col-md-9 d-flex align-items-end gap-2">
                    <asp:Button ID="BtnFiltrar" runat="server" Text="Filtrar" CssClass="btn btn-primary" OnClick="BtnFiltrar_Click" ValidationGroup="BitFiltro" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" CssClass="btn btn-secondary" CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </div>

    <div class="card">
        <div class="card-header d-flex justify-content-between align-items-center">
            <h5 class="card-title mb-0">Eventos</h5>
            <small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small>
        </div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridEventos" runat="server" AutoGenerateColumns="false"
                          CssClass="table table-striped table-hover align-middle mb-0 small"
                          AllowPaging="true" PageSize="50"
                          OnPageIndexChanging="GridEventos_PageIndexChanging"
                          DataKeyNames="Id">
                <Columns>
                    <asp:BoundField DataField="Id" HeaderText="#" />
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm:ss}" />
                    <asp:TemplateField HeaderText="Severidad">
                        <ItemTemplate>
                            <span class='<%# SeveridadCss(Eval("Severidad")) %>'><%# Eval("Severidad") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="TipoEvento" HeaderText="Tipo" />
                    <asp:BoundField DataField="Modulo" HeaderText="Modulo" />
                    <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" />
                    <asp:BoundField DataField="IpAddress" HeaderText="IP" />
                    <asp:BoundField DataField="Descripcion" HeaderText="Descripcion" />
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted">Sin eventos para los filtros aplicados.</div></EmptyDataTemplate>
                <PagerStyle CssClass="bg-light p-2" HorizontalAlign="Center" />
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
