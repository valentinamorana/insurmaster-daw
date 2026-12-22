<%@ Page Title="Reportar un problema" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="ReportarProblema.aspx.cs" Inherits="CotizadorSeguros.GUI.ReportarProblema" ClaveTitulo="REPORTE_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfPagina" runat="server" />
    <div class="row g-4">
        <div class="col-lg-5">
            <h2 class="mb-1"><asp:Label runat="server" Text="Reportar un problema" data-i18n="REPORTE_TIT" /></h2>
            <p class="text-muted"><asp:Label runat="server" Text="Contanos qué pasó. Se adjuntan solo la página, la fecha, tu usuario y el último error de tu sesión." data-i18n="REPORTE_SUB" /></p>

            <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert" role="status"></asp:Panel>

            <asp:Panel ID="PanelFormulario" runat="server" CssClass="card">
                <div class="card-body">
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtQuePaso" CssClass="form-label" Text="¿Qué pasó?" data-i18n="REPORTE_LBL_QUE_PASO" />
                        <asp:TextBox ID="TxtQuePaso" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="4" />
                        <asp:RequiredFieldValidator ID="RfvQuePaso" runat="server" ControlToValidate="TxtQuePaso" ValidationGroup="Reporte"
                            ErrorMessage="Completá este campo." data-i18n="REPORTE_VAL_REQUERIDO" CssClass="text-danger small" Display="Dynamic" />
                        <asp:RegularExpressionValidator ID="RevQuePaso" runat="server" ControlToValidate="TxtQuePaso" ValidationGroup="Reporte"
                            ValidationExpression="^[\s\S]{1,1000}$"
                            ErrorMessage="Hasta 1000 caracteres." data-i18n="REPORTE_VAL_LARGO" CssClass="text-danger small" Display="Dynamic" />
                    </div>
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtEsperaba" CssClass="form-label" Text="¿Qué esperabas que pasara?" data-i18n="REPORTE_LBL_ESPERABA" />
                        <asp:TextBox ID="TxtEsperaba" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" />
                        <asp:RequiredFieldValidator ID="RfvEsperaba" runat="server" ControlToValidate="TxtEsperaba" ValidationGroup="Reporte"
                            ErrorMessage="Completá este campo." data-i18n="REPORTE_VAL_REQUERIDO" CssClass="text-danger small" Display="Dynamic" />
                        <asp:RegularExpressionValidator ID="RevEsperaba" runat="server" ControlToValidate="TxtEsperaba" ValidationGroup="Reporte"
                            ValidationExpression="^[\s\S]{1,1000}$"
                            ErrorMessage="Hasta 1000 caracteres." data-i18n="REPORTE_VAL_LARGO" CssClass="text-danger small" Display="Dynamic" />
                    </div>
                    <asp:Button ID="BtnEnviar" runat="server" CssClass="btn btn-primary" Text="Enviar reporte" data-i18n="REPORTE_BTN_ENVIAR"
                        ValidationGroup="Reporte" OnClick="BtnEnviar_Click" />
                </div>
            </asp:Panel>
        </div>

        <div class="col-lg-7">
            <h2 class="h4"><asp:Label runat="server" Text="Mis reportes" data-i18n="REPORTE_TIT_MIS" /></h2>
            <div class="card">
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridMisReportes" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                        DataKeyNames="Id" OnRowCommand="GridMisReportes_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Numero" HeaderText="Número" AccessibleHeaderText="INCIDENCIAS_COL_NUMERO" ItemStyle-CssClass="text-nowrap" />
                            <asp:BoundField DataField="FechaDeteccion" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:g}" ItemStyle-CssClass="text-nowrap" />
                            <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                                <ItemTemplate><asp:Label runat="server" CssClass='<%# EstadoCss(Eval("Estado")) %>' Text='<%# HttpUtility.HtmlEncode(EstadoTexto(Eval("Estado"))) %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Ver" CausesValidation="false"
                                        CommandArgument='<%# Eval("Id") %>' Text="Ver" data-i18n="INCIDENCIAS_BTN_VER" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="Todavía no reportaste problemas." data-i18n="REPORTE_VACIO" /></div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>

            <asp:Panel ID="PnlDetalle" runat="server" Visible="false" CssClass="card mt-3">
                <div class="card-header"><asp:Label ID="LblDetalleTitulo" runat="server" CssClass="fw-semibold" /></div>
                <div class="card-body">
                    <asp:Repeater ID="RptHistorial" runat="server">
                        <HeaderTemplate><ul class="list-unstyled mb-0"></HeaderTemplate>
                        <ItemTemplate>
                            <li class="mb-2">
                                <span class="text-muted small text-nowrap"><asp:Literal runat="server" Mode="Encode" Text='<%# MostrarFechaHora(Eval("Fecha")) %>' /></span>
                                <asp:Label runat="server" CssClass='<%# EstadoCss(Eval("EstadoNuevo")) %>' Text='<%# HttpUtility.HtmlEncode(EstadoTexto(Eval("EstadoNuevo"))) %>' />
                                <div><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Comentario") %>' /></div>
                            </li>
                        </ItemTemplate>
                        <FooterTemplate></ul></FooterTemplate>
                    </asp:Repeater>
                </div>
            </asp:Panel>
        </div>
    </div>
</asp:Content>
