<%@ Page Title="Seguridad de usuarios" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="SeguridadUsuarios.aspx.cs" Inherits="CotizadorSeguros.GUI.SeguridadUsuarios" ClaveTitulo="SEGUSR_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfUsuarioBloquear" runat="server" Value="0" />
    <asp:HiddenField ID="HfUsuarioDobleFactor" runat="server" Value="0" />

    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Seguridad de usuarios" data-i18n="SEGUSR_TIT" /></h2>
        <small class="text-muted"><asp:Label runat="server" Text="Bloqueo de cuentas, intentos de login y actividad sospechosa" data-i18n="SEGUSR_SUB" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <%-- Pestanas: cada una es un postback que cambia la vista del MultiView. --%>
    <ul class="nav nav-tabs mb-3">
        <li class="nav-item"><asp:LinkButton ID="TabUsuarios" runat="server" CssClass="nav-link" CausesValidation="false"
            CommandArgument="0" OnClick="Tab_Click" Text="Usuarios" data-i18n="SEGUSR_TAB_USUARIOS" /></li>
        <li class="nav-item"><asp:LinkButton ID="TabIntentos" runat="server" CssClass="nav-link" CausesValidation="false"
            CommandArgument="1" OnClick="Tab_Click" Text="Intentos de login" data-i18n="SEGUSR_TAB_INTENTOS" /></li>
        <li class="nav-item"><asp:LinkButton ID="TabIps" runat="server" CssClass="nav-link" CausesValidation="false"
            CommandArgument="2" OnClick="Tab_Click" Text="IP bloqueadas" data-i18n="SEGUSR_TAB_IPS" /></li>
        <li class="nav-item"><asp:LinkButton ID="TabSesiones" runat="server" CssClass="nav-link" CausesValidation="false"
            CommandArgument="3" OnClick="Tab_Click" Text="Sesiones activas" data-i18n="SEGUSR_TAB_SESIONES" /></li>
    </ul>

    <asp:MultiView ID="Vistas" runat="server" ActiveViewIndex="0">
        <%-- ================= Usuarios (RF-01) ================= --%>
        <asp:View ID="VistaUsuarios" runat="server">
            <div class="card">
                <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotalUsuarios" runat="server" /></small></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridUsuarios" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                        DataKeyNames="Id" OnRowCommand="GridUsuarios_RowCommand"
                        AllowPaging="true" PageSize="15" OnPageIndexChanging="GridUsuarios_PageIndexChanging"
                        AllowSorting="true" OnSorting="GridUsuarios_Sorting"
                        PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                        <Columns>
                            <asp:TemplateField HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO" SortExpression="Usuario">
                                <ItemTemplate>
                                    <span class="fw-semibold"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("NombreUsuario") %>' /></span>
                                    <asp:Label runat="server" CssClass="text-muted small" Text="(vos)" data-i18n="SEGUSR_LBL_PROPIO"
                                        Visible='<%# EsPropio(Eval("Id")) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Rol" AccessibleHeaderText="SEGUSR_COL_ROL">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Roles(Container.DataItem) %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO" SortExpression="Estado">
                                <ItemTemplate>
                                    <asp:Label runat="server" CssClass='<%# EstadoCss(Container.DataItem) %>' Text='<%# EstadoTexto(Container.DataItem) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Doble factor" AccessibleHeaderText="SEGUSR_COL_DOBLEFACTOR">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# DobleFactorTexto(Container.DataItem) %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="IntentosFallidos" HeaderText="Intentos fallidos" AccessibleHeaderText="SEGUSR_COL_INTENTOS" SortExpression="Intentos" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                            <asp:BoundField DataField="UltimoAcceso" HeaderText="Último acceso" AccessibleHeaderText="USUARIOS_COL_ULTIMO_ACCESO" DataFormatString="{0:g}" SortExpression="UltimoAcceso" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                            <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-bloquear" CommandName="Bloquear" CausesValidation="false"
                                        CommandArgument='<%# Eval("Id") %>' Text="Bloquear" data-i18n="SEGUSR_BTN_BLOQUEAR"
                                        Visible='<%# !(bool)Eval("BloqueoManual") && !EsPropio(Eval("Id")) %>' />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-desbloquear" CommandName="Desbloquear" CausesValidation="false"
                                        CommandArgument='<%# Eval("Id") %>' Text="Desbloquear" data-i18n="SEGUSR_BTN_DESBLOQUEAR"
                                        OnClientClick='<%# ConfirmarDesbloqueo(Eval("NombreUsuario")) %>'
                                        Visible='<%# (bool)Eval("Bloqueado") %>' />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-desbloquear" CommandName="ReiniciarDobleFactor" CausesValidation="false"
                                        CommandArgument='<%# Eval("Id") %>' Text="Reiniciar doble factor" data-i18n="SEGUSR_BTN_REINICIAR_DF"
                                        Visible='<%# TieneDobleFactor(Eval("Id")) && !EsPropio(Eval("Id")) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="Todavía no hay usuarios." data-i18n="USUARIOS_VACIO" /></div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </asp:View>

        <%-- ================= Intentos de login (RF-02) ================= --%>
        <asp:View ID="VistaIntentos" runat="server">
            <asp:Panel runat="server" DefaultButton="BtnFiltrarIntentos" CssClass="card mb-3">
                <div class="card-body">
                    <div class="row g-3">
                        <div class="col-md-3">
                            <asp:Label runat="server" AssociatedControlID="DdlIntUsuario" CssClass="form-label" Text="Usuario" data-i18n="SEGUSR_LBL_FILTRO_USUARIO" />
                            <asp:DropDownList ID="DdlIntUsuario" runat="server" CssClass="form-select" />
                        </div>
                        <div class="col-md-2">
                            <asp:Label runat="server" AssociatedControlID="DdlIntResultado" CssClass="form-label" Text="Resultado" data-i18n="SEGUSR_LBL_FILTRO_RESULTADO" />
                            <asp:DropDownList ID="DdlIntResultado" runat="server" CssClass="form-select">
                                <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                                <asp:ListItem Value="1" Text="Exitoso" data-i18n="SEGUSR_LBL_EXITOSO" />
                                <asp:ListItem Value="0" Text="Fallido" data-i18n="SEGUSR_LBL_FALLIDO" />
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-3">
                            <asp:Label runat="server" AssociatedControlID="DdlIntMotivo" CssClass="form-label" Text="Motivo" data-i18n="SEGUSR_LBL_FILTRO_MOTIVO" />
                            <asp:DropDownList ID="DdlIntMotivo" runat="server" CssClass="form-select" />
                        </div>
                        <div class="col-md-2">
                            <asp:Label runat="server" AssociatedControlID="TxtIntDesde" CssClass="form-label" Text="Desde" data-i18n="SEGUSR_LBL_DESDE" />
                            <asp:TextBox ID="TxtIntDesde" runat="server" CssClass="form-control" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
                        </div>
                        <div class="col-md-2">
                            <asp:Label runat="server" AssociatedControlID="TxtIntHasta" CssClass="form-label" Text="Hasta" data-i18n="SEGUSR_LBL_HASTA" />
                            <asp:TextBox ID="TxtIntHasta" runat="server" CssClass="form-control" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
                            <asp:CustomValidator ID="CvalIntRango" runat="server" OnServerValidate="CvalIntRango_ServerValidate"
                                ErrorMessage="Fecha inválida (aaaa/mm/dd)" data-i18n="SEGUSR_VAL_FECHA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="Intentos" />
                        </div>
                        <div class="col-12 d-flex gap-2">
                            <asp:Button ID="BtnFiltrarIntentos" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-primary"
                                OnClick="BtnFiltrarIntentos_Click" ValidationGroup="Intentos" />
                            <asp:Button ID="BtnLimpiarIntentos" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-outline-secondary"
                                OnClick="BtnLimpiarIntentos_Click" CausesValidation="false" />
                            <asp:Button ID="BtnPdfIntentos" runat="server" Text="Exportar PDF" data-i18n="SEGUSR_BTN_EXPORTAR_PDF" CssClass="btn btn-outline-primary ms-auto"
                                OnClick="BtnPdfIntentos_Click" ValidationGroup="Intentos" />
                        </div>
                    </div>
                </div>
            </asp:Panel>

            <div class="card mb-3">
                <div class="card-header"><h3 class="h6 card-title mb-0"><asp:Label runat="server" Text="Totales por usuario" data-i18n="SEGUSR_TIT_TOTALES" /></h3></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridTotales" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle mb-0">
                        <Columns>
                            <asp:TemplateField HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# NombreTotal(Container.DataItem) %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Total" HeaderText="Total" AccessibleHeaderText="SEGUSR_COL_TOTAL" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                            <asp:BoundField DataField="Exitosos" HeaderText="Exitosos" AccessibleHeaderText="SEGUSR_COL_EXITOSOS" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                            <asp:BoundField DataField="Fallidos" HeaderText="Fallidos" AccessibleHeaderText="SEGUSR_COL_FALLIDOS" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                            <asp:BoundField DataField="UltimoIntento" HeaderText="Último intento" AccessibleHeaderText="SEGUSR_COL_ULTIMO" DataFormatString="{0:G}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-center text-muted"><asp:Label runat="server" Text="No hay intentos." data-i18n="SEGUSR_INTENTOS_VACIO" /></div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>

            <div class="card">
                <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotalIntentos" runat="server" /></small></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridIntentos" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0 small"
                        AllowPaging="true" AllowCustomPaging="true" PageSize="50" OnPageIndexChanging="GridIntentos_PageIndexChanging"
                        PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast" DataKeyNames="Id">
                        <Columns>
                            <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:G}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                            <asp:BoundField DataField="NombreIngresado" HeaderText="Nombre ingresado" AccessibleHeaderText="SEGUSR_COL_NOMBRE_INGRESADO" HtmlEncode="true" />
                            <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO" HtmlEncode="true" />
                            <asp:TemplateField HeaderText="Resultado" AccessibleHeaderText="SEGUSR_COL_RESULTADO">
                                <ItemTemplate>
                                    <asp:Label runat="server" CssClass='<%# EstadoIntento(Eval("Exitoso")) %>'
                                        Text='<%# HttpUtility.HtmlEncode(T((bool)Eval("Exitoso") ? "SEGUSR_LBL_EXITOSO" : "SEGUSR_LBL_FALLIDO")) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Motivo" AccessibleHeaderText="SEGUSR_COL_MOTIVO" ItemStyle-CssClass="celda-descripcion" HeaderStyle-CssClass="celda-descripcion">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# MotivoIntento(Container.DataItem) %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Ip" HeaderText="IP" AccessibleHeaderText="BITACORA_COL_IP" HtmlEncode="true" ItemStyle-CssClass="celda-ip" HeaderStyle-CssClass="celda-ip" />
                        </Columns>
                        <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay intentos." data-i18n="SEGUSR_INTENTOS_VACIO" /></div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </asp:View>

        <%-- ================= IP bloqueadas (RF-03) ================= --%>
        <asp:View ID="VistaIps" runat="server">
            <p class="text-muted small"><asp:Label ID="LblAyudaIps" runat="server" Text="Una IP se bloquea sola cuando falla muchas veces contra varios usuarios en pocos minutos. Se listan los bloqueos vigentes y los de los últimos 7 días." data-i18n="SEGUSR_AYUDA_IPS" /></p>
            <div class="card">
                <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotalIps" runat="server" /></small></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridIps" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                        DataKeyNames="Id" OnRowCommand="GridIps_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Ip" HeaderText="IP" AccessibleHeaderText="BITACORA_COL_IP" HtmlEncode="true" ItemStyle-CssClass="celda-ip" HeaderStyle-CssClass="celda-ip" />
                            <asp:BoundField DataField="Desde" HeaderText="Desde" AccessibleHeaderText="SEGUSR_LBL_DESDE" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                            <asp:BoundField DataField="Hasta" HeaderText="Hasta" AccessibleHeaderText="SEGUSR_LBL_HASTA" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                            <asp:BoundField DataField="Motivo" HeaderText="Motivo" AccessibleHeaderText="SEGUSR_COL_MOTIVO" HtmlEncode="true" ItemStyle-CssClass="celda-descripcion" HeaderStyle-CssClass="celda-descripcion" />
                            <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                                <ItemTemplate>
                                    <asp:Label runat="server" CssClass='<%# CssBloqueoIp(Container.DataItem) %>'
                                        Text='<%# HttpUtility.HtmlEncode(EstadoIp(Container.DataItem)) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-desbloquear" CommandName="Levantar" CausesValidation="false"
                                        CommandArgument='<%# Eval("Id") %>' Text="Levantar bloqueo" data-i18n="SEGUSR_BTN_LEVANTAR_IP"
                                        OnClientClick='<%# ConfirmarLevantarIp(Eval("Ip")) %>'
                                        Visible='<%# Vigente(Container.DataItem) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay IP bloqueadas." data-i18n="SEGUSR_IPS_VACIO" /></div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </asp:View>

        <%-- ================= Sesiones activas (M-06) ================= --%>
        <asp:View ID="VistaSesiones" runat="server">
            <p class="text-muted small"><asp:Label runat="server" Text="Sesiones abiertas en este momento. Al cerrar una, ese usuario queda afuera en su próximo pedido." data-i18n="SESIONES_AYUDA_WEBMASTER" /></p>
            <div class="card">
                <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotalSesiones" runat="server" /></small></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridSesiones" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                        DataKeyNames="Id" OnRowCommand="GridSesiones_RowCommand"
                        AllowPaging="true" PageSize="20" OnPageIndexChanging="GridSesiones_PageIndexChanging"
                        PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                        <Columns>
                            <asp:TemplateField HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO">
                                <ItemTemplate>
                                    <span class="fw-semibold"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("NombreUsuario") %>' /></span>
                                    <asp:Label runat="server" CssClass="text-muted small" Text="(esta sesión)" data-i18n="SESIONES_LBL_ACTUAL"
                                        Visible='<%# EsSesionActual(Eval("Id")) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Ip" HeaderText="IP" AccessibleHeaderText="BITACORA_COL_IP" HtmlEncode="true" ItemStyle-CssClass="celda-ip" HeaderStyle-CssClass="celda-ip" />
                            <asp:TemplateField HeaderText="Navegador" AccessibleHeaderText="SESIONES_COL_NAVEGADOR">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Navegador(Eval("Navegador")) %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Inicio" HeaderText="Inicio" AccessibleHeaderText="SESIONES_COL_INICIO" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                            <asp:BoundField DataField="UltimoAcceso" HeaderText="Último acceso" AccessibleHeaderText="USUARIOS_COL_ULTIMO_ACCESO" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                            <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-bloquear" CommandName="CerrarSesion" CausesValidation="false"
                                        CommandArgument='<%# Eval("Id") %>' Text="Cerrar sesión" data-i18n="SESIONES_BTN_CERRAR"
                                        OnClientClick='<%# ConfirmarCerrarSesion(Eval("NombreUsuario")) %>'
                                        Visible='<%# !EsSesionActual(Eval("Id")) %>' />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-bloquear" CommandName="CerrarTodas" CausesValidation="false"
                                        CommandArgument='<%# Eval("UsuarioId") %>' Text="Cerrar todas las sesiones de este usuario" data-i18n="SESIONES_BTN_CERRAR_TODAS"
                                        OnClientClick='<%# ConfirmarCerrarTodas(Eval("NombreUsuario")) %>'
                                        Visible='<%# !EsPropio(Eval("UsuarioId")) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay sesiones abiertas." data-i18n="SESIONES_VACIO" /></div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </asp:View>
    </asp:MultiView>

    <%-- ---------- Bloquear: pide el motivo ---------- --%>
    <div class="modal fade" id="modalBloquear" tabindex="-1" aria-labelledby="tituloBloquear" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloBloquear" runat="server" ClientIDMode="Static" Text="Bloquear" data-i18n="SEGUSR_TIT_BLOQUEAR" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorBloquear" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <p class="small text-muted"><asp:Label runat="server" Text="La cuenta queda bloqueada hasta que la desbloquee un webmaster." data-i18n="SEGUSR_AYUDA_BLOQUEAR" /></p>
                    <asp:Label runat="server" AssociatedControlID="TxtMotivo" CssClass="form-label" Text="Motivo" data-i18n="SEGUSR_LBL_MOTIVO" />
                    <asp:TextBox ID="TxtMotivo" runat="server" TextMode="MultiLine" Rows="3" MaxLength="200" CssClass="form-control" />
                    <asp:RequiredFieldValidator ID="RfvMotivo" runat="server" ControlToValidate="TxtMotivo"
                        ErrorMessage="Ingresá el motivo del bloqueo" data-i18n="SEGUSR_VAL_MOTIVO" CssClass="text-danger small" Display="Dynamic"
                        ValidationGroup="Bloquear" />
                    <%-- MaxLength no limita un TextBox multilinea: el largo se controla aca y en la BO. --%>
                    <asp:RegularExpressionValidator ID="RevMotivo" runat="server" ControlToValidate="TxtMotivo"
                        ValidationExpression="^[\s\S]{1,200}$"
                        ErrorMessage="El motivo admite hasta 200 caracteres" data-i18n="SEGUSR_VAL_MOTIVO_LARGO" CssClass="text-danger small" Display="Dynamic"
                        ValidationGroup="Bloquear" />
                    <div class="form-check mt-3">
                        <input type="checkbox" class="form-check-input" id="chkConfirmarBloqueo" />
                        <label class="form-check-label" for="chkConfirmarBloqueo"><asp:Label runat="server" Text="Revisé los datos y quiero continuar" data-i18n="CONFIRMAR_CASILLA" /></label>
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-outline-secondary" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnConfirmarBloqueo" runat="server" Text="Bloquear cuenta" data-i18n="SEGUSR_BTN_CONFIRMAR_BLOQUEO" CssClass="btn btn-outline-danger" data-im-requiere="chkConfirmarBloqueo"
                        OnClick="BtnConfirmarBloqueo_Click" ValidationGroup="Bloquear" />
                </div>
            </div>
        </div>
    </div>
    <%-- ---------- Reiniciar el doble factor (M-02): pide el motivo ---------- --%>
    <div class="modal fade" id="modalReiniciarDf" tabindex="-1" aria-labelledby="tituloReiniciarDf" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloReiniciarDf" runat="server" ClientIDMode="Static" Text="Reiniciar doble factor" data-i18n="SEGUSR_TIT_REINICIAR_DF" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorReiniciarDf" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <p class="small text-muted"><asp:Label runat="server" Text="Se borran su clave y sus códigos de recuperación y se cierran sus sesiones. En el próximo inicio de sesión vuelve a configurar la app." data-i18n="SEGUSR_AYUDA_REINICIAR_DF" /></p>
                    <asp:Label runat="server" AssociatedControlID="TxtMotivoDf" CssClass="form-label" Text="Motivo" data-i18n="SEGUSR_LBL_MOTIVO" />
                    <asp:TextBox ID="TxtMotivoDf" runat="server" TextMode="MultiLine" Rows="3" MaxLength="200" CssClass="form-control" />
                    <asp:RequiredFieldValidator ID="RfvMotivoDf" runat="server" ControlToValidate="TxtMotivoDf"
                        ErrorMessage="Ingresá el motivo" data-i18n="SEGUSR_VAL_MOTIVO_DF" CssClass="text-danger small" Display="Dynamic"
                        ValidationGroup="ReiniciarDf" />
                    <asp:RegularExpressionValidator ID="RevMotivoDf" runat="server" ControlToValidate="TxtMotivoDf"
                        ValidationExpression="^[\s\S]{1,200}$"
                        ErrorMessage="El motivo admite hasta 200 caracteres" data-i18n="SEGUSR_VAL_MOTIVO_LARGO" CssClass="text-danger small" Display="Dynamic"
                        ValidationGroup="ReiniciarDf" />
                    <div class="form-check mt-3">
                        <input type="checkbox" class="form-check-input" id="chkConfirmarReiniciarDf" />
                        <label class="form-check-label" for="chkConfirmarReiniciarDf"><asp:Label runat="server" Text="Revisé los datos y quiero continuar" data-i18n="CONFIRMAR_CASILLA" /></label>
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-outline-secondary" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnConfirmarReiniciarDf" runat="server" Text="Reiniciar doble factor" data-i18n="SEGUSR_BTN_REINICIAR_DF" CssClass="btn btn-outline-danger" data-im-requiere="chkConfirmarReiniciarDf"
                        OnClick="BtnConfirmarReiniciarDf_Click" ValidationGroup="ReiniciarDf" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
