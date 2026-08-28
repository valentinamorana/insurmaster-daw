<%@ Page Title="Pólizas" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Polizas.aspx.cs" Inherits="CotizadorSeguros.GUI.Polizas" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Pólizas</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <asp:Panel ID="PanelEmitir" runat="server" CssClass="card border-warning mb-3" Visible="false">
        <div class="card-header bg-warning"><strong>Emitir póliza</strong></div>
        <div class="card-body">
            <p>Cotización <asp:Literal ID="LitNumeroCot" runat="server" /> — Cliente <asp:Literal ID="LitClienteCot" runat="server" />
                — Prima <asp:Literal ID="LitPrimaCot" runat="server" /></p>
            <div class="mb-3" style="max-width:300px;">
                <label class="form-label">Forma de pago</label>
                <asp:DropDownList ID="DdlFormaPago" runat="server" CssClass="form-select">
                    <asp:ListItem>CONTADO</asp:ListItem>
                    <asp:ListItem>MENSUAL</asp:ListItem>
                    <asp:ListItem>TRIMESTRAL</asp:ListItem>
                    <asp:ListItem>SEMESTRAL</asp:ListItem>
                    <asp:ListItem>ANUAL</asp:ListItem>
                </asp:DropDownList>
                <asp:RequiredFieldValidator ID="RfvFormaPago" runat="server" ControlToValidate="DdlFormaPago"
                    InitialValue="" ErrorMessage="Seleccioná una forma de pago" CssClass="text-danger" Display="Dynamic"
                    ValidationGroup="EmitirPoliza" />
            </div>
            <asp:HiddenField ID="HfCotId" runat="server" />
            <div class="d-flex flex-wrap gap-2">
                <asp:Button ID="BtnEmitir" runat="server" Text="Emitir póliza" CssClass="btn btn-warning" OnClick="BtnEmitir_Click" ValidationGroup="EmitirPoliza" />
                <asp:LinkButton ID="BtnCancelarEmision" runat="server" Text="Cancelar" CssClass="btn btn-secondary" OnClick="BtnCancelarEmision_Click" CausesValidation="false" />
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-header"><h5 class="card-title mb-0">Listado</h5></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                          DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                <Columns>
                    <asp:BoundField DataField="NumeroPoliza" HeaderText="Numero" />
                    <asp:TemplateField HeaderText="Cliente">
                        <ItemTemplate><%# Eval("Cliente.NombreCompleto") %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Producto">
                        <ItemTemplate><%# Eval("Producto.Nombre") %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:BoundField DataField="Prima" HeaderText="Prima" DataFormatString="{0:C2}" />
                    <asp:BoundField DataField="FechaInicio" HeaderText="Inicio" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="FechaFin" HeaderText="Fin" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:TemplateField HeaderText="Acciones">
                        <ItemTemplate>
                            <asp:HyperLink runat="server" CssClass="btn btn-sm btn-primary"
                                NavigateUrl='<%# "PolizaDetalle.aspx?id=" + Eval("Id") %>' Text="Detalle" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-secondary" CommandName="DescargarPdf"
                                CommandArgument='<%# Eval("Id") %>' Text="PDF" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted">Sin pólizas emitidas.</div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
