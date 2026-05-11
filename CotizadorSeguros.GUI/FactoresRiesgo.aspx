<%@ Page Title="Factores de Riesgo" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="FactoresRiesgo.aspx.cs" Inherits="CotizadorSeguros.GUI.FactoresRiesgo" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Factores de Riesgo</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 id="formTitulo" runat="server" class="card-title mb-0">Nuevo factor</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Tipo</label>
                        <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select">
                            <asp:ListItem Value="1">Edad</asp:ListItem>
                            <asp:ListItem Value="2">Zona</asp:ListItem>
                            <asp:ListItem Value="3">Antiguedad Vehiculo</asp:ListItem>
                            <asp:ListItem Value="4">Tipo Vehiculo</asp:ListItem>
                            <asp:ListItem Value="5">Antecedentes</asp:ListItem>
                            <asp:ListItem Value="6">Historial</asp:ListItem>
                        </asp:DropDownList></div>
                    <div class="mb-3"><label class="form-label">Clave (rango ej. "18-25", "65+", o "SUV", "CABA")</label>
                        <asp:TextBox ID="TxtClave" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Multiplicador</label>
                        <asp:TextBox ID="TxtMult" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Descripcion</label>
                        <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" /></div>
                    <div class="d-flex gap-2">
                        <asp:Button ID="BtnGuardar" runat="server" Text="Guardar" CssClass="btn btn-primary" OnClick="BtnGuardar_Click" />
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
                            <asp:BoundField DataField="Tipo" HeaderText="Tipo" />
                            <asp:BoundField DataField="Clave" HeaderText="Clave" />
                            <asp:BoundField DataField="Multiplicador" HeaderText="Mult" DataFormatString="{0:N4}" />
                            <asp:BoundField DataField="Descripcion" HeaderText="Descripcion" />
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin factores registrados.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
