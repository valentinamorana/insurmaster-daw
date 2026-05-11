<%@ Page Title="Productos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Productos.aspx.cs" Inherits="CotizadorSeguros.GUI.Productos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Productos de seguro</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 id="formTitulo" runat="server" class="card-title mb-0">Nuevo producto</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Nombre</label>
                        <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Tipo de seguro</label>
                        <asp:DropDownList ID="DdlTipoSeguro" runat="server" CssClass="form-select">
                            <asp:ListItem>AUTO_PARTICULAR</asp:ListItem>
                            <asp:ListItem>AUTO_COMERCIAL</asp:ListItem>
                            <asp:ListItem>MOTO</asp:ListItem>
                        </asp:DropDownList></div>
                    <div class="mb-3"><label class="form-label">Prima base</label>
                        <asp:TextBox ID="TxtPrima" runat="server" CssClass="form-control" /></div>
                    <div class="mb-3"><label class="form-label">Edad mínima</label>
                        <asp:TextBox ID="TxtEdadMin" runat="server" CssClass="form-control" Text="18" TextMode="Number" /></div>
                    <div class="mb-3"><label class="form-label">Edad máxima</label>
                        <asp:TextBox ID="TxtEdadMax" runat="server" CssClass="form-control" Text="75" TextMode="Number" /></div>
                    <div class="mb-3"><label class="form-label">Año mínimo del vehículo</label>
                        <asp:TextBox ID="TxtAnioMin" runat="server" CssClass="form-control" Text="1990" TextMode="Number" /></div>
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
                            <asp:BoundField DataField="TipoSeguro" HeaderText="Tipo" />
                            <asp:BoundField DataField="PrimaBase" HeaderText="Prima base" DataFormatString="{0:C2}" />
                            <asp:BoundField DataField="EdadMinima" HeaderText="EdMin" />
                            <asp:BoundField DataField="EdadMaxima" HeaderText="EdMax" />
                            <asp:BoundField DataField="AnioMinimoVehiculo" HeaderText="AnioMinVeh" />
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin productos registrados.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
