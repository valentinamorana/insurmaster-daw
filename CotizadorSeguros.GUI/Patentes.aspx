<%@ Page Title="Patentes" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Patentes.aspx.cs" Inherits="CotizadorSeguros.GUI.Patentes" ClaveTitulo="PATENTES_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><%: T("PATENTES_TIT") %></h2>
            <small class="text-muted"><%: T("PATENTES_SUB") %></small>
        </div>
        <asp:Button ID="BtnNueva" runat="server" Text="Nueva patente" data-i18n="PATENTES_BTN_NUEVA" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNueva_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-5">
                    <label class="form-label small mb-1" for="<%= TxtBuscar.ClientID %>"><%: T("LBL_BUSCAR") %></label>
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Código o nombre" data-i18n-placeholder="PATENTES_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= DdlFiltroOrigen.ClientID %>"><%: T("PATENTES_COL_ORIGEN") %></label>
                    <asp:DropDownList ID="DdlFiltroOrigen" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="S" Text="Sistema" data-i18n="PATENTES_LBL_SISTEMA" />
                        <asp:ListItem Value="P" Text="Propia" data-i18n="PATENTES_LBL_PROPIA" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-4 d-flex gap-2">
                    <asp:Button ID="BtnBuscar" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-sm btn-outline-primary"
                        CausesValidation="false" OnClick="BtnBuscar_Click" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                AllowPaging="true" PageSize="10" OnPageIndexChanging="Grid_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:TemplateField HeaderText="Codigo" AccessibleHeaderText="COL_CODIGO">
                        <ItemTemplate><code><%#: Eval("Codigo") %></code></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE">
                        <ItemTemplate><%#: TComponente((CotizadorSeguros.Entity.Componente)Container.DataItem) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Origen" AccessibleHeaderText="PATENTES_COL_ORIGEN">
                        <ItemTemplate>
                            <span class='<%# (bool)Eval("EsSistema") ? "badge bg-secondary" : "badge bg-light text-dark border" %>'>
                                <%#: (bool)Eval("EsSistema") ? T("PATENTES_LBL_SISTEMA") : T("PATENTES_LBL_PROPIA") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Baja" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                Visible='<%# !(bool)Eval("EsSistema") %>'
                                OnClientClick='<%# ConfirmarBaja(Eval("Codigo")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><%# T("PATENTES_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalPatente" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloModal" runat="server" data-i18n="PATENTES_TIT_NUEVA">Nueva patente</h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="mb-3">
                        <label class="form-label" for="<%= TxtCodigo.ClientID %>"><%: T("COL_CODIGO") %></label>
                        <asp:TextBox ID="TxtCodigo" runat="server" CssClass="form-control text-uppercase" placeholder="ABM_REPORTE" />
                        <asp:Label ID="LblCodigoFijo" runat="server" Visible="false" CssClass="form-text" data-i18n="PATENTES_LBL_CODIGO_FIJO">
                            El código de una patente del sistema no se puede cambiar.</asp:Label>
                        <asp:RequiredFieldValidator ID="RfvCodigo" runat="server" ControlToValidate="TxtCodigo"
                            ErrorMessage="Ingresá un código" data-i18n="PATENTES_VAL_CODIGO" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="PatenteForm" />
                        <asp:RegularExpressionValidator ID="RevCodigo" runat="server" ControlToValidate="TxtCodigo"
                            ValidationExpression="^[A-Z][A-Z0-9_]{2,49}$"
                            ErrorMessage="Empieza con letra. Sólo mayúsculas, números y guión bajo." data-i18n="PATENTES_VAL_CODIGO_FORMATO"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="PatenteForm" />
                    </div>

                    <div class="mb-0">
                        <label class="form-label" for="<%= TxtNombre.ClientID %>"><%: T("COL_NOMBRE") %></label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" placeholder="Reporte mensual" data-i18n-placeholder="PATENTES_PH_NOMBRE" />
                        <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                            ErrorMessage="Ingresá un nombre" data-i18n="PATENTES_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="PatenteForm" />
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear patente" data-i18n="PATENTES_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="PatenteForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
