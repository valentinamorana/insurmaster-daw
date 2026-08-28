<%@ Page Title="Vehículos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Vehiculos.aspx.cs" Inherits="CotizadorSeguros.GUI.Vehiculos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0">Vehículos</h2>
            <small class="text-muted">Unidades aseguradas por cliente</small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo vehículo" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
<asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                              DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                AllowPaging="true" PageSize="15" OnPageIndexChanging="Grid_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                    <Columns>
                        <asp:BoundField DataField="Patente" HeaderText="Patente" />
                        <asp:BoundField DataField="DescripcionCompleta" HeaderText="Descripcion" />
                        <asp:BoundField DataField="TipoVehiculo" HeaderText="Tipo" />
                        <asp:BoundField DataField="ValorAsegurado" HeaderText="Valor aseg." DataFormatString="{0:C0}" />
                        <asp:TemplateField HeaderText="Acciones">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                    OnClientClick='<%# ConfirmarBaja(Eval("Patente")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted">Sin vehiculos para este cliente.</div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalVehiculo" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="tituloModal" runat="server">Nuevo vehículo</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><label class="form-label">Patente</label>
                            <asp:TextBox ID="TxtPatente" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPatente" runat="server" ControlToValidate="TxtPatente"
                                ErrorMessage="Patente requerida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RegularExpressionValidator ID="RevPatente" runat="server" ControlToValidate="TxtPatente"
                                ValidationExpression="^[A-Za-z]{2,3}[0-9]{3}[A-Za-z]{0,2}$"
                                ErrorMessage="Patente inválida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Marca</label>
                            <asp:TextBox ID="TxtMarca" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvMarca" runat="server" ControlToValidate="TxtMarca"
                                ErrorMessage="Marca requerida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RegularExpressionValidator ID="RevMarca" runat="server" ControlToValidate="TxtMarca"
                                ValidationExpression="^[a-zA-Z0-9\s]{2,50}$"
                                ErrorMessage="Marca inválida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Modelo</label>
                            <asp:TextBox ID="TxtModelo" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvModelo" runat="server" ControlToValidate="TxtModelo"
                                ErrorMessage="Modelo requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RegularExpressionValidator ID="RevModelo" runat="server" ControlToValidate="TxtModelo"
                                ValidationExpression="^[a-zA-Z0-9\s\-\.]{2,50}$"
                                ErrorMessage="Modelo inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Anio de fabricacion</label>
                            <asp:TextBox ID="TxtAnio" runat="server" CssClass="form-control" TextMode="Number" />
                            <asp:RequiredFieldValidator ID="RfvAnio" runat="server" ControlToValidate="TxtAnio"
                                ErrorMessage="Anio requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RangeValidator ID="RvAnio" runat="server" ControlToValidate="TxtAnio"
                                MinimumValue="1950" Type="Integer"
                                ErrorMessage="Anio fuera de rango (1950 al proximo)" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Tipo</label>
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
                        <div class="col-md-6"><label class="form-label">Numero de motor</label>
                            <asp:TextBox ID="TxtMotor" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevMotor" runat="server" ControlToValidate="TxtMotor"
                                ValidationExpression="^[A-Za-z0-9\-\.]{5,30}$"
                                ErrorMessage="Motor inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Numero de chasis</label>
                            <asp:TextBox ID="TxtChasis" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevChasis" runat="server" ControlToValidate="TxtChasis"
                                ValidationExpression="^[A-HJ-NPR-Za-hj-npr-z0-9]{11,17}$"
                                ErrorMessage="Chasis inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Valor de mercado</label>
                            <asp:TextBox ID="TxtValorMercado" runat="server" CssClass="form-control" TextMode="Number" step="0.01" />
                            <asp:RequiredFieldValidator ID="RfvValor" runat="server" ControlToValidate="TxtValorMercado"
                                ErrorMessage="Valor de mercado requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:CompareValidator ID="CvValor" runat="server" ControlToValidate="TxtValorMercado"
                                Operator="DataTypeCheck" Type="Currency" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RangeValidator ID="RvValor" runat="server" ControlToValidate="TxtValorMercado"
                                MinimumValue="1" MaximumValue="999999999" Type="Currency" CultureInvariantValues="true"
                                ErrorMessage="Debe ser mayor a 0" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal">Cancelar</button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear vehículo" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="VehForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
