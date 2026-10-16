<%@ Page Title="Cotizar" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Cotizar.aspx.cs" Inherits="CotizadorSeguros.GUI.Cotizar" ClaveTitulo="COTIZACIONES_BTN_NUEVA" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <nav aria-label="breadcrumb">
        <ol class="breadcrumb mb-1">
            <li class="breadcrumb-item"><a href="Cotizaciones.aspx"><%: T("MENU_COTIZACIONES") %></a></li>
            <li class="breadcrumb-item active" aria-current="page"><%: T("COTIZACIONES_BTN_NUEVA") %></li>
        </ol>
    </nav>
    <h2 class="mb-3"><%: T("COTIZACIONES_BTN_NUEVA") %></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <div class="row g-3">
        <div class="col-md-6">
            <div class="card">
                <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("COTIZAR_LBL_DATOS") %></h3></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label" for="<%= DdlCliente.ClientID %>"><%: T("COTIZACIONES_COL_CLIENTE") %></label>
                        <asp:DropDownList ID="DdlCliente" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="DdlCliente_SelectedIndexChanged" />
                        <asp:RequiredFieldValidator ID="RfvCliente" runat="server" ControlToValidate="DdlCliente" InitialValue="0" ErrorMessage="Seleccione un cliente" data-i18n="COTIZAR_VAL_CLIENTE" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><label class="form-label" for="<%= DdlProducto.ClientID %>"><%: T("COTIZACIONES_COL_PRODUCTO") %></label>
                        <asp:DropDownList ID="DdlProducto" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvProducto" runat="server" ControlToValidate="DdlProducto" InitialValue="0" ErrorMessage="Seleccione un producto" data-i18n="COTIZAR_VAL_PRODUCTO" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><label class="form-label" for="<%= DdlCobertura.ClientID %>"><%: T("COTIZAR_LBL_COBERTURA") %></label>
                        <asp:DropDownList ID="DdlCobertura" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvCobertura" runat="server" ControlToValidate="DdlCobertura" InitialValue="0" ErrorMessage="Seleccione una cobertura" data-i18n="COTIZAR_VAL_COBERTURA" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><label class="form-label" for="<%= DdlVigencia.ClientID %>"><%: T("COTIZAR_LBL_VIGENCIA") %></label>
                        <asp:DropDownList ID="DdlVigencia" runat="server" CssClass="form-select">
                            <asp:ListItem Value="6" data-i18n="COTIZAR_LBL_MESES" data-i18n-arg="6">6 meses</asp:ListItem>
                            <asp:ListItem Value="12" Selected="True" data-i18n="COTIZAR_LBL_MESES" data-i18n-arg="12">12 meses</asp:ListItem>
                            <asp:ListItem Value="24" data-i18n="COTIZAR_LBL_MESES" data-i18n-arg="24">24 meses</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="mb-3">
                        <span class="form-label d-block" id="lblVehiculos"><%: T("COTIZAR_LBL_VEHICULOS") %></span>
                        <asp:Panel ID="PanelSinVehiculos" runat="server" CssClass="alert alert-warning" Visible="false">
                            <%: T("COTIZAR_LBL_SIN_VEHICULOS") %> <asp:HyperLink ID="LinkVehiculos" runat="server" Text="Cargar vehiculos" data-i18n="COTIZAR_BTN_CARGAR_VEHICULOS" />.
                        </asp:Panel>
                        <asp:CheckBoxList ID="ChkVehiculos" runat="server" CssClass="lista-checks list-unstyled" role="group" aria-labelledby="lblVehiculos" />
                        <asp:CustomValidator ID="CvalVehiculos" runat="server" OnServerValidate="CvalVehiculos_ServerValidate" ErrorMessage="Seleccione al menos un vehículo" data-i18n="COTIZAR_VAL_VEHICULOS" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3">
                        <span class="form-label d-block" id="lblDescuentos"><%: T("COTIZAR_LBL_DESCUENTOS") %></span>
                        <asp:CheckBoxList ID="ChkDescuentos" runat="server" CssClass="lista-checks list-unstyled" role="group" aria-labelledby="lblDescuentos" />
                    </div>
                    <asp:Button ID="BtnCotizar" runat="server" Text="Calcular cotización" data-i18n="COTIZAR_BTN_CALCULAR" CssClass="btn btn-primary" OnClick="BtnCotizar_Click" ValidationGroup="Cotizar" />
                </div>
            </div>
        </div>
        <div class="col-md-6">
            <asp:Panel ID="PanelResultado" runat="server" Visible="false">
                <div class="card border-primary">
                    <div class="card-header bg-primary text-white">
                        <h3 class="h5 card-title mb-0"><%: T("POLIZAS_LBL_COTIZACION") %> <asp:Literal ID="LitNumero" runat="server" /></h3>
                    </div>
                    <div class="card-body">
                        <p class="mb-1"><strong><%: T("COTIZACIONES_COL_CLIENTE") %>:</strong> <asp:Literal ID="LitCliente" runat="server" /></p>
                        <p class="mb-1"><strong><%: T("COTIZACIONES_COL_PRODUCTO") %>:</strong> <asp:Literal ID="LitProducto" runat="server" /></p>
                        <p class="mb-1"><strong><%: T("POLIZADETALLE_COL_COBERTURA") %>:</strong> <asp:Literal ID="LitCobertura" runat="server" /></p>
                        <p class="mb-3"><strong><%: T("COTIZACIONES_COL_VIGENTE") %>:</strong> <asp:Literal ID="LitVigencia" runat="server" /></p>

                        <h4 class="h6 mt-3"><%: T("COTIZAR_LBL_DETALLE_VEH") %></h4>
                        <asp:GridView ID="GridVeh" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle">
                            <Columns>
                                <asp:TemplateField HeaderText="Patente" AccessibleHeaderText="VEHICULOS_COL_PATENTE">
                                    <ItemTemplate><%#: Eval("Vehiculo.Patente") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Vehiculo" AccessibleHeaderText="POLIZADETALLE_COL_VEHICULO">
                                    <ItemTemplate><%#: Eval("Vehiculo.DescripcionCompleta") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="FactorAntiguedad" HeaderText="F.Antig" AccessibleHeaderText="COTIZAR_COL_F_ANTIG" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="FactorTipoVehiculo" HeaderText="F.Tipo" AccessibleHeaderText="COTIZAR_COL_F_TIPO" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="FactorZona" HeaderText="F.Zona" AccessibleHeaderText="COTIZAR_COL_F_ZONA" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="PrimaVehiculo" HeaderText="Prima" AccessibleHeaderText="POLIZAS_COL_PRIMA" DataFormatString="{0:C2}" />
                            </Columns>
                        </asp:GridView>

                        <h4 class="h6 mt-3"><%: T("COTIZAR_LBL_FACTOR_CLIENTE") %></h4>
                        <p class="small">
                            <%: T("CLIENTES_COL_EDAD") %>: <asp:Literal ID="LitFEdad" runat="server" /> ·
                            <%: T("COTIZAR_LBL_ANTECEDENTES") %>: <asp:Literal ID="LitFAntec" runat="server" /> ·
                            <%: T("COTIZAR_LBL_HISTORIAL") %>: <asp:Literal ID="LitFHist" runat="server" /> ·
                            <strong><%: T("COTIZAR_LBL_TOTAL") %>: <asp:Literal ID="LitFTotal" runat="server" /></strong>
                        </p>

                        <h4 class="h6 mt-3"><%: T("COTIZAR_LBL_DESC_APLICADOS") %></h4>
                        <asp:GridView ID="GridDesc" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle">
                            <Columns>
                                <asp:TemplateField HeaderText="Codigo" AccessibleHeaderText="COL_CODIGO">
                                    <ItemTemplate><%#: Eval("Descuento.Codigo") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE">
                                    <ItemTemplate><%#: Eval("Descuento.Nombre") %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="MontoAplicado" HeaderText="Monto" AccessibleHeaderText="COTIZAR_COL_MONTO" DataFormatString="{0:C2}" />
                            </Columns>
                            <EmptyDataTemplate><span class="text-muted"><%# T("COTIZAR_DESC_VACIO") %></span></EmptyDataTemplate>
                        </asp:GridView>

                        <hr />
                        <h4 class="h5 mb-1">
                            <%: T("COTIZAR_LBL_PRIMA_BASE") %>: <asp:Literal ID="LitPB" runat="server" /><br />
                            <%: T("COTIZAR_LBL_TOTAL_DESC") %>: <asp:Literal ID="LitDesc" runat="server" /><br />
                            <strong><%: T("COTIZAR_LBL_PRIMA_FINAL") %>: <asp:Literal ID="LitPF" runat="server" /></strong>
                        </h4>
                        <p class="mb-0"><asp:Literal ID="LitTotalPeriodo" runat="server" /></p>
                        <p class="mt-3 mb-0">
                            <a id="LinkEmitir" runat="server" class="btn btn-primary" data-i18n="COTIZAR_BTN_EMITIR">Emitir póliza desde esta cotización</a>
                        </p>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>
    </form>
</asp:Content>
