<%@ Page Title="Clientes" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Clientes.aspx.cs" Inherits="CotizadorSeguros.GUI.Clientes" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0">Clientes</h2>
            <small class="text-muted">Titulares de pólizas y cotizaciones</small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo cliente" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
<asp:GridView ID="GridClientes" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                              DataKeyNames="Id" OnRowCommand="GridClientes_RowCommand"
                              AllowPaging="true" PageSize="15" OnPageIndexChanging="GridClientes_PageIndexChanging"
                              PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                    <Columns>
                        <asp:BoundField DataField="Dni" HeaderText="DNI" />
                        <asp:BoundField DataField="NombreCompleto" HeaderText="Nombre" />
                        <asp:BoundField DataField="Edad" HeaderText="Edad" />
                        <asp:BoundField DataField="Email" HeaderText="Email" />
                        <asp:TemplateField HeaderText="Acciones">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="EditarCliente" CausesValidation="false"
                                    CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                <asp:HyperLink runat="server" CssClass="btn btn-sm btn-outline-secondary"
                                    NavigateUrl='<%# "Vehiculos.aspx?cliente=" + Eval("Id") %>' Text="Vehiculos" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="EliminarCliente" CausesValidation="false"
                                    CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                    OnClientClick='<%# ConfirmarBaja(Eval("NombreCompleto")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted">Sin clientes registrados.</div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalCliente" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="tituloModal" runat="server">Nuevo cliente</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><label class="form-label">DNI</label>
                            <asp:TextBox ID="TxtDni" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvDni" runat="server" ControlToValidate="TxtDni"
                                ErrorMessage="DNI requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:RegularExpressionValidator ID="RevDni" runat="server" ControlToValidate="TxtDni"
                                ValidationExpression="^\d{8,10}$"
                                ErrorMessage="DNI inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Nombre</label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Nombre requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:RegularExpressionValidator ID="RevNombre" runat="server" ControlToValidate="TxtNombre"
                                ValidationExpression="^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$"
                                ErrorMessage="Nombre inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Apellido</label>
                            <asp:TextBox ID="TxtApellido" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvApellido" runat="server" ControlToValidate="TxtApellido"
                                ErrorMessage="Apellido requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:RegularExpressionValidator ID="RevApellido" runat="server" ControlToValidate="TxtApellido"
                                ValidationExpression="^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$"
                                ErrorMessage="Apellido inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Fecha de nacimiento</label>
                            <asp:TextBox ID="TxtFechaNac" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:RequiredFieldValidator ID="RfvFechaNac" runat="server" ControlToValidate="TxtFechaNac"
                                ErrorMessage="Fecha requerida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:CustomValidator ID="CvalFechaNac" runat="server" ControlToValidate="TxtFechaNac"
                                OnServerValidate="CvalFechaNac_ServerValidate"
                                ErrorMessage="Edad entre 18 y 120 años" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Email</label>
                            <asp:TextBox ID="TxtEmail" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TxtEmail"
                                ValidationExpression="^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"
                                ErrorMessage="Email inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Telefono</label>
                            <asp:TextBox ID="TxtTelefono" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevTelefono" runat="server" ControlToValidate="TxtTelefono"
                                ValidationExpression="^[0-9+\-\s()]{6,20}$"
                                ErrorMessage="Teléfono inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Direccion</label>
                            <asp:TextBox ID="TxtDireccion" runat="server" CssClass="form-control" /></div>
                        <div class="col-md-6"><label class="form-label">Zona</label>
                            <asp:DropDownList ID="DdlCp" runat="server" CssClass="form-select" />
                            <asp:RequiredFieldValidator ID="RfvCp" runat="server" ControlToValidate="DdlCp"
                                InitialValue="" ErrorMessage="Seleccione una zona" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Cantidad de siniestros</label>
                            <asp:TextBox ID="TxtSiniestros" runat="server" CssClass="form-control" Text="0" />
                            <asp:RangeValidator ID="RvSiniestros" runat="server" ControlToValidate="TxtSiniestros"
                                MinimumValue="0" MaximumValue="100" Type="Integer"
                                ErrorMessage="Entre 0 y 100" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="form-check mb-2">
                            <asp:CheckBox ID="ChkAntecedentes" runat="server" CssClass="form-check-input" />
                            <label class="form-check-label" for="<%= ChkAntecedentes.ClientID %>">Antecedentes negativos</label>
                        </div>
                        <div class="col-md-6 form-check">
                            <asp:CheckBox ID="ChkAprobacionEspecial" runat="server" CssClass="form-check-input" />
                            <label class="form-check-label" for="<%= ChkAprobacionEspecial.ClientID %>">Requiere aprobación especial</label>
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal">Cancelar</button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear cliente" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="CliForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
