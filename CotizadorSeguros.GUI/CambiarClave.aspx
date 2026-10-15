<%@ Page Title="Cambiar contraseña" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="CambiarClave.aspx.cs" Inherits="CotizadorSeguros.GUI.CambiarClave" ClaveTitulo="CAMBIARCLAVE_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <div class="row justify-content-center">
        <div class="col-md-6 col-lg-5">
            <h2 class="mb-1"><%: T("CAMBIARCLAVE_TIT") %></h2>
            <p class="text-muted"><%: T("CAMBIARCLAVE_SUB") %></p>

            <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

            <asp:Panel ID="PanelFormulario" runat="server" DefaultButton="BtnGuardar" CssClass="card">
                <div class="card-body">
                    <div class="mb-3">
                        <label class="form-label" for="<%= TxtActual.ClientID %>"><%: T("CAMBIARCLAVE_LBL_ACTUAL") %></label>
                        <asp:TextBox ID="TxtActual" runat="server" CssClass="form-control" TextMode="Password" autocomplete="current-password" />
                        <asp:RequiredFieldValidator ID="RfvActual" runat="server" ControlToValidate="TxtActual"
                            ErrorMessage="Ingresá tu contraseña actual" data-i18n="CAMBIARCLAVE_VAL_ACTUAL" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label" for="<%= TxtNueva.ClientID %>"><%: T("CAMBIARCLAVE_LBL_NUEVA") %></label>
                        <asp:TextBox ID="TxtNueva" runat="server" CssClass="form-control" TextMode="Password" autocomplete="new-password" />
                        <span class="form-text"><%: T("USUARIOS_LBL_AYUDA_CONTRASENA") %></span>
                        <asp:RequiredFieldValidator ID="RfvNueva" runat="server" ControlToValidate="TxtNueva"
                            ErrorMessage="Ingresá una contraseña" data-i18n="USUARIOS_VAL_CONTRASENA" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                        <asp:RegularExpressionValidator ID="RevNueva" runat="server" ControlToValidate="TxtNueva"
                            ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$"
                            ErrorMessage="No cumple la política de contraseñas" data-i18n="USUARIOS_VAL_CONTRASENA_POLITICA" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ClaveForm" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label" for="<%= TxtRepetir.ClientID %>"><%: T("CAMBIARCLAVE_LBL_REPETIR") %></label>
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
                    <a href="Default.aspx" class="btn btn-outline-secondary"><%: T("BTN_CANCELAR") %></a>
                </div>
            </asp:Panel>
        </div>
    </div>
    </form>
</asp:Content>
