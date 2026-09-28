<%@ Page Title="Cotizaciones" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Cotizaciones.aspx.cs" Inherits="CotizadorSeguros.GUI.Cotizaciones" ClaveTitulo="COTIZACIONES_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="d-flex justify-content-between align-items-center mb-3">
        <h2 class="mb-0"><%: T("COTIZACIONES_TIT") %></h2>
        <% if (UsuarioTienePatente("COTIZAR")) { %>
            <a href="Cotizar.aspx" class="btn btn-primary"><%: T("COTIZACIONES_BTN_NUEVA") %></a>
        <% } %>
    </div>

    <form runat="server">
    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false"
                          CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id">
                <Columns>
                    <asp:BoundField DataField="NumeroCotizacion" HeaderText="Número" AccessibleHeaderText="COTIZACIONES_COL_NUMERO" />
                    <asp:TemplateField HeaderText="Cliente" AccessibleHeaderText="COTIZACIONES_COL_CLIENTE">
                        <ItemTemplate><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Cliente.NombreCompleto"))) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Producto" AccessibleHeaderText="COTIZACIONES_COL_PRODUCTO">
                        <ItemTemplate><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Producto.Nombre"))) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="VigenteHasta" HeaderText="Vigente hasta" AccessibleHeaderText="COTIZACIONES_COL_VIGENTE" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="PrimaFinal" HeaderText="Prima" AccessibleHeaderText="COTIZACIONES_COL_PRIMA" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                        <ItemTemplate><%# BadgeEstado(Eval("Estado"), Eval("VigenteHasta")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:HyperLink runat="server" CssClass="btn btn-sm btn-warning" Text="Emitir" data-i18n="COTIZACIONES_BTN_EMITIR"
                                Visible='<%# PuedeEmitir(Eval("Estado"), Eval("VigenteHasta")) %>'
                                NavigateUrl='<%# "Polizas.aspx?emitir=" + Eval("Id") %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><%# T("COTIZACIONES_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
