<%@ Page Title="Configuración" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Configuracion.aspx.cs" Inherits="CotizadorSeguros.GUI.Configuracion" ClaveTitulo="CONFIG_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Configuración" data-i18n="CONFIG_TIT" /></h2>
        <small class="text-muted"><asp:Label runat="server" Text="Valores de seguridad del sistema. Cada cambio queda registrado en la bitácora." data-i18n="CONFIG_SUB" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert" role="status"></asp:Panel>
    <asp:ValidationSummary ID="VsConfig" runat="server" CssClass="alert alert-warning" DisplayMode="BulletList" ValidationGroup="Config"
        role="alert" />

    <asp:Panel ID="PnlConfig" runat="server" DefaultButton="BtnGuardar" CssClass="card">
        <div class="card-body row g-3">
            <asp:Repeater ID="RptParametros" runat="server" OnItemDataBound="RptParametros_ItemDataBound">
                <ItemTemplate>
                    <div class="col-12 col-md-6">
                        <asp:HiddenField ID="HfClave" runat="server" Value='<%# Eval("Clave") %>' />
                        <asp:Label ID="LblNombre" runat="server" AssociatedControlID="TxtValor" CssClass="form-label fw-semibold" />
                        <div class="input-group">
                            <asp:TextBox ID="TxtValor" runat="server" CssClass="form-control" TextMode="Number" inputmode="numeric" step="1" />
                            <span class="input-group-text"><asp:Literal ID="LitUnidad" runat="server" Mode="Encode" /></span>
                        </div>
                        <div class="form-text" id="<%# AyudaId(Container) %>"><asp:Literal ID="LitAyuda" runat="server" Mode="Encode" /></div>
                        <asp:RequiredFieldValidator ID="RfvValor" runat="server" ControlToValidate="TxtValor" ValidationGroup="Config"
                            Display="Dynamic" CssClass="text-danger small d-block" SetFocusOnError="true" />
                        <asp:RangeValidator ID="RvValor" runat="server" ControlToValidate="TxtValor" ValidationGroup="Config" Type="Integer"
                            Display="Dynamic" CssClass="text-danger small d-block" SetFocusOnError="true" />
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>
        <div class="card-footer d-flex justify-content-end gap-2">
            <asp:Button ID="BtnRestaurar" runat="server" CssClass="btn btn-outline-secondary" Text="Deshacer cambios" data-i18n="CONFIG_BTN_DESHACER"
                CausesValidation="false" OnClick="BtnRestaurar_Click" />
            <asp:Button ID="BtnGuardar" runat="server" CssClass="btn btn-primary" Text="Guardar" data-i18n="CONFIG_BTN_GUARDAR"
                ValidationGroup="Config" OnClick="BtnGuardar_Click" />
        </div>
    </asp:Panel>

    <div class="card mt-3">
        <div class="card-body d-flex flex-wrap justify-content-between align-items-center gap-3">
            <div>
                <h3 class="h6 mb-1"><asp:Label runat="server" Text="Correo" data-i18n="CORREOPRUEBA_TIT" /></h3>
                <small class="text-muted"><asp:Label runat="server" Text="Manda un correo a tu propio email para comprobar que el servidor de correo funciona." data-i18n="CORREOPRUEBA_SUB" /></small>
            </div>
            <asp:Button ID="BtnCorreoPrueba" runat="server" CssClass="btn btn-outline-secondary" Text="Enviar correo de prueba" data-i18n="CORREOPRUEBA_BTN"
                CausesValidation="false" OnClick="BtnCorreoPrueba_Click" />
        </div>
    </div>
</asp:Content>
