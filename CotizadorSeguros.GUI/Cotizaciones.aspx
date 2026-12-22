<%@ Page Title="Cotizaciones" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Cotizaciones.aspx.cs" Inherits="CotizadorSeguros.GUI.Cotizaciones" ClaveTitulo="COTIZACIONES_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="d-flex justify-content-between align-items-center mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Cotizaciones" data-i18n="COTIZACIONES_TIT" /></h2>
        <asp:HyperLink ID="LinkNueva" runat="server" NavigateUrl="~/Cotizar.aspx" CssClass="btn btn-primary" Text="Nueva cotización" data-i18n="COTIZACIONES_BTN_NUEVA" />
    </div>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-5">
                    <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small mb-1" Text="Buscar" data-i18n="LBL_BUSCAR" />
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Número, cliente o producto" data-i18n-placeholder="COTIZACIONES_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="DdlFiltroEstado" CssClass="form-label small mb-1" Text="Estado" data-i18n="COL_ESTADO" />
                    <asp:DropDownList ID="DdlFiltroEstado" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="Activa" Text="Activa" data-i18n="COTIZACIONES_EST_ACTIVA" />
                        <asp:ListItem Value="Vencida" Text="Vencida" data-i18n="COTIZACIONES_EST_VENCIDA" />
                        <asp:ListItem Value="Convertida" Text="Convertida" data-i18n="COTIZACIONES_EST_CONVERTIDA" />
                        <asp:ListItem Value="Cancelada" Text="Cancelada" data-i18n="COTIZACIONES_EST_CANCELADA" />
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
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false"
                          CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id"
                          AllowPaging="true" PageSize="15" OnPageIndexChanging="Grid_PageIndexChanging"
                          AllowSorting="true" OnSorting="Grid_Sorting"
                          PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="NumeroCotizacion" HeaderText="Número" AccessibleHeaderText="COTIZACIONES_COL_NUMERO" SortExpression="Numero" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                    <asp:TemplateField HeaderText="Cliente" AccessibleHeaderText="COTIZACIONES_COL_CLIENTE" SortExpression="Cliente">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Convert.ToString(Eval("Cliente.NombreCompleto")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Producto" AccessibleHeaderText="COTIZACIONES_COL_PRODUCTO" SortExpression="Producto">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Convert.ToString(Eval("Producto.Nombre")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:d}" SortExpression="Fecha" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:BoundField DataField="VigenteHasta" HeaderText="Vigente hasta" AccessibleHeaderText="COTIZACIONES_COL_VIGENTE" DataFormatString="{0:d}" SortExpression="VigenteHasta" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:BoundField DataField="PrimaFinal" HeaderText="Prima" AccessibleHeaderText="COTIZACIONES_COL_PRIMA" DataFormatString="{0:C2}" ItemStyle-CssClass="celda-monto" SortExpression="Prima" HeaderStyle-CssClass="celda-monto" />
                    <%-- Estado y Emitir van juntos y con la misma altura: en columnas
                         separadas quedaban lejos y de distinto tamano. --%>
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO" SortExpression="Estado">
                        <ItemTemplate>
                            <div class="acciones-estado">
                                <asp:Label runat="server" CssClass='<%# CssEstado(Eval("Estado"), Eval("VigenteHasta")) %>'
                                    Text='<%# System.Web.HttpUtility.HtmlEncode(TextoEstado(Eval("Estado"), Eval("VigenteHasta"))) %>' />
                                <asp:HyperLink runat="server" CssClass="btn btn-sm btn-outline-primary btn-estado" Text="Emitir" data-i18n="COTIZACIONES_BTN_EMITIR"
                                    Visible='<%# PuedeEmitir(Eval("Estado"), Eval("VigenteHasta")) %>'
                                    NavigateUrl='<%# "Polizas.aspx?emitir=" + Eval("Id") %>' />
                            </div>
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin cotizaciones." data-i18n="COTIZACIONES_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
