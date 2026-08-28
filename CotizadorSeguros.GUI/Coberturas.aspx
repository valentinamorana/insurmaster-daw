<%@ Page Title="Tipos de Cobertura" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Coberturas.aspx.cs" Inherits="CotizadorSeguros.GUI.Coberturas" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0">Tipos de cobertura</h2>
            <small class="text-muted">Alcances que puede tener una poliza</small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nueva cobertura" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
<asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="Nombre" HeaderText="Nombre" />
                        <asp:BoundField DataField="Tipo" HeaderText="Categoria" />
                        <asp:BoundField DataField="PorcentajePrima" HeaderText="% Prima" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="SumaAsegurada" HeaderText="Suma Aseg" DataFormatString="{0:C0}" />
                        <asp:BoundField DataField="Franquicia" HeaderText="Franq" DataFormatString="{0:C0}" />
                        <asp:TemplateField HeaderText="">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                    OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted">Sin coberturas registradas.</div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalCobertura" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="tituloModal" runat="server">Nueva cobertura</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><label class="form-label">Nombre</label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Nombre requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Categoria</label>
                            <asp:DropDownList ID="DdlCategoria" runat="server" CssClass="form-select">
                                <asp:ListItem Value="">Seleccionar...</asp:ListItem>
                                <asp:ListItem Value="1">Responsabilidad Civil</asp:ListItem>
                                <asp:ListItem Value="2">Terceros Completos</asp:ListItem>
                                <asp:ListItem Value="3">Todo Riesgo</asp:ListItem>
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="RfvCategoria" runat="server" ControlToValidate="DdlCategoria"
                                InitialValue="" ErrorMessage="Categoria requerida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Porcentaje sobre prima (%)</label>
                            <asp:TextBox ID="TxtPct" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPct" runat="server" ControlToValidate="TxtPct"
                                ErrorMessage="Porcentaje requerido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvPct" runat="server" ControlToValidate="TxtPct"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvPct" runat="server" ControlToValidate="TxtPct"
                                MinimumValue="0" MaximumValue="200" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Entre 0 y 200" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Franquicia</label>
                            <asp:TextBox ID="TxtFranq" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvFranq" runat="server" ControlToValidate="TxtFranq"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvFranq" runat="server" ControlToValidate="TxtFranq"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Fuera de rango" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvFranqVsSuma" runat="server" ControlToValidate="TxtFranq"
                                ControlToCompare="TxtSuma" Operator="LessThanEqual" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Franquicia mayor a la suma" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Limite de cobertura</label>
                            <asp:TextBox ID="TxtLimite" runat="server" CssClass="form-control" />
                            <asp:CompareValidator ID="CvLimite" runat="server" ControlToValidate="TxtLimite"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvLimite" runat="server" ControlToValidate="TxtLimite"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Fuera de rango" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvLimiteVsSuma" runat="server" ControlToValidate="TxtLimite"
                                ControlToCompare="TxtSuma" Operator="GreaterThanEqual" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Limite menor a la suma" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Suma asegurada</label>
                            <asp:TextBox ID="TxtSuma" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvSuma" runat="server" ControlToValidate="TxtSuma"
                                ErrorMessage="Suma requerida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvSuma" runat="server" ControlToValidate="TxtSuma"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvSuma" runat="server" ControlToValidate="TxtSuma"
                                MinimumValue="0.01" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser mayor a 0" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Prima base</label>
                            <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPrima" runat="server" ControlToValidate="TxtPrima"
                                ErrorMessage="Prima requerida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:CompareValidator ID="CvPrima" runat="server" ControlToValidate="TxtPrima"
                                Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Debe ser un numero valido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                            <asp:RangeValidator ID="RvPrima" runat="server" ControlToValidate="TxtPrima"
                                MinimumValue="0" MaximumValue="999999999" Type="Double" CultureInvariantValues="true"
                                ErrorMessage="Fuera de rango" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label">Descripcion</label>
                            <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                            <asp:RequiredFieldValidator ID="RfvDesc" runat="server" ControlToValidate="TxtDesc"
                                ErrorMessage="Descripcion requerida" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CobForm" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal">Cancelar</button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear cobertura" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="CobForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
