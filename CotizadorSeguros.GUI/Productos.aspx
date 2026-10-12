<%@ Page Title="Productos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Productos.aspx.cs" Inherits="CotizadorSeguros.GUI.Productos" ClaveTitulo="PRODUCTOS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><%: T("PRODUCTOS_TIT") %></h2>
            <small class="text-muted"><%: T("PRODUCTOS_SUB") %></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo producto" data-i18n="PRODUCTOS_BTN_NUEVO" CssClass="btn btn-primary"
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
                        placeholder="Nombre o descripción" data-i18n-placeholder="PRODUCTOS_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= DdlFiltroTipo.ClientID %>"><%: T("PRODUCTOS_COL_TIPO") %></label>
                    <asp:DropDownList ID="DdlFiltroTipo" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="AUTO_PARTICULAR" data-i18n="TIPOSEGURO_AUTO_PARTICULAR">Auto particular</asp:ListItem>
                        <asp:ListItem Value="AUTO_COMERCIAL" data-i18n="TIPOSEGURO_AUTO_COMERCIAL">Auto comercial</asp:ListItem>
                        <asp:ListItem Value="MOTO" data-i18n="TIPOSEGURO_MOTO">Moto</asp:ListItem>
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
                    <asp:BoundField DataField="Nombre" HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="PRODUCTOS_COL_TIPO">
                        <ItemTemplate><%#: TCodigo("TIPOSEGURO_", Eval("TipoSeguro")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="PrimaBase" HeaderText="Prima base" AccessibleHeaderText="PRODUCTOS_LBL_PRIMA_BASE" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Edad" AccessibleHeaderText="PRODUCTOS_COL_EDAD" ItemStyle-CssClass="text-nowrap">
                        <ItemTemplate><%#: Eval("EdadMinima") %> – <%#: Eval("EdadMaxima") %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="AnioMinimoVehiculo" HeaderText="Año mín. vehículo" AccessibleHeaderText="PRODUCTOS_COL_ANIO_MIN" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end text-nowrap">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><%# T("PRODUCTOS_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalProducto" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloModal" runat="server" data-i18n="PRODUCTOS_TIT_NUEVO">Nuevo producto</h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="row g-3">
                        <div class="col-md-7">
                            <label class="form-label" for="<%= TxtNombre.ClientID %>"><%: T("COL_NOMBRE") %></label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvNombre" ControlToValidate="TxtNombre"
                                ErrorMessage="Ingresá un nombre" data-i18n="PRODUCTOS_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-5">
                            <label class="form-label" for="<%= DdlTipoSeguro.ClientID %>"><%: T("PRODUCTOS_LBL_TIPO_SEGURO") %></label>
                            <asp:DropDownList ID="DdlTipoSeguro" runat="server" CssClass="form-select">
                                <asp:ListItem Value="" data-i18n="LBL_SELECCIONAR">Seleccionar…</asp:ListItem>
                                <asp:ListItem Value="AUTO_PARTICULAR" data-i18n="TIPOSEGURO_AUTO_PARTICULAR">Auto particular</asp:ListItem>
                                <asp:ListItem Value="AUTO_COMERCIAL" data-i18n="TIPOSEGURO_AUTO_COMERCIAL">Auto comercial</asp:ListItem>
                                <asp:ListItem Value="MOTO" data-i18n="TIPOSEGURO_MOTO">Moto</asp:ListItem>
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator runat="server" ID="RfvTipoSeguro" ControlToValidate="DdlTipoSeguro" InitialValue=""
                                ErrorMessage="Elegí un tipo" data-i18n="PRODUCTOS_VAL_TIPO" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtPrima.ClientID %>"><%: T("PRODUCTOS_LBL_PRIMA_BASE") %></label>
                            <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvPrima" ControlToValidate="TxtPrima"
                                ErrorMessage="Ingresá la prima" data-i18n="PRODUCTOS_VAL_PRIMA" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:CompareValidator runat="server" ID="CvPrima" ControlToValidate="TxtPrima" Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Prima inválida" data-i18n="PRODUCTOS_VAL_PRIMA_FORMATO" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvPrima" ControlToValidate="TxtPrima" Type="Double" CultureInvariantValues="true" MinimumValue="0.01" MaximumValue="9999999"
                                ErrorMessage="Fuera de rango" data-i18n="PRODUCTOS_VAL_RANGO" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtEdadMin.ClientID %>"><%: T("PRODUCTOS_LBL_EDAD_MIN") %></label>
                            <asp:TextBox ID="TxtEdadMin" runat="server" CssClass="form-control" Text="18" TextMode="Number" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvEdadMin" ControlToValidate="TxtEdadMin"
                                ErrorMessage="Requerida" data-i18n="PRODUCTOS_VAL_REQUERIDA" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvEdadMin" ControlToValidate="TxtEdadMin" Type="Integer" MinimumValue="16" MaximumValue="100"
                                ErrorMessage="Entre 16 y 100" data-i18n="PRODUCTOS_VAL_EDAD_MIN_RANGO" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:CompareValidator runat="server" ID="CvEdadMin" ControlToValidate="TxtEdadMin" ControlToCompare="TxtEdadMax" Operator="LessThanEqual" Type="Integer"
                                ErrorMessage="No puede superar la máxima" data-i18n="PRODUCTOS_VAL_EDAD_MIN_MAX" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtEdadMax.ClientID %>"><%: T("PRODUCTOS_LBL_EDAD_MAX") %></label>
                            <asp:TextBox ID="TxtEdadMax" runat="server" CssClass="form-control" Text="75" TextMode="Number" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvEdadMax" ControlToValidate="TxtEdadMax"
                                ErrorMessage="Requerida" data-i18n="PRODUCTOS_VAL_REQUERIDA" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvEdadMax" ControlToValidate="TxtEdadMax" Type="Integer" MinimumValue="16" MaximumValue="120"
                                ErrorMessage="Entre 16 y 120" data-i18n="PRODUCTOS_VAL_EDAD_MAX_RANGO" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtAnioMin.ClientID %>"><%: T("PRODUCTOS_LBL_ANIO_MIN") %></label>
                            <asp:TextBox ID="TxtAnioMin" runat="server" CssClass="form-control" Text="1990" TextMode="Number" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvAnioMin" ControlToValidate="TxtAnioMin"
                                ErrorMessage="Requerido" data-i18n="PRODUCTOS_VAL_REQUERIDO" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvAnioMin" ControlToValidate="TxtAnioMin" Type="Integer" MinimumValue="1900" MaximumValue="2100"
                                ErrorMessage="Entre 1900 y 2100" data-i18n="PRODUCTOS_VAL_ANIO_RANGO" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-8">
                            <label class="form-label" for="<%= TxtDesc.ClientID %>"><%: T("COL_DESCRIPCION") %></label>
                            <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvDesc" ControlToValidate="TxtDesc"
                                ErrorMessage="Ingresá una descripción" data-i18n="PRODUCTOS_VAL_DESC" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear producto" data-i18n="PRODUCTOS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="pgProducto" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
