<%@ Page Title="Tipos de Cobertura" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Coberturas.aspx.cs" Inherits="CotizadorSeguros.GUI.Coberturas" ClaveTitulo="COBERTURAS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><%: T("COBERTURAS_TIT") %></h2>
            <small class="text-muted"><%: T("COBERTURAS_SUB") %></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nueva cobertura" data-i18n="COBERTURAS_BTN_NUEVA" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-5">
                    <label class="form-label small mb-1" for="<%= TxtBuscar.ClientID %>"><%: T("LBL_BUSCAR") %></label>
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Nombre o descripción" data-i18n-placeholder="COBERTURAS_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= DdlFiltroCategoria.ClientID %>"><%: T("COBERTURAS_COL_CATEGORIA") %></label>
                    <asp:DropDownList ID="DdlFiltroCategoria" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="1" Text="Responsabilidad Civil" data-i18n="COBERTURAS_LBL_RC" />
                        <asp:ListItem Value="2" Text="Terceros Completos" data-i18n="COBERTURAS_LBL_TERCEROS" />
                        <asp:ListItem Value="3" Text="Todo Riesgo" data-i18n="COBERTURAS_LBL_TODO_RIESGO" />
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
<asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                AllowPaging="true" PageSize="10" OnPageIndexChanging="Grid_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                    <Columns>
                        <asp:BoundField DataField="Nombre" HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE" />
                        <asp:TemplateField HeaderText="Categoria" AccessibleHeaderText="COBERTURAS_COL_CATEGORIA">
                            <ItemTemplate><%#: TEnum(Eval("Tipo")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="PorcentajePrima" HeaderText="% Prima" AccessibleHeaderText="COBERTURAS_COL_PCT_PRIMA" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="SumaAsegurada" HeaderText="Suma Aseg" AccessibleHeaderText="COBERTURAS_COL_SUMA_ASEG" DataFormatString="{0:C0}" />
                        <asp:BoundField DataField="Franquicia" HeaderText="Franq" AccessibleHeaderText="COBERTURAS_COL_FRANQ" DataFormatString="{0:C0}" />
                        <asp:TemplateField HeaderText="">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                    OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted"><%# T("COBERTURAS_VACIO") %></div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalCobertura" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloModal" runat="server" data-i18n="COBERTURAS_TIT_NUEVA">Nueva cobertura</h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><label class="form-label" for="<%= TxtNombre.ClientID %>"><%: T("COL_NOMBRE") %></label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Nombre requerido" data-i18n="COBERTURAS_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= DdlCategoria.ClientID %>"><%: T("COBERTURAS_COL_CATEGORIA") %></label>
                            <asp:DropDownList ID="DdlCategoria" runat="server" CssClass="form-select">
                                <asp:ListItem Value="" data-i18n="LBL_SELECCIONAR">Seleccionar...</asp:ListItem>
                                <asp:ListItem Value="1" data-i18n="COBERTURAS_LBL_RC">Responsabilidad Civil</asp:ListItem>
                                <asp:ListItem Value="2" data-i18n="COBERTURAS_LBL_TERCEROS">Terceros Completos</asp:ListItem>
                                <asp:ListItem Value="3" data-i18n="COBERTURAS_LBL_TODO_RIESGO">Todo Riesgo</asp:ListItem>
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvCategoria" runat="server" ControlToValidate="DdlCategoria"
                                InitialValue="" ErrorMessage="Categoria requerida" data-i18n="COBERTURAS_VAL_CATEGORIA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtPct.ClientID %>"><%: T("COBERTURAS_LBL_PCT_PRIMA") %></label>
                            <asp:TextBox ID="TxtPct" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPct" runat="server" ControlToValidate="TxtPct"
                                ErrorMessage="Porcentaje requerido" data-i18n="COBERTURAS_VAL_PCT" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvPct" runat="server" ControlToValidate="TxtPct"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvPct" runat="server" ControlToValidate="TxtPct"
                                MinimumValue="0" MaximumValue="200" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Entre 0 y 200" data-i18n="COBERTURAS_VAL_PCT_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtFranq.ClientID %>"><%: T("COBERTURAS_LBL_FRANQUICIA") %></label>
                            <asp:TextBox ID="TxtFranq" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvFranq" runat="server" ControlToValidate="TxtFranq"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvFranq" runat="server" ControlToValidate="TxtFranq"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Fuera de rango" data-i18n="COBERTURAS_VAL_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvFranqVsSuma" runat="server" ControlToValidate="TxtFranq"
                                ControlToCompare="TxtSuma" Operator="LessThanEqual" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Franquicia mayor a la suma" data-i18n="COBERTURAS_VAL_FRANQ_SUMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtLimite.ClientID %>"><%: T("COBERTURAS_LBL_LIMITE") %></label>
                            <asp:TextBox ID="TxtLimite" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvLimite" runat="server" ControlToValidate="TxtLimite"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvLimite" runat="server" ControlToValidate="TxtLimite"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Fuera de rango" data-i18n="COBERTURAS_VAL_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvLimiteVsSuma" runat="server" ControlToValidate="TxtLimite"
                                ControlToCompare="TxtSuma" Operator="GreaterThanEqual" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Limite menor a la suma" data-i18n="COBERTURAS_VAL_LIMITE_SUMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtSuma.ClientID %>"><%: T("COBERTURAS_LBL_SUMA") %></label>
                            <asp:TextBox ID="TxtSuma" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvSuma" runat="server" ControlToValidate="TxtSuma"
                                ErrorMessage="Suma requerida" data-i18n="COBERTURAS_VAL_SUMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvSuma" runat="server" ControlToValidate="TxtSuma"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvSuma" runat="server" ControlToValidate="TxtSuma"
                                MinimumValue="0.01" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser mayor a 0" data-i18n="COBERTURAS_VAL_SUMA_POSITIVA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtPrima.ClientID %>"><%: T("COBERTURAS_LBL_PRIMA_BASE") %></label>
                            <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPrima" runat="server" ControlToValidate="TxtPrima"
                                ErrorMessage="Prima requerida" data-i18n="COBERTURAS_VAL_PRIMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvPrima" runat="server" ControlToValidate="TxtPrima"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvPrima" runat="server" ControlToValidate="TxtPrima"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Fuera de rango" data-i18n="COBERTURAS_VAL_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtDesc.ClientID %>"><%: T("COL_DESCRIPCION") %></label>
                            <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                            <asp:RequiredFieldValidator ID="RfvDesc" runat="server" ControlToValidate="TxtDesc"
                                ErrorMessage="Descripcion requerida" data-i18n="COBERTURAS_VAL_DESC" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear cobertura" data-i18n="COBERTURAS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="CobForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
