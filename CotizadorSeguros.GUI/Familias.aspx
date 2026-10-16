<%@ Page Title="Familias" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Familias.aspx.cs" Inherits="CotizadorSeguros.GUI.Familias" ClaveTitulo="FAMILIAS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><%: T("FAMILIAS_TIT") %></h2>
            <small class="text-muted"><%: T("FAMILIAS_SUB") %></small>
        </div>
        <asp:Button ID="BtnNueva" runat="server" Text="Nueva familia" data-i18n="FAMILIAS_BTN_NUEVA" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNueva_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-5">
                    <label class="form-label small mb-1" for="<%= TxtBuscar.ClientID %>"><%: T("LBL_BUSCAR") %></label>
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Nombre de familia o código de permiso" data-i18n-placeholder="FAMILIAS_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= DdlFiltroOrigen.ClientID %>"><%: T("FAMILIAS_COL_ORIGEN") %></label>
                    <asp:DropDownList ID="DdlFiltroOrigen" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="S" Text="Sistema" data-i18n="FAMILIAS_LBL_SISTEMA" />
                        <asp:ListItem Value="P" Text="Propia" data-i18n="FAMILIAS_LBL_PROPIA" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-4 d-flex gap-2">
                    <asp:Button ID="BtnBuscar" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-sm btn-outline-primary"
                        CausesValidation="false" OnClick="BtnBuscar_Click" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                AllowPaging="true" PageSize="10" OnPageIndexChanging="Grid_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:TemplateField HeaderText="Familia" AccessibleHeaderText="FAMILIAS_COL_FAMILIA">
                        <ItemTemplate><%#: TComponente((CotizadorSeguros.Entity.Componente)Container.DataItem) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Contenido" AccessibleHeaderText="FAMILIAS_COL_CONTENIDO">
                        <ItemTemplate>
                            <span class="text-muted"><%# T("FAMILIAS_LBL_COMPONENTES", Eval("CantidadComponentes")) %></span>
                            <span class="mx-1 text-muted">·</span>
                            <span class="badge bg-primary-subtle text-primary-emphasis border border-primary-subtle">
                                <%# T("FAMILIAS_LBL_PERMISOS", Eval("CantidadPatentes")) %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Origen" AccessibleHeaderText="FAMILIAS_COL_ORIGEN">
                        <ItemTemplate>
                            <span class='<%# (bool)Eval("EsSistema") ? "badge bg-secondary" : "badge bg-light text-dark border" %>'>
                                <%#: (bool)Eval("EsSistema") ? T("FAMILIAS_LBL_SISTEMA") : T("FAMILIAS_LBL_PROPIA") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Baja" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                Visible='<%# !(bool)Eval("EsSistema") %>'
                                OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><%# T("FAMILIAS_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalFamilia" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloModal" runat="server" data-i18n="FAMILIAS_TIT_NUEVA">Nueva familia</h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="mb-0">
                        <label class="form-label" for="<%= TxtNombre.ClientID %>"><%: T("COL_NOMBRE") %></label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" placeholder="Auditor" data-i18n-placeholder="FAMILIAS_PH_NOMBRE" />
                        <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                            ErrorMessage="Ingresá un nombre" data-i18n="FAMILIAS_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FamiliaForm" />
                    </div>

                    <%-- El contenido solo se edita sobre una familia que ya existe:
                         en el alta todavia no hay a que colgar los componentes. --%>
                    <asp:Panel ID="PanelContenido" runat="server" Visible="false">
                        <hr class="my-3" />

                        <div class="row g-4">
                            <div class="col-md-6">
                                <h3 class="h6 text-uppercase text-muted small fw-semibold"><%: T("FAMILIAS_LBL_PATENTES") %></h3>
                                <div class="border rounded p-2" style="max-height: 240px; overflow-y: auto;">
                                    <asp:CheckBoxList ID="ChkPatentes" runat="server" CssClass="lista-checks mb-0" />
                                </div>
                            </div>
                            <div class="col-md-6">
                                <h3 class="h6 text-uppercase text-muted small fw-semibold"><%: T("FAMILIAS_TIT") %></h3>
                                <div class="border rounded p-2" style="max-height: 240px; overflow-y: auto;">
                                    <asp:CheckBoxList ID="ChkFamilias" runat="server" CssClass="lista-checks mb-0" />
                                    <asp:Label ID="LblSinFamilias" runat="server" Visible="false" CssClass="text-muted small" data-i18n="FAMILIAS_LBL_SIN_FAMILIAS">
                                        No hay otras familias disponibles.</asp:Label>
                                </div>
                            </div>
                        </div>

                        <hr class="my-3" />

                        <h3 class="h6 text-uppercase text-muted small fw-semibold">
                            <%: T("FAMILIAS_LBL_PERMISOS_OTORGA") %>
                            <span class="badge bg-secondary ms-1" id="contadorEfectivas">0</span>
                        </h3>
                        <div id="listaEfectivas"></div>
                        <asp:HiddenField ID="HfMapaPermisos" runat="server" Value="{}" />
                    </asp:Panel>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear familia" data-i18n="FAMILIAS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="FamiliaForm" />
                </div>
            </div>
        </div>
    </div>

    <%-- Los permisos efectivos se recalculan a medida que se tilda, sin ir al
         servidor: cada componente publica en el mapa que patentes aporta (una
         familia, todas las de su rama ya aplanadas), asi que alcanza con unir
         las de lo que este marcado. --%>
    <script>
        (function () {
            var modal = document.getElementById('modalFamilia');
            if (!modal) { return; }

            var campoMapa = document.getElementById('<%= HfMapaPermisos.ClientID %>');
            var lista = document.getElementById('listaEfectivas');
            var contador = document.getElementById('contadorEfectivas');
            if (!campoMapa || !lista || !contador) { return; }

            function escapar(t) {
                return t.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
            }

            function recalcular() {
                var mapa = {};
                try { mapa = JSON.parse(campoMapa.value || '{}'); } catch (e) { return; }

                var unicos = {};
                var marcados = modal.querySelectorAll('input[type="checkbox"]:checked');
                for (var i = 0; i < marcados.length; i++) {
                    var aporta = mapa[marcados[i].id] || [];
                    for (var j = 0; j < aporta.length; j++) { unicos[aporta[j]] = true; }
                }

                var codigos = Object.keys(unicos).sort();
                contador.textContent = codigos.length;

                if (codigos.length === 0) {
                    lista.innerHTML = '<span class="text-muted small"><%= HttpUtility.JavaScriptStringEncode(HttpUtility.HtmlEncode(T("FAMILIAS_LBL_SIN_PERMISOS"))) %></span>';
                    return;
                }
                lista.innerHTML = codigos.map(function (c) {
                    return '<span class="badge bg-light text-dark border me-1 mb-1">' + escapar(c) + '</span>';
                }).join('');
            }

            modal.addEventListener('change', function (e) {
                if (e.target && e.target.type === 'checkbox') { recalcular(); }
            });
            modal.addEventListener('shown.bs.modal', recalcular);
        })();
    </script>
    </form>
</asp:Content>
