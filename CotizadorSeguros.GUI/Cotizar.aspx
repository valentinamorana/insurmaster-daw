<%@ Page Title="Cotizar" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Cotizar.aspx.cs" Inherits="CotizadorSeguros.GUI.Cotizar" ClaveTitulo="COTIZACIONES_BTN_NUEVA" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <nav aria-label="<%: T("ARIA_RUTA_NAVEGACION") %>">
        <ol class="breadcrumb mb-1">
            <li class="breadcrumb-item"><asp:HyperLink runat="server" NavigateUrl="~/Cotizaciones.aspx" Text="Cotizaciones" data-i18n="MENU_COTIZACIONES" /></li>
            <li class="breadcrumb-item active" aria-current="page"><asp:Label runat="server" Text="Nueva cotización" data-i18n="COTIZACIONES_BTN_NUEVA" /></li>
        </ol>
    </nav>
    <h2 class="mb-3"><asp:Label runat="server" Text="Nueva cotización" data-i18n="COTIZACIONES_BTN_NUEVA" /></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <div class="row g-3">
        <div class="col-md-6">
            <div class="card">
                <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Datos" data-i18n="COTIZAR_LBL_DATOS" /></h3></div>
                <div class="card-body">
                    <div class="mb-3"><asp:Label runat="server" AssociatedControlID="DdlCliente" CssClass="form-label" Text="Cliente" data-i18n="COTIZACIONES_COL_CLIENTE" />
                        <asp:DropDownList ID="DdlCliente" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="DdlCliente_SelectedIndexChanged" />
                        <asp:RequiredFieldValidator ID="RfvCliente" runat="server" ControlToValidate="DdlCliente" InitialValue="0" ErrorMessage="Seleccione un cliente" data-i18n="COTIZAR_VAL_CLIENTE" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><asp:Label runat="server" AssociatedControlID="DdlProducto" CssClass="form-label" Text="Producto" data-i18n="COTIZACIONES_COL_PRODUCTO" />
                        <asp:DropDownList ID="DdlProducto" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvProducto" runat="server" ControlToValidate="DdlProducto" InitialValue="0" ErrorMessage="Seleccione un producto" data-i18n="COTIZAR_VAL_PRODUCTO" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><asp:Label runat="server" AssociatedControlID="DdlCobertura" CssClass="form-label" Text="Tipo de cobertura" data-i18n="COTIZAR_LBL_COBERTURA" />
                        <asp:DropDownList ID="DdlCobertura" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvCobertura" runat="server" ControlToValidate="DdlCobertura" InitialValue="0" ErrorMessage="Seleccione una cobertura" data-i18n="COTIZAR_VAL_COBERTURA" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </div>
                    <div class="mb-3"><asp:Label runat="server" AssociatedControlID="DdlVigencia" CssClass="form-label" Text="Vigencia (meses)" data-i18n="COTIZAR_LBL_VIGENCIA" />
                        <asp:DropDownList ID="DdlVigencia" runat="server" CssClass="form-select">
                            <asp:ListItem Value="6" data-i18n="COTIZAR_LBL_MESES" data-i18n-arg="6">6 meses</asp:ListItem>
                            <asp:ListItem Value="12" Selected="True" data-i18n="COTIZAR_LBL_MESES" data-i18n-arg="12">12 meses</asp:ListItem>
                            <asp:ListItem Value="24" data-i18n="COTIZAR_LBL_MESES" data-i18n-arg="24">24 meses</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <%-- Vehiculos del cliente (A-02). Con JavaScript, al cambiar el cliente los
                         trae Scripts/vehiculos-cliente.js desde VehiculosCliente.ashx sin recargar;
                         sin JavaScript (boton de noscript), o si la consulta falla, es el postback
                         de siempre. La lista la arma el servidor (ListaVehiculos) y el script con el
                         mismo marcado: checkboxes "vehiculos" con el Id. Al calcular, la BO vuelve a
                         controlar que cada vehiculo sea del cliente. --%>
                    <asp:Panel ID="PanelVehiculosCliente" runat="server" CssClass="mb-3">
                        <span class="form-label d-block" id="lblVehiculos"><asp:Label runat="server" Text="Vehiculos a asegurar (flota)" data-i18n="COTIZAR_LBL_VEHICULOS" /></span>
                        <noscript>
                            <asp:Button ID="BtnVerVehiculos" runat="server" Text="Ver vehículos del cliente" data-i18n="COTIZAR_BTN_VER_VEHICULOS"
                                CssClass="btn btn-sm btn-outline-secondary mb-2" CausesValidation="false" OnClick="BtnVerVehiculos_Click" />
                        </noscript>
                        <asp:Panel ID="PanelSinVehiculos" runat="server" CssClass="alert alert-warning">
                            <asp:Label runat="server" Text="Este cliente no tiene vehiculos cargados." data-i18n="COTIZAR_LBL_SIN_VEHICULOS" /> <asp:HyperLink ID="LinkVehiculos" runat="server" Text="Cargar vehiculos" data-i18n="COTIZAR_BTN_CARGAR_VEHICULOS" />.
                        </asp:Panel>
                        <ul id="listaVehiculos" class="lista-checks list-unstyled mb-0" role="group" aria-labelledby="lblVehiculos"><asp:Literal ID="LitVehiculos" runat="server" Mode="PassThrough" EnableViewState="false" /></ul>
                        <div id="estadoVehiculos" class="small text-muted" role="status" aria-live="polite"></div>
                        <asp:CustomValidator ID="CvalVehiculos" runat="server" OnServerValidate="CvalVehiculos_ServerValidate" ErrorMessage="Seleccione al menos un vehículo" data-i18n="COTIZAR_VAL_VEHICULOS" CssClass="text-danger" Display="Dynamic" ValidationGroup="Cotizar" />
                    </asp:Panel>
                    <div class="mb-3">
                        <span class="form-label d-block" id="lblDescuentos"><asp:Label runat="server" Text="Descuentos a aplicar (opcional)" data-i18n="COTIZAR_LBL_DESCUENTOS" /></span>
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
                        <h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Cotización" data-i18n="POLIZAS_LBL_COTIZACION" /> <asp:Literal ID="LitNumero" runat="server" /></h3>
                    </div>
                    <div class="card-body">
                        <p class="mb-1"><strong><asp:Label runat="server" Text="Cliente" data-i18n="COTIZACIONES_COL_CLIENTE" />:</strong> <asp:Literal ID="LitCliente" runat="server" /></p>
                        <p class="mb-1"><strong><asp:Label runat="server" Text="Producto" data-i18n="COTIZACIONES_COL_PRODUCTO" />:</strong> <asp:Literal ID="LitProducto" runat="server" /></p>
                        <p class="mb-1"><strong><asp:Label runat="server" Text="Cobertura" data-i18n="POLIZADETALLE_COL_COBERTURA" />:</strong> <asp:Literal ID="LitCobertura" runat="server" /></p>
                        <p class="mb-3"><strong><asp:Label runat="server" Text="Vigente hasta" data-i18n="COTIZACIONES_COL_VIGENTE" />:</strong> <asp:Literal ID="LitVigencia" runat="server" /></p>

                        <h4 class="h6 mt-3"><asp:Label runat="server" Text="Detalle por vehiculo" data-i18n="COTIZAR_LBL_DETALLE_VEH" /></h4>
                        <div class="table-responsive">
                        <asp:GridView ID="GridVeh" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle">
                            <Columns>
                                <asp:TemplateField HeaderText="Patente" AccessibleHeaderText="VEHICULOS_COL_PATENTE">
                                    <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Vehiculo.Patente") %>' /></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Vehiculo" AccessibleHeaderText="POLIZADETALLE_COL_VEHICULO">
                                    <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Vehiculo.DescripcionCompleta") %>' /></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="FactorAntiguedad" HeaderText="F.Antig" AccessibleHeaderText="COTIZAR_COL_F_ANTIG" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="FactorTipoVehiculo" HeaderText="F.Tipo" AccessibleHeaderText="COTIZAR_COL_F_TIPO" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="FactorZona" HeaderText="F.Zona" AccessibleHeaderText="COTIZAR_COL_F_ZONA" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="PrimaVehiculo" HeaderText="Prima" AccessibleHeaderText="POLIZAS_COL_PRIMA" DataFormatString="{0:C2}" />
                            </Columns>
                        </asp:GridView>
                        </div>

                        <h4 class="h6 mt-3"><asp:Label runat="server" Text="Factor cliente" data-i18n="COTIZAR_LBL_FACTOR_CLIENTE" /></h4>
                        <p class="small">
                            <asp:Label runat="server" Text="Edad" data-i18n="CLIENTES_COL_EDAD" />: <asp:Literal ID="LitFEdad" runat="server" /> ·
                            <asp:Label runat="server" Text="Antecedentes" data-i18n="COTIZAR_LBL_ANTECEDENTES" />: <asp:Literal ID="LitFAntec" runat="server" /> ·
                            <asp:Label runat="server" Text="Historial" data-i18n="COTIZAR_LBL_HISTORIAL" />: <asp:Literal ID="LitFHist" runat="server" /> ·
                            <strong><asp:Label runat="server" Text="Total" data-i18n="COTIZAR_LBL_TOTAL" />: <asp:Literal ID="LitFTotal" runat="server" /></strong>
                        </p>

                        <h4 class="h6 mt-3"><asp:Label runat="server" Text="Descuentos aplicados" data-i18n="COTIZAR_LBL_DESC_APLICADOS" /></h4>
                        <div class="table-responsive">
                        <asp:GridView ID="GridDesc" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle">
                            <Columns>
                                <asp:TemplateField HeaderText="Codigo" AccessibleHeaderText="COL_CODIGO">
                                    <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Descuento.Codigo") %>' /></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE">
                                    <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Descuento.Nombre") %>' /></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="MontoAplicado" HeaderText="Monto" AccessibleHeaderText="COTIZAR_COL_MONTO" DataFormatString="{0:C2}" />
                            </Columns>
                            <EmptyDataTemplate><span class="text-muted"><asp:Label runat="server" Text="Sin descuentos aplicados." data-i18n="COTIZAR_DESC_VACIO" /></span></EmptyDataTemplate>
                        </asp:GridView>
                        </div>

                        <hr />
                        <h4 class="h5 mb-1">
                            <asp:Label runat="server" Text="Prima base" data-i18n="COTIZAR_LBL_PRIMA_BASE" />: <asp:Literal ID="LitPB" runat="server" /><br />
                            <asp:Label runat="server" Text="Total descuentos" data-i18n="COTIZAR_LBL_TOTAL_DESC" />: <asp:Literal ID="LitDesc" runat="server" /><br />
                            <strong><asp:Label runat="server" Text="Prima final (anual)" data-i18n="COTIZAR_LBL_PRIMA_FINAL" />: <asp:Literal ID="LitPF" runat="server" /></strong>
                        </h4>
                        <p class="mb-0"><asp:Literal ID="LitTotalPeriodo" runat="server" /></p>
                        <p class="mt-3 mb-0">
                            <asp:HyperLink ID="LinkEmitir" runat="server" CssClass="btn btn-primary" Text="Emitir póliza desde esta cotización" data-i18n="COTIZAR_BTN_EMITIR" />
                        </p>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>
</asp:Content>
