<%@ Page Title="Clientes" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Clientes.aspx.cs" Inherits="CotizadorSeguros.GUI.Clientes" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Clientes</h2>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 id="formTitulo" runat="server" class="card-title mb-0">Nuevo cliente</h5></div>
                <div class="card-body">
                    <asp:HiddenField ID="HfId" runat="server" Value="0" />
                    <div class="mb-3"><label class="form-label">DNI</label>
                        <asp:TextBox ID="TxtDni" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvDni" runat="server" ControlToValidate="TxtDni"
                            ErrorMessage="DNI requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                        <asp:RegularExpressionValidator ID="RevDni" runat="server" ControlToValidate="TxtDni"
                            ValidationExpression="^\d{8,10}$"
                            ErrorMessage="DNI inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Nombre</label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                            ErrorMessage="Nombre requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                        <asp:RegularExpressionValidator ID="RevNombre" runat="server" ControlToValidate="TxtNombre"
                            ValidationExpression="^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$"
                            ErrorMessage="Nombre inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Apellido</label>
                        <asp:TextBox ID="TxtApellido" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvApellido" runat="server" ControlToValidate="TxtApellido"
                            ErrorMessage="Apellido requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                        <asp:RegularExpressionValidator ID="RevApellido" runat="server" ControlToValidate="TxtApellido"
                            ValidationExpression="^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$"
                            ErrorMessage="Apellido inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Fecha de nacimiento</label>
                        <asp:TextBox ID="TxtFechaNac" runat="server" CssClass="form-control" TextMode="Date" />
                        <asp:RequiredFieldValidator ID="RfvFechaNac" runat="server" ControlToValidate="TxtFechaNac"
                            ErrorMessage="Fecha requerida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                        <asp:CustomValidator ID="CvalFechaNac" runat="server" ControlToValidate="TxtFechaNac"
                            OnServerValidate="CvalFechaNac_ServerValidate"
                            ErrorMessage="Edad entre 18 y 120 años" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Email</label>
                        <asp:TextBox ID="TxtEmail" runat="server" CssClass="form-control" />
                        <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TxtEmail"
                            ValidationExpression="^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"
                            ErrorMessage="Email inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Telefono</label>
                        <asp:TextBox ID="TxtTelefono" runat="server" CssClass="form-control" />
                        <asp:RegularExpressionValidator ID="RevTelefono" runat="server" ControlToValidate="TxtTelefono"
                            ValidationExpression="^[0-9+\-\s()]{6,20}$"
                            ErrorMessage="Teléfono inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Direccion</label>
                        <asp:TextBox ID="TxtDireccion" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Zona</label>
                        <asp:DropDownList ID="DdlCp" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvCp" runat="server" ControlToValidate="DdlCp"
                            InitialValue="" ErrorMessage="Seleccione una zona" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Cantidad de siniestros</label>
                        <asp:TextBox ID="TxtSiniestros" runat="server" CssClass="form-control" Text="0" />
                        <asp:RangeValidator ID="RvSiniestros" runat="server" ControlToValidate="TxtSiniestros"
                            MinimumValue="0" MaximumValue="100" Type="Integer"
                            ErrorMessage="Entre 0 y 100" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="CliForm" />
                    </div>
                    <div class="form-check mb-2">
                        <asp:CheckBox ID="ChkAntecedentes" runat="server" CssClass="form-check-input" />
                        <label class="form-check-label" for="<%= ChkAntecedentes.ClientID %>">Antecedentes negativos</label>
                    </div>
                    <div class="form-check mb-3">
                        <asp:CheckBox ID="ChkAprobacionEspecial" runat="server" CssClass="form-check-input" />
                        <label class="form-check-label" for="<%= ChkAprobacionEspecial.ClientID %>">Requiere aprobación especial</label>
                    </div>
                    <div class="d-flex gap-2">
                        <asp:Button ID="BtnGuardar" runat="server" Text="Guardar" CssClass="btn btn-primary" OnClick="BtnGuardar_Click" ValidationGroup="CliForm" />
                        <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar" CssClass="btn btn-secondary" OnClick="BtnCancelar_Click" CausesValidation="false" />
                    </div>
                </div>
            </div>
        </div>
        <div class="col-md-7">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Listado</h5></div>
                <div class="card-body p-0">
                    <asp:GridView ID="GridClientes" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                                  DataKeyNames="Id" OnRowCommand="GridClientes_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Dni" HeaderText="DNI" />
                            <asp:BoundField DataField="NombreCompleto" HeaderText="Nombre" />
                            <asp:BoundField DataField="Edad" HeaderText="Edad" />
                            <asp:BoundField DataField="Email" HeaderText="Email" />
                            <asp:TemplateField HeaderText="Acciones">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white" CommandName="EditarCliente"
                                        CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:HyperLink runat="server" CssClass="btn btn-sm btn-secondary"
                                        NavigateUrl='<%# "Vehiculos.aspx?cliente=" + Eval("Id") %>' Text="Vehiculos" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="EliminarCliente"
                                        CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Confirma dar de baja este cliente?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin clientes registrados.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
