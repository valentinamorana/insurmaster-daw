<%@ Page Title="Mis sesiones" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="MisSesiones.aspx.cs" Inherits="CotizadorSeguros.GUI.MisSesiones" ClaveTitulo="SESIONES_TIT_PROPIAS" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Mis sesiones" data-i18n="SESIONES_TIT_PROPIAS" /></h2>
        <small class="text-muted"><asp:Label runat="server" Text="Dónde tenés la sesión abierta. Si no reconocés alguna, cerrala y cambiá tu contraseña." data-i18n="SESIONES_SUB_PROPIAS" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-header d-flex align-items-center gap-2 py-2">
            <small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small>
            <asp:Button ID="BtnCerrarOtras" runat="server" Text="Cerrar las demás sesiones" data-i18n="SESIONES_BTN_CERRAR_OTRAS"
                CssClass="btn btn-sm btn-outline-danger icono icono-bloquear ms-auto" CausesValidation="false" OnClick="BtnCerrarOtras_Click" />
        </div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridSesiones" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                DataKeyNames="Id" OnRowCommand="GridSesiones_RowCommand">
                <Columns>
                    <asp:TemplateField HeaderText="Navegador" AccessibleHeaderText="SESIONES_COL_NAVEGADOR">
                        <ItemTemplate>
                            <asp:Literal runat="server" Mode="Encode" Text='<%# Navegador(Eval("Navegador")) %>' />
                            <asp:Label runat="server" CssClass="text-muted small" Text="(esta sesión)" data-i18n="SESIONES_LBL_ACTUAL"
                                Visible='<%# EsActual(Eval("Id")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Ip" HeaderText="IP" AccessibleHeaderText="BITACORA_COL_IP" HtmlEncode="true" ItemStyle-CssClass="celda-ip" HeaderStyle-CssClass="celda-ip" />
                    <asp:BoundField DataField="Inicio" HeaderText="Inicio" AccessibleHeaderText="SESIONES_COL_INICIO" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:BoundField DataField="UltimoAcceso" HeaderText="Último acceso" AccessibleHeaderText="USUARIOS_COL_ULTIMO_ACCESO" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-bloquear" CommandName="CerrarSesion" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Cerrar sesión" data-i18n="SESIONES_BTN_CERRAR"
                                OnClientClick='<%# ConfirmarCerrarSesion(Eval("NombreUsuario")) %>'
                                Visible='<%# !EsActual(Eval("Id")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay sesiones abiertas." data-i18n="SESIONES_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
