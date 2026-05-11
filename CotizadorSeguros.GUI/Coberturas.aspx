<%@ Page Title="Tipos de Cobertura" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Coberturas.aspx.cs" Inherits="CotizadorSeguros.GUI.Coberturas" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Tipos de Cobertura</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 id="formTitulo" runat="server" class="card-title mb-0">Nueva cobertura</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Nombre</label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Categoria</label>
                        <asp:DropDownList ID="DdlCategoria" runat="server" CssClass="form-select">
                            <asp:ListItem Value="1">Responsabilidad Civil</asp:ListItem>
                            <asp:ListItem Value="2">Terceros Completos</asp:ListItem>
                            <asp:ListItem Value="3">Todo Riesgo</asp:ListItem>
                        </asp:DropDownList></div>
                    <div class="mb-3"><label class="form-label">Porcentaje sobre prima (%)</label>
                        <asp:TextBox ID="TxtPct" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Franquicia</label>
                        <asp:TextBox ID="TxtFranq" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Limite de cobertura</label>
                        <asp:TextBox ID="TxtLimite" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Suma asegurada</label>
                        <asp:TextBox ID="TxtSuma" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Prima base</label>
                        <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Descripcion</label>
                        <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" /></div>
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
                            <asp:BoundField DataField="Nombre" HeaderText="Nombre" />
                            <asp:BoundField DataField="Tipo" HeaderText="Categoria" />
                            <asp:BoundField DataField="PorcentajePrima" HeaderText="% Prima" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="SumaAsegurada" HeaderText="Suma Aseg" DataFormatString="{0:C0}" />
                            <asp:BoundField DataField="Franquicia" HeaderText="Franq" DataFormatString="{0:C0}" />
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin coberturas registradas.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
