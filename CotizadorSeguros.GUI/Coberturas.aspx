<%@ Page Title="Tipos de Cobertura" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Coberturas.aspx.cs" Inherits="CotizadorSeguros.GUI.Coberturas" ClaveTitulo="COBERTURAS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <asp:HiddenField ID="HfVersion" runat="server" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><asp:Label runat="server" Text="Tipos de cobertura" data-i18n="COBERTURAS_TIT" /></h2>
            <small class="text-muted"><asp:Label runat="server" Text="Alcances que puede tener una poliza" data-i18n="COBERTURAS_SUB" /></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nueva cobertura" data-i18n="COBERTURAS_BTN_NUEVA" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-5">
                    <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small mb-1" Text="Buscar" data-i18n="LBL_BUSCAR" />
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Nombre o descripción" data-i18n-placeholder="COBERTURAS_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="DdlFiltroCategoria" CssClass="form-label small mb-1" Text="Categoria" data-i18n="COBERTURAS_COL_CATEGORIA" />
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
                            <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TEnum(Eval("Tipo")) %>' /></ItemTemplate>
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
                    <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin coberturas registradas." data-i18n="COBERTURAS_VACIO" /></div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalCobertura" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloModal" runat="server" ClientIDMode="Static" Text="Nueva cobertura" data-i18n="COBERTURAS_TIT_NUEVA" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtNombre" CssClass="form-label" Text="Nombre" data-i18n="COL_NOMBRE" />
                            <asp:TextBox ID="TxtNombre" runat="server" MaxLength="100" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Nombre requerido" data-i18n="COBERTURAS_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="DdlCategoria" CssClass="form-label" Text="Categoria" data-i18n="COBERTURAS_COL_CATEGORIA" />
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
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtPct" CssClass="form-label" Text="Porcentaje sobre prima (%)" data-i18n="COBERTURAS_LBL_PCT_PRIMA" />
                            <asp:TextBox ID="TxtPct" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPct" runat="server" ControlToValidate="TxtPct"
                                ErrorMessage="Porcentaje requerido" data-i18n="COBERTURAS_VAL_PCT" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RegularExpressionValidator ID="CvPct" runat="server" ControlToValidate="TxtPct" ValidationExpression="^\s*[0-9]{1,12}([.,][0-9]{1,4})?\s*$"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CustomValidator ID="RvPct" runat="server" ControlToValidate="TxtPct" OnServerValidate="ValidarRangoDecimal" data-min="0" data-max="200"
                                ErrorMessage="Entre 0 y 200" data-i18n="COBERTURAS_VAL_PCT_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtFranq" CssClass="form-label" Text="Franquicia" data-i18n="COBERTURAS_LBL_FRANQUICIA" />
                            <asp:TextBox ID="TxtFranq" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="CvFranq" runat="server" ControlToValidate="TxtFranq" ValidationExpression="^\s*[0-9]{1,12}([.,][0-9]{1,4})?\s*$"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CustomValidator ID="RvFranq" runat="server" ControlToValidate="TxtFranq" OnServerValidate="ValidarRangoDecimal" data-min="0" data-max="999999999"
                                ErrorMessage="Fuera de rango" data-i18n="COBERTURAS_VAL_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CustomValidator ID="CvFranqVsSuma" runat="server" ControlToValidate="TxtFranq" OnServerValidate="ValidarComparacionDecimal" data-otro="TxtSuma" data-operador="LessThanEqual"
                                ErrorMessage="Franquicia mayor a la suma" data-i18n="COBERTURAS_VAL_FRANQ_SUMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtLimite" CssClass="form-label" Text="Limite de cobertura" data-i18n="COBERTURAS_LBL_LIMITE" />
                            <asp:TextBox ID="TxtLimite" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="CvLimite" runat="server" ControlToValidate="TxtLimite" ValidationExpression="^\s*[0-9]{1,12}([.,][0-9]{1,4})?\s*$"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CustomValidator ID="RvLimite" runat="server" ControlToValidate="TxtLimite" OnServerValidate="ValidarRangoDecimal" data-min="0" data-max="999999999"
                                ErrorMessage="Fuera de rango" data-i18n="COBERTURAS_VAL_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CustomValidator ID="CvLimiteVsSuma" runat="server" ControlToValidate="TxtLimite" OnServerValidate="ValidarComparacionDecimal" data-otro="TxtSuma" data-operador="GreaterThanEqual"
                                ErrorMessage="Limite menor a la suma" data-i18n="COBERTURAS_VAL_LIMITE_SUMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtSuma" CssClass="form-label" Text="Suma asegurada" data-i18n="COBERTURAS_LBL_SUMA" />
                            <asp:TextBox ID="TxtSuma" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvSuma" runat="server" ControlToValidate="TxtSuma"
                                ErrorMessage="Suma requerida" data-i18n="COBERTURAS_VAL_SUMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RegularExpressionValidator ID="CvSuma" runat="server" ControlToValidate="TxtSuma" ValidationExpression="^\s*[0-9]{1,12}([.,][0-9]{1,4})?\s*$"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CustomValidator ID="RvSuma" runat="server" ControlToValidate="TxtSuma" OnServerValidate="ValidarRangoDecimal" data-min="0.01" data-max="999999999"
                                ErrorMessage="Debe ser mayor a 0" data-i18n="COBERTURAS_VAL_SUMA_POSITIVA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtPrima" CssClass="form-label" Text="Prima base" data-i18n="COBERTURAS_LBL_PRIMA_BASE" />
                            <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPrima" runat="server" ControlToValidate="TxtPrima"
                                ErrorMessage="Prima requerida" data-i18n="COBERTURAS_VAL_PRIMA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RegularExpressionValidator ID="CvPrima" runat="server" ControlToValidate="TxtPrima" ValidationExpression="^\s*[0-9]{1,12}([.,][0-9]{1,4})?\s*$"
                                ErrorMessage="Debe ser un numero valido" data-i18n="COBERTURAS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CustomValidator ID="RvPrima" runat="server" ControlToValidate="TxtPrima" OnServerValidate="ValidarRangoDecimal" data-min="0" data-max="999999999"
                                ErrorMessage="Fuera de rango" data-i18n="COBERTURAS_VAL_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtDesc" CssClass="form-label" Text="Descripción" data-i18n="COL_DESCRIPCION" />
                            <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                            <asp:RequiredFieldValidator ID="RfvDesc" runat="server" ControlToValidate="TxtDesc"
                                ErrorMessage="Descripcion requerida" data-i18n="COBERTURAS_VAL_DESC" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear cobertura" data-i18n="COBERTURAS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="CobForm" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
