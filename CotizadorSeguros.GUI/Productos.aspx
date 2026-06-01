<%@ Page Title="Productos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Productos.aspx.cs" Inherits="CotizadorSeguros.GUI.Productos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Productos de seguro</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 id="formTitulo" runat="server" class="card-title mb-0">Nuevo producto</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Nombre</label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator runat="server" ID="RfvNombre" ControlToValidate="TxtNombre"
                            ErrorMessage="Nombre requerido" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" /></div>
                    <div class="mb-3"><label class="form-label">Tipo de seguro</label>
                        <asp:DropDownList ID="DdlTipoSeguro" runat="server" CssClass="form-select">
                            <asp:ListItem Value="">-- Seleccionar --</asp:ListItem>
                            <asp:ListItem>AUTO_PARTICULAR</asp:ListItem>
                            <asp:ListItem>AUTO_COMERCIAL</asp:ListItem>
                            <asp:ListItem>MOTO</asp:ListItem>
                        </asp:DropDownList>
                        <asp:RequiredFieldValidator runat="server" ID="RfvTipoSeguro" ControlToValidate="DdlTipoSeguro" InitialValue=""
                            ErrorMessage="Seleccioná un tipo" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" /></div>
                    <div class="mb-3"><label class="form-label">Prima base</label>
                        <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator runat="server" ID="RfvPrima" ControlToValidate="TxtPrima"
                            ErrorMessage="Prima requerida" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" />
                        <asp:CompareValidator runat="server" ID="CvPrima" ControlToValidate="TxtPrima" Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Prima inválida" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" />
                        <asp:RangeValidator runat="server" ID="RvPrima" ControlToValidate="TxtPrima" Type="Double" CultureInvariantValues="true" MinimumValue="0.01" MaximumValue="9999999"
                            ErrorMessage="Prima fuera de rango" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" /></div>
                    <div class="mb-3"><label class="form-label">Edad mínima</label>
                        <asp:TextBox ID="TxtEdadMin" runat="server" CssClass="form-control" Text="18" TextMode="Number" />
                        <asp:RequiredFieldValidator runat="server" ID="RfvEdadMin" ControlToValidate="TxtEdadMin"
                            ErrorMessage="Edad mínima requerida" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" />
                        <asp:RangeValidator runat="server" ID="RvEdadMin" ControlToValidate="TxtEdadMin" Type="Integer" MinimumValue="16" MaximumValue="100"
                            ErrorMessage="Entre 16 y 100" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" />
                        <asp:CompareValidator runat="server" ID="CvEdadMin" ControlToValidate="TxtEdadMin" ControlToCompare="TxtEdadMax" Operator="LessThanEqual" Type="Integer"
                            ErrorMessage="No puede superar la edad máxima" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" /></div>
                    <div class="mb-3"><label class="form-label">Edad máxima</label>
                        <asp:TextBox ID="TxtEdadMax" runat="server" CssClass="form-control" Text="75" TextMode="Number" />
                        <asp:RequiredFieldValidator runat="server" ID="RfvEdadMax" ControlToValidate="TxtEdadMax"
                            ErrorMessage="Edad máxima requerida" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" />
                        <asp:RangeValidator runat="server" ID="RvEdadMax" ControlToValidate="TxtEdadMax" Type="Integer" MinimumValue="16" MaximumValue="120"
                            ErrorMessage="Entre 16 y 120" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" /></div>
                    <div class="mb-3"><label class="form-label">Año mínimo del vehículo</label>
                        <asp:TextBox ID="TxtAnioMin" runat="server" CssClass="form-control" Text="1990" TextMode="Number" />
                        <asp:RequiredFieldValidator runat="server" ID="RfvAnioMin" ControlToValidate="TxtAnioMin"
                            ErrorMessage="Año mínimo requerido" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" />
                        <asp:RangeValidator runat="server" ID="RvAnioMin" ControlToValidate="TxtAnioMin" Type="Integer" MinimumValue="1900" MaximumValue="2100"
                            ErrorMessage="Entre 1900 y 2100" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" /></div>
                    <div class="mb-3"><label class="form-label">Descripcion</label>
                        <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                        <asp:RequiredFieldValidator runat="server" ID="RfvDesc" ControlToValidate="TxtDesc"
                            ErrorMessage="Descripción requerida" CssClass="text-danger" Display="Dynamic" ValidationGroup="pgProducto" /></div>
                    <div class="d-flex gap-2">
                        <asp:Button ID="BtnGuardar" runat="server" Text="Guardar" CssClass="btn btn-primary" OnClick="BtnGuardar_Click" ValidationGroup="pgProducto" />
                        <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar" CssClass="btn btn-secondary" CausesValidation="false" OnClick="BtnCancelar_Click" />
                    </div>
                </div>
            </div>
        </div>
        <div class="col-md-7">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Listado</h5></div>
                <div class="card-body p-0">
                    <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Nombre" HeaderText="Nombre" />
                            <asp:BoundField DataField="TipoSeguro" HeaderText="Tipo" />
                            <asp:BoundField DataField="PrimaBase" HeaderText="Prima base" DataFormatString="{0:C2}" />
                            <asp:BoundField DataField="EdadMinima" HeaderText="EdMin" />
                            <asp:BoundField DataField="EdadMaxima" HeaderText="EdMax" />
                            <asp:BoundField DataField="AnioMinimoVehiculo" HeaderText="AnioMinVeh" />
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin productos registrados.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
