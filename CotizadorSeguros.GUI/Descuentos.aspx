<%@ Page Title="Descuentos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Descuentos.aspx.cs" Inherits="CotizadorSeguros.GUI.Descuentos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0">Descuentos</h2>
            <small class="text-muted">Promociones aplicables a una cotizacion</small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo descuento" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
<asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="Codigo" HeaderText="Codigo" />
                        <asp:BoundField DataField="Nombre" HeaderText="Nombre" />
                        <asp:BoundField DataField="Tipo" HeaderText="Tipo" />
                        <asp:BoundField DataField="Valor" HeaderText="Valor" DataFormatString="{0:N2}" />
                        <asp:TemplateField HeaderText="">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                    OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted">Sin descuentos registrados.</div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalDescuento" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="tituloModal" runat="server">Nuevo descuento</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><label class="form-label">Codigo</label>
                            <asp:TextBox ID="TxtCodigo" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvCodigo" runat="server" ControlToValidate="TxtCodigo"
                                ErrorMessage="Codigo requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RegularExpressionValidator ID="RevCodigo" runat="server" ControlToValidate="TxtCodigo"
                                ValidationExpression="^[A-Za-z0-9]{3,20}$"
                                ErrorMessage="Codigo inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Nombre</label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Nombre requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Tipo</label>
                            <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select">
                                <asp:ListItem Value="1">Porcentaje</asp:ListItem>
                                <asp:ListItem Value="2">Monto fijo</asp:ListItem>
                                <asp:ListItem Value="3">Escalonado</asp:ListItem>
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvTipo" runat="server" ControlToValidate="DdlTipo"
                                InitialValue="0"
                                ErrorMessage="Tipo requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Valor (% o $)</label>
                            <asp:TextBox ID="TxtValor" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvValor" runat="server" ControlToValidate="TxtValor"
                                ErrorMessage="Valor requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:CompareValidator ID="CvValor" runat="server" ControlToValidate="TxtValor"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RangeValidator ID="RvValor" runat="server" ControlToValidate="TxtValor"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Valor fuera de rango" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Valor extra (escalonado)</label>
                            <asp:TextBox ID="TxtValorExtra" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvValorExtra" runat="server" ControlToValidate="TxtValorExtra"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RangeValidator ID="RvValorExtra" runat="server" ControlToValidate="TxtValorExtra"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Valor extra fuera de rango" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Monto minimo (escalonado)</label>
                            <asp:TextBox ID="TxtMontoMin" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvMontoMin" runat="server" ControlToValidate="TxtMontoMin"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                            <asp:RangeValidator ID="RvMontoMin" runat="server" ControlToValidate="TxtMontoMin"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Monto minimo fuera de rango" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Vigencia desde</label>
                            <asp:TextBox ID="TxtFIni" runat="server" CssClass="form-control" TextMode="Date" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Vigencia hasta</label>
                            <asp:TextBox ID="TxtFFin" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:CustomValidator ID="CvalVigencia" runat="server"
                                OnServerValidate="CvalVigencia_ServerValidate"
                                ErrorMessage="Vigencia inválida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                        <div class="col-md-6 form-check">
                            <asp:CheckBox ID="ChkAprob" runat="server" CssClass="form-check-input" />
                            <label class="form-check-label" for="<%= ChkAprob.ClientID %>">Requiere aprobación</label>
                        </div>
                        <div class="col-md-6"><label class="form-label">Descripcion</label>
                            <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevDesc" runat="server" ControlToValidate="TxtDesc"
                                ValidationExpression="^[\s\S]{0,500}$"
                                ErrorMessage="Maximo 500 caracteres" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="DescForm" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal">Cancelar</button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear descuento" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="DescForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
