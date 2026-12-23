<%@ Page Title="Historial de cambios" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="HistorialCambios.aspx.cs" Inherits="CotizadorSeguros.GUI.HistorialCambios" ClaveTitulo="CAMBIOS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Historial de cambios" data-i18n="CAMBIOS_TIT" /></h2>
        <small class="text-muted"><asp:Label runat="server" Text="Qué valor tenía y cuál tiene cada campo modificado de clientes, vehículos, usuarios, catálogos y configuración. Las contraseñas no se registran." data-i18n="CAMBIOS_SUB" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert" role="status"></asp:Panel>

    <asp:Panel ID="PnlFiltros" runat="server" DefaultButton="BtnFiltrar" CssClass="card mb-3">
        <div class="card-body row g-2 align-items-end">
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="DdlTabla" CssClass="form-label small" Text="Tabla" data-i18n="CAMBIOS_COL_TABLA" />
                <asp:DropDownList ID="DdlTabla" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="DdlUsuario" CssClass="form-label small" Text="Usuario" data-i18n="CAMBIOS_COL_USUARIO" />
                <asp:DropDownList ID="DdlUsuario" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="TxtDesde" CssClass="form-label small" Text="Desde" data-i18n="SEGUSR_LBL_DESDE" />
                <asp:TextBox ID="TxtDesde" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="TxtHasta" CssClass="form-label small" Text="Hasta" data-i18n="SEGUSR_LBL_HASTA" />
                <asp:TextBox ID="TxtHasta" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-12 col-md-4 d-flex gap-2">
                <asp:Button ID="BtnFiltrar" runat="server" CssClass="btn btn-sm btn-primary" Text="Filtrar" data-i18n="BITACORA_BTN_FILTRAR"
                    CausesValidation="false" OnClick="BtnFiltrar_Click" />
                <asp:Button ID="BtnLimpiar" runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Limpiar" data-i18n="BTN_LIMPIAR"
                    CausesValidation="false" OnClick="BtnLimpiar_Click" />
                <asp:Button ID="BtnPdf" runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Descargar PDF" data-i18n="BITACORA_BTN_PDF"
                    CausesValidation="false" OnClick="BtnPdf_Click" />
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotal" runat="server" Mode="Encode" /></small></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridCambios" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0 small"
                AllowPaging="true" AllowCustomPaging="true" PageSize="50" OnPageIndexChanging="GridCambios_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:G}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="Usuario" AccessibleHeaderText="CAMBIOS_COL_USUARIO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Usuario(Container.DataItem) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Tabla" AccessibleHeaderText="CAMBIOS_COL_TABLA">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Tabla(Container.DataItem) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="RegistroId" HeaderText="Registro" AccessibleHeaderText="CAMBIOS_COL_REGISTRO" DataFormatString="#{0}" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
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
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="Sin cambios registrados." data-i18n="CAMBIOS_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
