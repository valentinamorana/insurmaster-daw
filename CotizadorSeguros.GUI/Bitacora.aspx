<%@ Page Title="Bitacora" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Bitacora.aspx.cs" Inherits="CotizadorSeguros.GUI.Bitacora" ClaveTitulo="BITACORA_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3"><%: T("BITACORA_TIT") %></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <div class="card mb-3">
        <div class="card-header"><h5 class="card-title mb-0"><%: T("BITACORA_LBL_FILTROS") %></h5></div>
        <div class="card-body">
            <div class="row g-3">
                <div class="col-md-3">
                    <label class="form-label"><%: T("BITACORA_LBL_DESDE") %></label>
                    <asp:TextBox ID="TxtDesde" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-md-3">
                    <label class="form-label"><%: T("BITACORA_LBL_HASTA") %></label>
                    <asp:TextBox ID="TxtHasta" runat="server" CssClass="form-control" TextMode="Date" />
                    <asp:CustomValidator ID="CvalRango" runat="server"
                        OnServerValidate="CvalRango_ServerValidate"
                        ErrorMessage="Rango de fechas inválido" data-i18n="BITACORA_VAL_RANGO" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitFiltro" />
                </div>
                <div class="col-md-2">
                    <label class="form-label"><%: T("BITACORA_LBL_SEVERIDAD") %></label>
                    <asp:DropDownList ID="DdlSeveridad" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="(todas)" data-i18n="BITACORA_LBL_TODAS" />
                        <asp:ListItem Value="Info" />
                        <asp:ListItem Value="Warning" />
                        <asp:ListItem Value="Error" />
                        <asp:ListItem Value="Critical" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-2">
                    <label class="form-label"><%: T("BITACORA_LBL_TIPO_EVENTO") %></label>
                    <asp:DropDownList ID="DdlTipoEvento" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="(todos)" data-i18n="BITACORA_LBL_TODOS" />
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
                    <label class="form-label"><%: T("BITACORA_LBL_MODULO") %></label>
                    <asp:DropDownList ID="DdlModulo" runat="server" CssClass="form-select" />
                </div>
                <div class="col-md-3">
                    <label class="form-label"><%: T("BITACORA_LBL_USUARIO_ID") %></label>
                    <asp:TextBox ID="TxtUsuarioId" runat="server" CssClass="form-control" TextMode="Number" />
                    <asp:RangeValidator ID="RvUsuarioId" runat="server" ControlToValidate="TxtUsuarioId"
                        Type="Integer" MinimumValue="1" MaximumValue="2147483647"
                        ErrorMessage="Id inválido" data-i18n="BITACORA_VAL_USUARIO_ID" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitFiltro" />
                </div>
                <div class="col-md-9 d-flex align-items-end gap-2">
                    <asp:Button ID="BtnFiltrar" runat="server" Text="Filtrar" data-i18n="BITACORA_BTN_FILTRAR" CssClass="btn btn-primary" OnClick="BtnFiltrar_Click" ValidationGroup="BitFiltro" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-secondary" CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </div>

    <div class="card">
        <div class="card-header d-flex justify-content-between align-items-center">
            <h5 class="card-title mb-0"><%: T("BITACORA_LBL_EVENTOS") %></h5>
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
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:dd/MM/yyyy HH:mm:ss}" />
                    <asp:TemplateField HeaderText="Severidad" AccessibleHeaderText="BITACORA_LBL_SEVERIDAD">
                        <ItemTemplate>
                            <span class='<%# SeveridadCss(Eval("Severidad")) %>'><%# Eval("Severidad") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="TipoEvento" HeaderText="Tipo" AccessibleHeaderText="BITACORA_COL_TIPO" />
                    <asp:BoundField DataField="Modulo" HeaderText="Modulo" AccessibleHeaderText="BITACORA_LBL_MODULO" />
                    <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" AccessibleHeaderText="BITACORA_COL_USUARIO" />
                    <asp:BoundField DataField="IpAddress" HeaderText="IP" AccessibleHeaderText="BITACORA_COL_IP" />
                    <asp:BoundField DataField="Descripcion" HeaderText="Descripcion" AccessibleHeaderText="COL_DESCRIPCION" />
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><%# T("BITACORA_VACIO") %></div></EmptyDataTemplate>
                <PagerStyle CssClass="bg-light p-2" HorizontalAlign="Center" />
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
