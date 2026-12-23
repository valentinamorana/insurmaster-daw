<%@ Page Title="Cambiar contraseña" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="CambiarClave.aspx.cs" Inherits="CotizadorSeguros.GUI.CambiarClave" ClaveTitulo="CAMBIARCLAVE_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="row justify-content-center">
        <div class="col-md-6 col-lg-5">
            <h2 class="mb-1"><asp:Label runat="server" Text="Cambiar contraseña" data-i18n="CAMBIARCLAVE_TIT" /></h2>
            <p class="text-muted"><asp:Label runat="server" Text="Cambiá la contraseña con la que entrás al sistema." data-i18n="CAMBIARCLAVE_SUB" /></p>

            <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>
            <asp:Panel ID="PanelObligatorio" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-warning" role="alert">
                <asp:Label runat="server" Text="Antes de seguir tenés que cambiar tu contraseña: la que tenés la eligió otra persona." data-i18n="CAMBIARCLAVE_OBLIGATORIO" />
            </asp:Panel>

            <asp:Panel ID="PanelFormulario" runat="server" DefaultButton="BtnGuardar" CssClass="card">
                <div class="card-body">
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtActual" CssClass="form-label" Text="Contraseña actual" data-i18n="CAMBIARCLAVE_LBL_ACTUAL" />
                        <asp:TextBox ID="TxtActual" runat="server" CssClass="form-control" TextMode="Password" autocomplete="current-password" />
                        <asp:RequiredFieldValidator ID="RfvActual" runat="server" ControlToValidate="TxtActual"
                            ErrorMessage="Ingresá tu contraseña actual" data-i18n="CAMBIARCLAVE_VAL_ACTUAL" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                    </div>
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtNueva" CssClass="form-label" Text="Contraseña nueva" data-i18n="CAMBIARCLAVE_LBL_NUEVA" />
                        <asp:TextBox ID="TxtNueva" runat="server" CssClass="form-control" TextMode="Password" autocomplete="new-password" />
                        <span class="form-text"><asp:Label runat="server" Text="Mínimo 8, con mayúscula, minúscula, número y símbolo." data-i18n="USUARIOS_LBL_AYUDA_CONTRASENA" /></span>
                        <asp:RequiredFieldValidator ID="RfvNueva" runat="server" ControlToValidate="TxtNueva"
                            ErrorMessage="Ingresá una contraseña" data-i18n="USUARIOS_VAL_CONTRASENA" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                        <asp:RegularExpressionValidator ID="RevNueva" runat="server" ControlToValidate="TxtNueva"
                            ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^A-Za-z0-9]).{8,}$"
                            ErrorMessage="No cumple la política de contraseñas" data-i18n="USUARIOS_VAL_CONTRASENA_POLITICA" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                    </div>
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtRepetir" CssClass="form-label" Text="Repetir contraseña nueva" data-i18n="CAMBIARCLAVE_LBL_REPETIR" />
                        <asp:TextBox ID="TxtRepetir" runat="server" CssClass="form-control" TextMode="Password" autocomplete="new-password" />
                        <asp:RequiredFieldValidator ID="RfvRepetir" runat="server" ControlToValidate="TxtRepetir"
                            ErrorMessage="Repetí la contraseña nueva" data-i18n="CAMBIARCLAVE_VAL_REPETIR" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                        <asp:CompareValidator ID="CvRepetir" runat="server" ControlToValidate="TxtRepetir" ControlToCompare="TxtNueva"
                            Operator="Equal" Type="String"
                            ErrorMessage="Las contraseñas no coinciden" data-i18n="CAMBIARCLAVE_VAL_COINCIDEN" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                    </div>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Cambiar contraseña" data-i18n="CAMBIARCLAVE_BTN_GUARDAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="ClaveForm" />
                    <asp:HyperLink ID="LnkCancelar" runat="server" NavigateUrl="~/Default.aspx" CssClass="btn btn-outline-secondary" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnSaltear" runat="server" Visible="false" Text="Saltear (solo demo)" data-i18n="CAMBIARCLAVE_BTN_SALTEAR" CssClass="btn btn-outline-secondary"
                        OnClick="BtnSaltear_Click" CausesValidation="false" />
                </div>
            </asp:Panel>
        </div>
    </div>
</asp:Content>
