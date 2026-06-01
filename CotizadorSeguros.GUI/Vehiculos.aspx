<%@ Page Title="Vehículos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Vehiculos.aspx.cs" Inherits="CotizadorSeguros.GUI.Vehiculos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-1">Vehículos del cliente
        <small class="text-muted"><asp:Literal ID="LblCliente" runat="server" /></small></h2>

    <p><a href="Clientes.aspx" class="btn btn-secondary btn-sm">&laquo; Volver a clientes</a></p>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <asp:HiddenField ID="HfClienteId" runat="server" />
    <asp:HiddenField ID="HfVehId" runat="server" Value="0" />

    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 id="formTitulo" runat="server" class="card-title mb-0">Nuevo vehiculo</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Patente</label>
                        <asp:TextBox ID="TxtPatente" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvPatente" runat="server" ControlToValidate="TxtPatente"
                            ErrorMessage="Patente requerida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                        <asp:RegularExpressionValidator ID="RevPatente" runat="server" ControlToValidate="TxtPatente"
                            ValidationExpression="^[A-Za-z]{2,3}[0-9]{3}[A-Za-z]{0,2}$"
                            ErrorMessage="Patente inválida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Marca</label>
                        <asp:TextBox ID="TxtMarca" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvMarca" runat="server" ControlToValidate="TxtMarca"
                            ErrorMessage="Marca requerida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                        <asp:RegularExpressionValidator ID="RevMarca" runat="server" ControlToValidate="TxtMarca"
                            ValidationExpression="^[a-zA-Z0-9\s]{2,50}$"
                            ErrorMessage="Marca inválida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Modelo</label>
                        <asp:TextBox ID="TxtModelo" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvModelo" runat="server" ControlToValidate="TxtModelo"
                            ErrorMessage="Modelo requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                        <asp:RegularExpressionValidator ID="RevModelo" runat="server" ControlToValidate="TxtModelo"
                            ValidationExpression="^[a-zA-Z0-9\s\-\.]{2,50}$"
                            ErrorMessage="Modelo inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Anio de fabricacion</label>
                        <asp:TextBox ID="TxtAnio" runat="server" CssClass="form-control" TextMode="Number" />
                        <asp:RequiredFieldValidator ID="RfvAnio" runat="server" ControlToValidate="TxtAnio"
                            ErrorMessage="Anio requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                        <asp:RangeValidator ID="RvAnio" runat="server" ControlToValidate="TxtAnio"
                            MinimumValue="1950" Type="Integer"
                            ErrorMessage="Anio fuera de rango (1950 al proximo)" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Tipo</label>
                        <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select">
                            <asp:ListItem Value="SEDAN">SEDAN</asp:ListItem>
                            <asp:ListItem Value="FAMILIAR">FAMILIAR</asp:ListItem>
                            <asp:ListItem Value="SUV">SUV</asp:ListItem>
                            <asp:ListItem Value="CAMIONETA">CAMIONETA</asp:ListItem>
                            <asp:ListItem Value="COMERCIAL">COMERCIAL</asp:ListItem>
                            <asp:ListItem Value="DEPORTIVO">DEPORTIVO</asp:ListItem>
                            <asp:ListItem Value="COUPE">COUPE</asp:ListItem>
                            <asp:ListItem Value="PREMIUM">PREMIUM</asp:ListItem>
                            <asp:ListItem Value="LUJO">LUJO</asp:ListItem>
                            <asp:ListItem Value="MOTO">MOTO</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="mb-3"><label class="form-label">Numero de motor</label>
                        <asp:TextBox ID="TxtMotor" runat="server" CssClass="form-control" />
                        <asp:RegularExpressionValidator ID="RevMotor" runat="server" ControlToValidate="TxtMotor"
                            ValidationExpression="^[A-Za-z0-9\-\.]{5,30}$"
                            ErrorMessage="Motor inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Numero de chasis</label>
                        <asp:TextBox ID="TxtChasis" runat="server" CssClass="form-control" />
                        <asp:RegularExpressionValidator ID="RevChasis" runat="server" ControlToValidate="TxtChasis"
                            ValidationExpression="^[A-HJ-NPR-Za-hj-npr-z0-9]{11,17}$"
                            ErrorMessage="Chasis inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Valor de mercado</label>
                        <asp:TextBox ID="TxtValorMercado" runat="server" CssClass="form-control" TextMode="Number" step="0.01" />
                        <asp:RequiredFieldValidator ID="RfvValor" runat="server" ControlToValidate="TxtValorMercado"
                            ErrorMessage="Valor de mercado requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                        <asp:CompareValidator ID="CvValor" runat="server" ControlToValidate="TxtValorMercado"
                            Operator="DataTypeCheck" Type="Currency" CultureInvariantValues="true"
                            ErrorMessage="Debe ser un numero valido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                        <asp:RangeValidator ID="RvValor" runat="server" ControlToValidate="TxtValorMercado"
                            MinimumValue="1" MaximumValue="999999999" Type="Currency" CultureInvariantValues="true"
                            ErrorMessage="Debe ser mayor a 0" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="VehForm" />
                    </div>
                    <div class="d-flex gap-2">
                        <asp:Button ID="BtnGuardar" runat="server" Text="Guardar" CssClass="btn btn-primary"
                                    OnClick="BtnGuardar_Click" ValidationGroup="VehForm" />
                        <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar" CssClass="btn btn-secondary"
                                    CausesValidation="false" OnClick="BtnCancelar_Click" />
                    </div>
                </div>
            </div>
        </div>
        <div class="col-md-7">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Vehiculos</h5></div>
                <div class="card-body p-0">
                    <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                                  DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Patente" HeaderText="Patente" />
                            <asp:BoundField DataField="DescripcionCompleta" HeaderText="Descripcion" />
                            <asp:BoundField DataField="TipoVehiculo" HeaderText="Tipo" />
                            <asp:BoundField DataField="ValorAsegurado" HeaderText="Valor aseg." DataFormatString="{0:C0}" />
                            <asp:TemplateField HeaderText="Acciones">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja este vehiculo?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin vehiculos para este cliente.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
