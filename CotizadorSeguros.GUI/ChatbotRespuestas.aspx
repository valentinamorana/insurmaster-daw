<%@ Page Title="Asistente de ayuda" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="ChatbotRespuestas.aspx.cs" Inherits="CotizadorSeguros.GUI.ChatbotRespuestas" ClaveTitulo="CHATBOTADM_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-start gap-2 mb-3">
        <div>
            <h2 class="mb-0"><asp:Label runat="server" Text="Asistente de ayuda" data-i18n="CHATBOTADM_TIT" /></h2>
            <small class="text-muted"><asp:Label runat="server" Text="Preguntas frecuentes que contesta el asistente, sus palabras clave y quién las puede ver" data-i18n="CHATBOTADM_SUB" /></small>
        </div>
        <asp:Button ID="BtnNueva" runat="server" CssClass="btn btn-primary" Text="Nueva respuesta" data-i18n="CHATBOTADM_BTN_NUEVA"
            CausesValidation="false" OnClick="BtnNueva_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridRespuestas" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                DataKeyNames="Id" OnRowCommand="GridRespuestas_RowCommand">
                <Columns>
                    <asp:TemplateField HeaderText="Pregunta" AccessibleHeaderText="CHATBOTADM_COL_PREGUNTA">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# T((string)Eval("Pregunta")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="PalabrasClave" HeaderText="Palabras clave" AccessibleHeaderText="CHATBOTADM_COL_PALABRAS" HtmlEncode="true" ItemStyle-CssClass="small text-muted" />
                    <asp:TemplateField HeaderText="Patente requerida" AccessibleHeaderText="CHATBOTADM_COL_PATENTE">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# PatenteTexto(Eval("PatenteRequerida")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                        <ItemTemplate>
                            <asp:Label runat="server" CssClass='<%# (bool)Eval("Activo") ? "badge bg-success" : "badge bg-secondary" %>'
                                Text='<%# HttpUtility.HtmlEncode(T((bool)Eval("Activo") ? "LBL_ACTIVO" : "LBL_INACTIVO")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" CommandName="Editar" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="Todavía no hay respuestas." data-i18n="CHATBOTADM_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta / edicion ---------- --%>
    <div class="modal fade" id="modalRespuesta" tabindex="-1" aria-labelledby="tituloRespuesta" aria-hidden="true">
        <div class="modal-dialog modal-lg modal-dialog-centered modal-dialog-scrollable">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloRespuesta" runat="server" ClientIDMode="Static" Text="Nueva respuesta" data-i18n="CHATBOTADM_TIT_NUEVA" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelError" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <asp:Panel ID="PnlCodigo" runat="server" CssClass="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtCodigo" CssClass="form-label" Text="Código" data-i18n="CHATBOTADM_LBL_CODIGO" />
                            <asp:TextBox ID="TxtCodigo" runat="server" MaxLength="40" CssClass="form-control" />
                            <div class="form-text"><asp:Label runat="server" Text="Identifica la respuesta (letras, números y guiones bajos). No se puede cambiar después." data-i18n="CHATBOTADM_AYUDA_CODIGO" /></div>
                            <asp:RequiredFieldValidator ID="RfvCodigo" runat="server" ControlToValidate="TxtCodigo" ValidationGroup="Respuesta"
                                ErrorMessage="Completá este campo." data-i18n="CHATBOTADM_VAL_REQUERIDO" CssClass="text-danger small" Display="Dynamic" />
                            <asp:RegularExpressionValidator ID="RevCodigo" runat="server" ControlToValidate="TxtCodigo" ValidationGroup="Respuesta"
                                ValidationExpression="^[A-Za-z0-9_]{1,40}$"
                                ErrorMessage="Usá solo letras, números y guiones bajos (hasta 40)." data-i18n="CHATBOTADM_VAL_CODIGO" CssClass="text-danger small" Display="Dynamic" />
                        </asp:Panel>
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="DdlPatente" CssClass="form-label" Text="Patente requerida" data-i18n="CHATBOTADM_COL_PATENTE" />
                            <asp:DropDownList ID="DdlPatente" runat="server" CssClass="form-select" />
                        </div>
                        <div class="col-12">
                            <asp:Label runat="server" AssociatedControlID="TxtPalabras" CssClass="form-label" Text="Palabras clave" data-i18n="CHATBOTADM_COL_PALABRAS" />
                            <asp:TextBox ID="TxtPalabras" runat="server" MaxLength="400" CssClass="form-control" />
                            <div class="form-text"><asp:Label runat="server" Text="Separadas por coma, en español y en inglés. Gana la respuesta con más palabras encontradas en la pregunta." data-i18n="CHATBOTADM_AYUDA_PALABRAS" /></div>
                            <asp:RequiredFieldValidator ID="RfvPalabras" runat="server" ControlToValidate="TxtPalabras" ValidationGroup="Respuesta"
                                ErrorMessage="Completá este campo." data-i18n="CHATBOTADM_VAL_REQUERIDO" CssClass="text-danger small" Display="Dynamic" />
                        </div>
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtPreguntaEs" CssClass="form-label" Text="Pregunta (español)" data-i18n="CHATBOTADM_LBL_PREGUNTA_ES" />
                            <asp:TextBox ID="TxtPreguntaEs" runat="server" MaxLength="490" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPreguntaEs" runat="server" ControlToValidate="TxtPreguntaEs" ValidationGroup="Respuesta"
                                ErrorMessage="Completá este campo." data-i18n="CHATBOTADM_VAL_REQUERIDO" CssClass="text-danger small" Display="Dynamic" />
                        </div>
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtPreguntaEn" CssClass="form-label" Text="Pregunta (inglés)" data-i18n="CHATBOTADM_LBL_PREGUNTA_EN" />
                            <asp:TextBox ID="TxtPreguntaEn" runat="server" MaxLength="490" CssClass="form-control" />
                        </div>
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtRespuestaEs" CssClass="form-label" Text="Respuesta (español)" data-i18n="CHATBOTADM_LBL_RESPUESTA_ES" />
                            <asp:TextBox ID="TxtRespuestaEs" runat="server" TextMode="MultiLine" Rows="5" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvRespuestaEs" runat="server" ControlToValidate="TxtRespuestaEs" ValidationGroup="Respuesta"
                                ErrorMessage="Completá este campo." data-i18n="CHATBOTADM_VAL_REQUERIDO" CssClass="text-danger small" Display="Dynamic" />
                        </div>
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtRespuestaEn" CssClass="form-label" Text="Respuesta (inglés)" data-i18n="CHATBOTADM_LBL_RESPUESTA_EN" />
                            <asp:TextBox ID="TxtRespuestaEn" runat="server" TextMode="MultiLine" Rows="5" CssClass="form-control" />
                        </div>
                        <div class="col-12">
                            <asp:CheckBox ID="ChkActiva" runat="server" CssClass="form-check" Text="Activa" data-i18n="CHATBOTADM_LBL_ACTIVA" Checked="true" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardar" runat="server" Text="Guardar" data-i18n="CHATBOTADM_BTN_GUARDAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="Respuesta" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
