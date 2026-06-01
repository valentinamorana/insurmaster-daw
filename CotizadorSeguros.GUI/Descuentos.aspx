<%@ Page Title="Descuentos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Descuentos.aspx.cs" Inherits="CotizadorSeguros.GUI.Descuentos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Descuentos</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 id="formTitulo" runat="server" class="card-title mb-0">Nuevo descuento</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Codigo</label>
                        <asp:TextBox ID="TxtCodigo" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvCodigo" runat="server" ControlToValidate="TxtCodigo"
                            ErrorMessage="Codigo requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                        <asp:RegularExpressionValidator ID="RevCodigo" runat="server" ControlToValidate="TxtCodigo"
                            ValidationExpression="^[A-Za-z0-9]{3,20}$"
                            ErrorMessage="Codigo inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Nombre</label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                            ErrorMessage="Nombre requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Tipo</label>
                        <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select">
                            <asp:ListItem Value="1">Porcentaje</asp:ListItem>
                            <asp:ListItem Value="2">Monto fijo</asp:ListItem>
                            <asp:ListItem Value="3">Escalonado</asp:ListItem>
                        </asp:DropDownList>
                        <asp:RequiredFieldValidator ID="RfvTipo" runat="server" ControlToValidate="DdlTipo"
                            InitialValue="0"
                            ErrorMessage="Tipo requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Valor (% o $)</label>
                        <asp:TextBox ID="TxtValor" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvValor" runat="server" ControlToValidate="TxtValor"
                            ErrorMessage="Valor requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                        <asp:CompareValidator ID="CvValor" runat="server" ControlToValidate="TxtValor"
                            Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Debe ser un numero valido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                        <asp:RangeValidator ID="RvValor" runat="server" ControlToValidate="TxtValor"
                            MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Valor fuera de rango" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Valor extra (escalonado)</label>
                        <asp:TextBox ID="TxtValorExtra" runat="server" CssClass="form-control" />
                        <asp:CompareValidator ID="CvValorExtra" runat="server" ControlToValidate="TxtValorExtra"
                            Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Debe ser un numero valido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                        <asp:RangeValidator ID="RvValorExtra" runat="server" ControlToValidate="TxtValorExtra"
                            MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Valor extra fuera de rango" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Monto minimo (escalonado)</label>
                        <asp:TextBox ID="TxtMontoMin" runat="server" CssClass="form-control" />
                        <asp:CompareValidator ID="CvMontoMin" runat="server" ControlToValidate="TxtMontoMin"
                            Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Debe ser un numero valido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                        <asp:RangeValidator ID="RvMontoMin" runat="server" ControlToValidate="TxtMontoMin"
                            MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Monto minimo fuera de rango" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="mb-3"><label class="form-label">Vigencia desde</label>
                        <asp:TextBox ID="TxtFIni" runat="server" CssClass="form-control" TextMode="Date" />
                    </div>
                    <div class="mb-3"><label class="form-label">Vigencia hasta</label>
                        <asp:TextBox ID="TxtFFin" runat="server" CssClass="form-control" TextMode="Date" />
                        <asp:CustomValidator ID="CvalVigencia" runat="server"
                            OnServerValidate="CvalVigencia_ServerValidate"
                            ErrorMessage="Vigencia inválida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="form-check mb-3">
                        <asp:CheckBox ID="ChkAprob" runat="server" CssClass="form-check-input" />
                        <label class="form-check-label" for="<%= ChkAprob.ClientID %>">Requiere aprobación</label>
                    </div>
                    <div class="mb-3"><label class="form-label">Descripcion</label>
                        <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" />
                        <asp:RegularExpressionValidator ID="RevDesc" runat="server" ControlToValidate="TxtDesc"
                            ValidationExpression="^[\s\S]{0,500}$"
                            ErrorMessage="Maximo 500 caracteres" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="DescForm" />
                    </div>
                    <div class="d-flex gap-2">
                        <asp:Button ID="BtnGuardar" runat="server" Text="Guardar" CssClass="btn btn-primary" OnClick="BtnGuardar_Click" ValidationGroup="DescForm" />
                        <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar" CssClass="btn btn-secondary" CausesValidation="false" OnClick="BtnCancelar_Click" />
                    </div>
                </div>
            </div>
        </div>
        <div class="col-md-7">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Listado</h5></div>
                <div class="card-body p-0">
                    <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Codigo" HeaderText="Codigo" />
                            <asp:BoundField DataField="Nombre" HeaderText="Nombre" />
                            <asp:BoundField DataField="Tipo" HeaderText="Tipo" />
                            <asp:BoundField DataField="Valor" HeaderText="Valor" DataFormatString="{0:N2}" />
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin descuentos registrados.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
