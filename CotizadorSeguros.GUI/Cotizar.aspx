<%@ Page Title="Cotizar" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Cotizar.aspx.cs" Inherits="CotizadorSeguros.GUI.Cotizar" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Nueva cotización</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <div class="row g-3">
        <div class="col-md-6">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Datos</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Cliente</label>
                        <asp:DropDownList ID="DdlCliente" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="DdlCliente_SelectedIndexChanged" />
                        <asp:RequiredFieldValidator ID="RfvCliente" runat="server" ControlToValidate="DdlCliente" InitialValue="0" ErrorMessage="Seleccione un cliente" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><label class="form-label">Producto</label>
                        <asp:DropDownList ID="DdlProducto" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvProducto" runat="server" ControlToValidate="DdlProducto" InitialValue="0" ErrorMessage="Seleccione un producto" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><label class="form-label">Tipo de cobertura</label>
                        <asp:DropDownList ID="DdlCobertura" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvCobertura" runat="server" ControlToValidate="DdlCobertura" InitialValue="0" ErrorMessage="Seleccione una cobertura" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><label class="form-label">Vigencia (meses)</label>
                        <asp:DropDownList ID="DdlVigencia" runat="server" CssClass="form-select">
                            <asp:ListItem Value="6">6 meses</asp:ListItem>
                            <asp:ListItem Value="12" Selected="True">12 meses</asp:ListItem>
                            <asp:ListItem Value="24">24 meses</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Vehiculos a asegurar (flota)</label>
                        <asp:Panel ID="PanelSinVehiculos" runat="server" CssClass="alert alert-warning" Visible="false">
                            Este cliente no tiene vehiculos cargados. <asp:HyperLink ID="LinkVehiculos" runat="server" Text="Cargar vehiculos" />.
                        </asp:Panel>
                        <asp:CheckBoxList ID="ChkVehiculos" runat="server" CssClass="list-unstyled" />
                        <asp:CustomValidator ID="CvalVehiculos" runat="server" OnServerValidate="CvalVehiculos_ServerValidate" ErrorMessage="Seleccione al menos un vehículo" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Descuentos a aplicar (opcional)</label>
                        <asp:CheckBoxList ID="ChkDescuentos" runat="server" CssClass="list-unstyled" />
                    </div>
                    <asp:Button ID="BtnCotizar" runat="server" Text="Calcular cotización" CssClass="btn btn-success" OnClick="BtnCotizar_Click" ValidationGroup="Cotizar" />
                </div>
            </div>
        </div>
        <div class="col-md-6">
            <asp:Panel ID="PanelResultado" runat="server" Visible="false">
                <div class="card border-primary">
                    <div class="card-header bg-primary text-white">
                        <h5 class="card-title mb-0">Cotización <asp:Literal ID="LitNumero" runat="server" /></h5>
                    </div>
                    <div class="card-body">
                        <p class="mb-1"><strong>Cliente:</strong> <asp:Literal ID="LitCliente" runat="server" /></p>
                        <p class="mb-1"><strong>Producto:</strong> <asp:Literal ID="LitProducto" runat="server" /></p>
                        <p class="mb-1"><strong>Cobertura:</strong> <asp:Literal ID="LitCobertura" runat="server" /></p>
                        <p class="mb-3"><strong>Vigencia hasta:</strong> <asp:Literal ID="LitVigencia" runat="server" /></p>

                        <h6 class="mt-3">Detalle por vehiculo</h6>
                        <asp:GridView ID="GridVeh" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle">
                            <Columns>
                                <asp:TemplateField HeaderText="Patente">
                                    <ItemTemplate><%# Eval("Vehiculo.Patente") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Vehiculo">
                                    <ItemTemplate><%# Eval("Vehiculo.DescripcionCompleta") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="FactorAntiguedad" HeaderText="F.Antig" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="FactorTipoVehiculo" HeaderText="F.Tipo" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="FactorZona" HeaderText="F.Zona" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="PrimaVehiculo" HeaderText="Prima" DataFormatString="{0:C2}" />
                            </Columns>
                        </asp:GridView>

                        <h6 class="mt-3">Factor cliente</h6>
                        <p class="small">
                            Edad: <asp:Literal ID="LitFEdad" runat="server" /> ·
                            Antecedentes: <asp:Literal ID="LitFAntec" runat="server" /> ·
                            Historial: <asp:Literal ID="LitFHist" runat="server" /> ·
                            <strong>Total: <asp:Literal ID="LitFTotal" runat="server" /></strong>
                        </p>

                        <h6 class="mt-3">Descuentos aplicados</h6>
                        <asp:GridView ID="GridDesc" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle">
                            <Columns>
                                <asp:TemplateField HeaderText="Codigo">
                                    <ItemTemplate><%# Eval("Descuento.Codigo") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Nombre">
                                    <ItemTemplate><%# Eval("Descuento.Nombre") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="MontoAplicado" HeaderText="Monto" DataFormatString="{0:C2}" />
                            </Columns>
                            <EmptyDataTemplate><span class="text-muted">Sin descuentos aplicados.</span></EmptyDataTemplate>
                        </asp:GridView>

                        <hr />
                        <h5 class="mb-1">
                            Prima base: <asp:Literal ID="LitPB" runat="server" /><br />
                            Total descuentos: <asp:Literal ID="LitDesc" runat="server" /><br />
                            <strong>Prima final: <asp:Literal ID="LitPF" runat="server" /></strong>
                        </h5>
                        <p class="mt-3 mb-0">
                            <a id="LinkEmitir" runat="server" class="btn btn-warning">Emitir póliza desde esta cotización</a>
                        </p>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>
    </form>
</asp:Content>
