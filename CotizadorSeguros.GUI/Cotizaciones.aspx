<%@ Page Title="Cotizaciones" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Cotizaciones.aspx.cs" Inherits="CotizadorSeguros.GUI.Cotizaciones" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="d-flex justify-content-between align-items-center mb-3">
        <h2 class="mb-0">Cotizaciones</h2>
        <% if (UsuarioTienePatente("COTIZAR")) { %>
            <a href="Cotizar.aspx" class="btn btn-primary">Nueva cotización</a>
        <% } %>
    </div>

    <form runat="server">
    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false"
                          CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id">
                <Columns>
                    <asp:BoundField DataField="NumeroCotizacion" HeaderText="Número" />
                    <asp:TemplateField HeaderText="Cliente">
                        <ItemTemplate><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Cliente.NombreCompleto"))) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Producto">
                        <ItemTemplate><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Producto.Nombre"))) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="VigenteHasta" HeaderText="Vigente hasta" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="PrimaFinal" HeaderText="Prima" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Estado">
                        <ItemTemplate><%# BadgeEstado(Eval("Estado"), Eval("VigenteHasta")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:HyperLink runat="server" CssClass="btn btn-sm btn-warning" Text="Emitir"
                                Visible='<%# PuedeEmitir(Eval("Estado"), Eval("VigenteHasta")) %>'
                                NavigateUrl='<%# "Polizas.aspx?emitir=" + Eval("Id") %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted">Sin cotizaciones.</div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
