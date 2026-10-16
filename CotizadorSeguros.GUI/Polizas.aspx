<%@ Page Title="Pólizas" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Polizas.aspx.cs" Inherits="CotizadorSeguros.GUI.Polizas" ClaveTitulo="POLIZAS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3"><%: T("POLIZAS_TIT") %></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <asp:Panel ID="PanelEmitir" runat="server" CssClass="card tarjeta-modulo mb-3" Visible="false">
        <div class="card-header"><strong><%: T("POLIZAS_TIT_EMITIR") %></strong></div>
        <div class="card-body">
            <p><%: T("POLIZAS_LBL_COTIZACION") %> <asp:Literal ID="LitNumeroCot" runat="server" /> — <%: T("POLIZAS_COL_CLIENTE") %> <asp:Literal ID="LitClienteCot" runat="server" />
                — <%: T("POLIZAS_COL_PRIMA") %> <asp:Literal ID="LitPrimaCot" runat="server" /></p>
            <div class="mb-3" style="max-width:300px;">
                <label class="form-label" for="<%= DdlFormaPago.ClientID %>"><%: T("POLIZAS_LBL_FORMA_PAGO") %></label>
                <asp:DropDownList ID="DdlFormaPago" runat="server" CssClass="form-select">
                    <asp:ListItem Value="CONTADO" data-i18n="FORMAPAGO_CONTADO">Contado</asp:ListItem>
                    <asp:ListItem Value="MENSUAL" data-i18n="FORMAPAGO_MENSUAL">Mensual</asp:ListItem>
                    <asp:ListItem Value="TRIMESTRAL" data-i18n="FORMAPAGO_TRIMESTRAL">Trimestral</asp:ListItem>
                    <asp:ListItem Value="SEMESTRAL" data-i18n="FORMAPAGO_SEMESTRAL">Semestral</asp:ListItem>
                    <asp:ListItem Value="ANUAL" data-i18n="FORMAPAGO_ANUAL">Anual</asp:ListItem>
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="RfvFormaPago" runat="server" ControlToValidate="DdlFormaPago"
                    InitialValue="" ErrorMessage="Seleccioná una forma de pago" data-i18n="POLIZAS_VAL_FORMA_PAGO" CssClass="text-danger" Display="Dynamic"
                    ValidationGroup="EmitirPoliza" />
            </div>
            <asp:HiddenField ID="HfCotId" runat="server" />
            <div class="d-flex flex-wrap gap-2">
                <asp:Button ID="BtnEmitir" runat="server" Text="Emitir póliza" data-i18n="POLIZAS_TIT_EMITIR" CssClass="btn btn-primary" OnClick="BtnEmitir_Click" ValidationGroup="EmitirPoliza" />
                <asp:LinkButton ID="BtnCancelarEmision" runat="server" Text="Cancelar" data-i18n="BTN_CANCELAR" CssClass="btn btn-secondary" OnClick="BtnCancelarEmision_Click" CausesValidation="false" />
            </div>
        </div>
    </asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-4">
                    <label class="form-label small mb-1" for="<%= TxtBuscar.ClientID %>"><%: T("LBL_BUSCAR") %></label>
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Número, cliente o producto" data-i18n-placeholder="POLIZAS_PH_BUSCAR" />
                </div>
                <div class="col-md-2">
                    <label class="form-label small mb-1" for="<%= DdlFiltroEstado.ClientID %>"><%: T("COL_ESTADO") %></label>
                    <asp:DropDownList ID="DdlFiltroEstado" runat="server" CssClass="form-select form-select-sm" />
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= TxtFiltroDesde.ClientID %>"><%: T("POLIZAS_LBL_FILTRO_VIGENTE_AL") %></label>
                    <asp:TextBox ID="TxtFiltroDesde" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
                </div>
                <div class="col-md-3 d-flex gap-2">
                    <asp:Button ID="BtnBuscar" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-sm btn-outline-primary"
                        CausesValidation="false" OnClick="BtnBuscar_Click" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-header d-flex justify-content-between align-items-center">
            <h3 class="h5 card-title mb-0"><%: T("POLIZAS_LBL_LISTADO") %></h3>
            <small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small>
        </div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                          DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                          AllowPaging="true" PageSize="15" OnPageIndexChanging="Grid_PageIndexChanging"
                          AllowSorting="true" OnSorting="Grid_Sorting"
                          PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="NumeroPoliza" HeaderText="Numero" AccessibleHeaderText="POLIZAS_COL_NUMERO" SortExpression="Numero" />
                    <asp:TemplateField HeaderText="Cliente" AccessibleHeaderText="POLIZAS_COL_CLIENTE" SortExpression="Cliente">
                        <ItemTemplate><%#: Eval("Cliente.NombreCompleto") %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Producto" AccessibleHeaderText="POLIZAS_COL_PRODUCTO" SortExpression="Producto">
                        <ItemTemplate><%#: Eval("Producto.Nombre") %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO" SortExpression="Estado">
                        <ItemTemplate><%#: TEnum(EstadoEfectivo(Container.DataItem)) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Prima" HeaderText="Prima" AccessibleHeaderText="POLIZAS_COL_PRIMA" DataFormatString="{0:C2}" SortExpression="Prima" />
                    <asp:BoundField DataField="FechaInicio" HeaderText="Inicio" AccessibleHeaderText="POLIZAS_COL_INICIO" DataFormatString="{0:yyyy/MM/dd}" SortExpression="Inicio" />
                    <asp:BoundField DataField="FechaFin" HeaderText="Fin" AccessibleHeaderText="POLIZAS_COL_FIN" DataFormatString="{0:yyyy/MM/dd}" SortExpression="Fin" />
                    <asp:TemplateField HeaderText="Acciones" AccessibleHeaderText="POLIZAS_COL_ACCIONES">
                        <ItemTemplate>
                            <asp:HyperLink runat="server" CssClass="btn btn-sm btn-primary"
                                NavigateUrl='<%# "PolizaDetalle.aspx?id=" + Eval("Id") %>' Text="Detalle" data-i18n="POLIZAS_BTN_DETALLE" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-secondary" CommandName="DescargarPdf"
                                CommandArgument='<%# Eval("Id") %>' Text="PDF" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><%# T("POLIZAS_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
