<%@ Control Language="C#" CodeBehind="CambiosRegistro.ascx.cs" Inherits="CotizadorSeguros.GUI.CambiosRegistro" %>
<%-- Historial de cambios de un registro (M-05): pestana del dialogo de cliente, vehiculo y usuario. --%>
<div class="table-responsive" style="max-height: 420px; overflow-y: auto;" tabindex="0">
    <asp:GridView ID="GridCambios" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle mb-0 small">
        <Columns>
            <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
            <asp:TemplateField HeaderText="Usuario" AccessibleHeaderText="CAMBIOS_COL_USUARIO">
                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Usuario(Container.DataItem) %>' /></ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="Campo" AccessibleHeaderText="CAMBIOS_COL_CAMPO">
                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Campo(Container.DataItem) %>' /></ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="Antes" AccessibleHeaderText="CAMBIOS_COL_ANTERIOR" ItemStyle-CssClass="text-break">
                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Antes(Container.DataItem) %>' /></ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="Después" AccessibleHeaderText="CAMBIOS_COL_NUEVO" ItemStyle-CssClass="text-break">
                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Despues(Container.DataItem) %>' /></ItemTemplate>
            </asp:TemplateField>
        </Columns>
        <EmptyDataTemplate><p class="text-muted p-3 mb-0"><asp:Label runat="server" Text="Sin cambios registrados." data-i18n="CAMBIOS_VACIO" /></p></EmptyDataTemplate>
    </asp:GridView>
</div>
