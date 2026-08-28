<%@ Page Title="Productos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Productos.aspx.cs" Inherits="CotizadorSeguros.GUI.Productos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0">Productos</h2>
            <small class="text-muted">Planes de seguro que se pueden cotizar</small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo producto" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                <Columns>
                    <asp:BoundField DataField="Nombre" HeaderText="Nombre" />
                    <asp:BoundField DataField="TipoSeguro" HeaderText="Tipo" />
                    <asp:BoundField DataField="PrimaBase" HeaderText="Prima base" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Edad" ItemStyle-CssClass="text-nowrap">
                        <ItemTemplate><%# Eval("EdadMinima") %> – <%# Eval("EdadMaxima") %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="AnioMinimoVehiculo" HeaderText="Año mín. vehículo" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end text-nowrap">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted">Todavía no hay productos.</div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalProducto" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="tituloModal" runat="server">Nuevo producto</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="row g-3">
                        <div class="col-md-7">
                            <label class="form-label" for="<%= TxtNombre.ClientID %>">Nombre</label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvNombre" ControlToValidate="TxtNombre"
                                ErrorMessage="Ingresá un nombre" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-5">
                            <label class="form-label" for="<%= DdlTipoSeguro.ClientID %>">Tipo de seguro</label>
                            <asp:DropDownList ID="DdlTipoSeguro" runat="server" CssClass="form-select">
                                <asp:ListItem Value="">Seleccionar…</asp:ListItem>
                                <asp:ListItem>AUTO_PARTICULAR</asp:ListItem>
                                <asp:ListItem>AUTO_COMERCIAL</asp:ListItem>
                                <asp:ListItem>MOTO</asp:ListItem>
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator runat="server" ID="RfvTipoSeguro" ControlToValidate="DdlTipoSeguro" InitialValue=""
                                ErrorMessage="Elegí un tipo" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtPrima.ClientID %>">Prima base</label>
                            <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvPrima" ControlToValidate="TxtPrima"
                                ErrorMessage="Ingresá la prima" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:CompareValidator runat="server" ID="CvPrima" ControlToValidate="TxtPrima" Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Prima inválida" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvPrima" ControlToValidate="TxtPrima" Type="Double" CultureInvariantValues="true" MinimumValue="0.01" MaximumValue="9999999"
                                ErrorMessage="Fuera de rango" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtEdadMin.ClientID %>">Edad mínima</label>
                            <asp:TextBox ID="TxtEdadMin" runat="server" CssClass="form-control" Text="18" TextMode="Number" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvEdadMin" ControlToValidate="TxtEdadMin"
                                ErrorMessage="Requerida" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvEdadMin" ControlToValidate="TxtEdadMin" Type="Integer" MinimumValue="16" MaximumValue="100"
                                ErrorMessage="Entre 16 y 100" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:CompareValidator runat="server" ID="CvEdadMin" ControlToValidate="TxtEdadMin" ControlToCompare="TxtEdadMax" Operator="LessThanEqual" Type="Integer"
                                ErrorMessage="No puede superar la máxima" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtEdadMax.ClientID %>">Edad máxima</label>
                            <asp:TextBox ID="TxtEdadMax" runat="server" CssClass="form-control" Text="75" TextMode="Number" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvEdadMax" ControlToValidate="TxtEdadMax"
                                ErrorMessage="Requerida" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvEdadMax" ControlToValidate="TxtEdadMax" Type="Integer" MinimumValue="16" MaximumValue="120"
                                ErrorMessage="Entre 16 y 120" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>

                        <div class="col-md-4">
                            <label class="form-label" for="<%= TxtAnioMin.ClientID %>">Año mínimo del vehículo</label>
                            <asp:TextBox ID="TxtAnioMin" runat="server" CssClass="form-control" Text="1990" TextMode="Number" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvAnioMin" ControlToValidate="TxtAnioMin"
                                ErrorMessage="Requerido" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                            <asp:RangeValidator runat="server" ID="RvAnioMin" ControlToValidate="TxtAnioMin" Type="Integer" MinimumValue="1900" MaximumValue="2100"
                                ErrorMessage="Entre 1900 y 2100" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                        <div class="col-md-8">
                            <label class="form-label" for="<%= TxtDesc.ClientID %>">Descripción</label>
                            <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvDesc" ControlToValidate="TxtDesc"
                                ErrorMessage="Ingresá una descripción" CssClass="text-danger small" Display="Dynamic" ValidationGroup="pgProducto" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal">Cancelar</button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear producto" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="pgProducto" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
