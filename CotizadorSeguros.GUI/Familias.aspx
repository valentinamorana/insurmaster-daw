<%@ Page Title="Familias" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Familias.aspx.cs" Inherits="CotizadorSeguros.GUI.Familias" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0">Familias</h2>
            <small class="text-muted">Agrupan patentes y otras familias</small>
        </div>
        <asp:Button ID="BtnNueva" runat="server" Text="Nueva familia" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNueva_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                <Columns>
                    <asp:BoundField DataField="Nombre" HeaderText="Familia" />
                    <asp:TemplateField HeaderText="Contenido">
                        <ItemTemplate>
                            <span class="text-muted"><%# Eval("CantidadComponentes") %> componentes</span>
                            <span class="mx-1 text-muted">·</span>
                            <span class="badge bg-primary-subtle text-primary-emphasis border border-primary-subtle">
                                <%# Eval("CantidadPatentes") %> permisos</span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Origen">
                        <ItemTemplate>
                            <span class='<%# (bool)Eval("EsSistema") ? "badge bg-secondary" : "badge bg-light text-dark border" %>'>
                                <%# (bool)Eval("EsSistema") ? "Sistema" : "Propia" %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Baja" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                Visible='<%# !(bool)Eval("EsSistema") %>'
                                OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted">Todavía no hay familias.</div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalFamilia" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="tituloModal" runat="server">Nueva familia</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="mb-0">
                        <label class="form-label" for="<%= TxtNombre.ClientID %>">Nombre</label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" placeholder="Auditor" />
                        <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                            ErrorMessage="Ingresá un nombre" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FamiliaForm" />
                    </div>

                    <%-- El contenido solo se edita sobre una familia que ya existe:
                         en el alta todavia no hay a que colgar los componentes. --%>
                    <asp:Panel ID="PanelContenido" runat="server" Visible="false">
                        <hr class="my-3" />

                        <div class="row g-4">
                            <div class="col-md-6">
                                <h6 class="text-uppercase text-muted small fw-semibold">Patentes</h6>
                                <div class="border rounded p-2" style="max-height: 240px; overflow-y: auto;">
                                    <asp:CheckBoxList ID="ChkPatentes" runat="server" CssClass="mb-0" />
                                </div>
                            </div>
                            <div class="col-md-6">
                                <h6 class="text-uppercase text-muted small fw-semibold">Familias</h6>
                                <div class="border rounded p-2" style="max-height: 240px; overflow-y: auto;">
                                    <asp:CheckBoxList ID="ChkFamilias" runat="server" CssClass="mb-0" />
                                    <asp:Label ID="LblSinFamilias" runat="server" Visible="false" CssClass="text-muted small">
                                        No hay otras familias disponibles.</asp:Label>
                                </div>
                            </div>
                        </div>

                        <hr class="my-3" />

                        <h6 class="text-uppercase text-muted small fw-semibold">
                            Permisos que otorga
                            <span class="badge bg-secondary ms-1" id="contadorEfectivas">0</span>
                        </h6>
                        <div id="listaEfectivas"></div>
                        <asp:HiddenField ID="HfMapaPermisos" runat="server" Value="{}" />
                    </asp:Panel>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal">Cancelar</button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear familia" CssClass="btn btn-primary"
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
                    lista.innerHTML = '<span class="text-muted small">Todavía no otorga ninguno.</span>';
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
