<%@ Page Title="Descuentos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Descuentos.aspx.cs" Inherits="CotizadorSeguros.GUI.Descuentos" ClaveTitulo="DESCUENTOS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><%: T("DESCUENTOS_TIT") %></h2>
            <small class="text-muted"><%: T("DESCUENTOS_SUB") %></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo descuento" data-i18n="DESCUENTOS_BTN_NUEVO" CssClass="btn btn-primary"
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
                        placeholder="Código, nombre o descripción" data-i18n-placeholder="DESCUENTOS_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= DdlFiltroTipo.ClientID %>"><%: T("DESCUENTOS_COL_TIPO") %></label>
                    <asp:DropDownList ID="DdlFiltroTipo" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="1" Text="Porcentaje" data-i18n="DESCUENTOS_LBL_PORCENTAJE" />
                        <asp:ListItem Value="2" Text="Monto fijo" data-i18n="DESCUENTOS_LBL_MONTO_FIJO" />
                        <asp:ListItem Value="3" Text="Escalonado" data-i18n="DESCUENTOS_LBL_ESCALONADO" />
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
                        <asp:BoundField DataField="Codigo" HeaderText="Codigo" AccessibleHeaderText="COL_CODIGO" />
                        <asp:BoundField DataField="Nombre" HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE" />
                        <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="DESCUENTOS_COL_TIPO">
                            <ItemTemplate><%#: TEnum(Eval("Tipo")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Valor" HeaderText="Valor" AccessibleHeaderText="DESCUENTOS_COL_VALOR" DataFormatString="{0:N2}" />
                        <asp:TemplateField HeaderText="">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                    OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted"><%# T("DESCUENTOS_VACIO") %></div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalDescuento" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloModal" runat="server" data-i18n="DESCUENTOS_TIT_NUEVO">Nuevo descuento</h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><label class="form-label" for="<%= TxtCodigo.ClientID %>"><%: T("COL_CODIGO") %></label>
                            <asp:TextBox ID="TxtCodigo" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvCodigo" runat="server" ControlToValidate="TxtCodigo"
                                ErrorMessage="Codigo requerido" data-i18n="DESCUENTOS_VAL_CODIGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RegularExpressionValidator ID="RevCodigo" runat="server" ControlToValidate="TxtCodigo"
                                ValidationExpression="^[A-Za-z0-9]{3,20}$"
                                ErrorMessage="Codigo inválido" data-i18n="DESCUENTOS_VAL_CODIGO_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtNombre.ClientID %>"><%: T("COL_NOMBRE") %></label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Nombre requerido" data-i18n="DESCUENTOS_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= DdlTipo.ClientID %>"><%: T("DESCUENTOS_COL_TIPO") %></label>
                            <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select">
                                <asp:ListItem Value="1" data-i18n="DESCUENTOS_LBL_PORCENTAJE">Porcentaje</asp:ListItem>
                                <asp:ListItem Value="2" data-i18n="DESCUENTOS_LBL_MONTO_FIJO">Monto fijo</asp:ListItem>
                                <asp:ListItem Value="3" data-i18n="DESCUENTOS_LBL_ESCALONADO">Escalonado</asp:ListItem>
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvTipo" runat="server" ControlToValidate="DdlTipo"
                                InitialValue="0"
                                ErrorMessage="Tipo requerido" data-i18n="DESCUENTOS_VAL_TIPO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtValor.ClientID %>"><%: T("DESCUENTOS_LBL_VALOR") %></label>
                            <asp:TextBox ID="TxtValor" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvValor" runat="server" ControlToValidate="TxtValor"
                                ErrorMessage="Valor requerido" data-i18n="DESCUENTOS_VAL_VALOR" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:CompareValidator ID="CvValor" runat="server" ControlToValidate="TxtValor"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="DESCUENTOS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RangeValidator ID="RvValor" runat="server" ControlToValidate="TxtValor"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Valor fuera de rango" data-i18n="DESCUENTOS_VAL_VALOR_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtValorExtra.ClientID %>"><%: T("DESCUENTOS_LBL_VALOR_EXTRA") %></label>
                            <asp:TextBox ID="TxtValorExtra" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvValorExtra" runat="server" ControlToValidate="TxtValorExtra"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="DESCUENTOS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RangeValidator ID="RvValorExtra" runat="server" ControlToValidate="TxtValorExtra"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Valor extra fuera de rango" data-i18n="DESCUENTOS_VAL_VALOR_EXTRA_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtMontoMin.ClientID %>"><%: T("DESCUENTOS_LBL_MONTO_MIN") %></label>
                            <asp:TextBox ID="TxtMontoMin" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvMontoMin" runat="server" ControlToValidate="TxtMontoMin"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" data-i18n="DESCUENTOS_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RangeValidator ID="RvMontoMin" runat="server" ControlToValidate="TxtMontoMin"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Monto minimo fuera de rango" data-i18n="DESCUENTOS_VAL_MONTO_MIN_RANGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtFIni.ClientID %>"><%: T("DESCUENTOS_LBL_VIGENCIA_DESDE") %></label>
                            <asp:TextBox ID="TxtFIni" runat="server" CssClass="form-control" TextMode="Date" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtFFin.ClientID %>"><%: T("DESCUENTOS_LBL_VIGENCIA_HASTA") %></label>
                            <asp:TextBox ID="TxtFFin" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:CustomValidator ID="CvalVigencia" runat="server"
                                OnServerValidate="CvalVigencia_ServerValidate"
                                ErrorMessage="Vigencia inválida" data-i18n="DESCUENTOS_VAL_VIGENCIA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6 form-check">
                            <asp:CheckBox ID="ChkAprob" runat="server" CssClass="form-check-input" />
                            <label class="form-check-label" for="<%= ChkAprob.ClientID %>"><%: T("DESCUENTOS_LBL_REQUIERE_APROB") %></label>
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtDesc.ClientID %>"><%: T("COL_DESCRIPCION") %></label>
                            <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevDesc" runat="server" ControlToValidate="TxtDesc"
                                ValidationExpression="^[\s\S]{0,500}$"
                                ErrorMessage="Maximo 500 caracteres" data-i18n="DESCUENTOS_VAL_DESC_LARGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear descuento" data-i18n="DESCUENTOS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="DescForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
