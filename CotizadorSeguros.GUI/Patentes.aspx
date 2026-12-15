<%@ Page Title="Patentes" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Patentes.aspx.cs" Inherits="CotizadorSeguros.GUI.Patentes" ClaveTitulo="PATENTES_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><asp:Label runat="server" Text="Patentes" data-i18n="PATENTES_TIT" /></h2>
            <small class="text-muted"><asp:Label runat="server" Text="Permisos que define el sistema, uno por funcionalidad. Se reparten armando familias en la pantalla Familias." data-i18n="PATENTES_SUB_FIJAS" /></small>
        </div>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-5">
                    <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small mb-1" Text="Buscar" data-i18n="LBL_BUSCAR" />
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Código o nombre" data-i18n-placeholder="PATENTES_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="DdlFiltroOrigen" CssClass="form-label small mb-1" Text="Origen" data-i18n="PATENTES_COL_ORIGEN" />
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
                        <ItemTemplate><code><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Codigo") %>' /></code></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TComponente((CotizadorSeguros.Entity.Componente)Container.DataItem) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Asignada a" AccessibleHeaderText="PATENTES_COL_ASIGNADA">
                        <ItemTemplate><small><asp:Literal runat="server" Mode="Encode" Text='<%# DescribirUso((CotizadorSeguros.Entity.Componente)Container.DataItem) %>' /></small></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Origen" AccessibleHeaderText="PATENTES_COL_ORIGEN">
                        <ItemTemplate>
                            <asp:Label runat="server"
                                CssClass='<%# (bool)Eval("EsSistema") ? "badge bg-secondary" : "badge bg-light text-dark border" %>'
                                Text='<%# HttpUtility.HtmlEncode((bool)Eval("EsSistema") ? T("PATENTES_LBL_SISTEMA") : T("PATENTES_LBL_PROPIA")) %>' />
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
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="Todavía no hay patentes." data-i18n="PATENTES_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalPatente" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloModal" runat="server" ClientIDMode="Static" Text="Editar patente" data-i18n="PATENTES_TIT_EDITAR" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtCodigo" CssClass="form-label" Text="Código" data-i18n="COL_CODIGO" />
                        <asp:TextBox ID="TxtCodigo" runat="server" CssClass="form-control" Enabled="false" />
                        <asp:Label runat="server" CssClass="form-text" Text="El código no se puede cambiar: lo usa el sistema para habilitar la funcionalidad." data-i18n="PATENTES_LBL_CODIGO_EN_CODIGO" />
                    </div>

                    <div class="mb-0">
                        <asp:Label runat="server" AssociatedControlID="TxtNombre" CssClass="form-label" Text="Nombre" data-i18n="COL_NOMBRE" />
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" placeholder="Reporte mensual" data-i18n-placeholder="PATENTES_PH_NOMBRE" />
                        <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                            ErrorMessage="Ingresá un nombre" data-i18n="PATENTES_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="PatenteForm" />
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardar" runat="server" Text="Guardar cambios" data-i18n="BTN_GUARDAR_CAMBIOS" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="PatenteForm" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
