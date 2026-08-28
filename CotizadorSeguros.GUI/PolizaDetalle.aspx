<%@ Page Title="Detalle de Póliza" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="PolizaDetalle.aspx.cs" Inherits="CotizadorSeguros.GUI.PolizaDetalle" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-1">Póliza <asp:Literal ID="LitNumero" runat="server" /></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <p><a href="Polizas.aspx" class="btn btn-secondary btn-sm">&laquo; Volver</a></p>

    <form runat="server">
    <div class="row g-3">
        <div class="col-md-6">
            <div class="card mb-3">
                <div class="card-header"><h5 class="card-title mb-0">Información</h5></div>
                <div class="card-body p-0 table-responsive">
                    <table class="table table-sm align-middle mb-0">
                        <tr><th class="ps-3" style="width: 40%;">Estado</th><td><asp:Literal ID="LitEstado" runat="server" /></td></tr>
                        <tr><th class="ps-3">Cliente</th><td><asp:Literal ID="LitCliente" runat="server" /></td></tr>
                        <tr><th class="ps-3">Producto</th><td><asp:Literal ID="LitProducto" runat="server" /></td></tr>
                        <tr><th class="ps-3">Cobertura</th><td><asp:Literal ID="LitCobertura" runat="server" /></td></tr>
                        <tr><th class="ps-3">Vigencia</th><td><asp:Literal ID="LitVigencia" runat="server" /></td></tr>
                        <tr><th class="ps-3">Prima</th><td><asp:Literal ID="LitPrima" runat="server" /></td></tr>
                        <tr><th class="ps-3">Forma de pago</th><td><asp:Literal ID="LitFormaPago" runat="server" /></td></tr>
                    </table>
                </div>
            </div>

            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Vehiculos</h5></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridVeh" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-striped align-middle mb-0"
                                  DataKeyNames="Id" OnRowCommand="GridVeh_RowCommand">
                        <Columns>
                            <asp:TemplateField HeaderText="Patente">
                                <ItemTemplate><%# Eval("Vehiculo.Patente") %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Vehiculo">
                                <ItemTemplate><%# Eval("Vehiculo.DescripcionCompleta") %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="PrimaVehiculo" HeaderText="Prima" DataFormatString="{0:C2}" />
                            <asp:TemplateField HeaderText="Estado">
                                <ItemTemplate>
                                    <%# (object)Eval("FechaBaja") == null ? "ACTIVO" : "BAJA " + Eval("FechaBaja", "{0:dd/MM/yy}") %>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-warning" CommandName="BajaVehiculo" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Dar de baja"
                                        Visible='<%# (object)Eval("FechaBaja") == null %>'
                                        OnClientClick="return confirm('Dar de baja este vehiculo de la flota?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

        <div class="col-md-6">
            <div class="card mb-3">
                <div class="card-header"><h5 class="card-title mb-0">Documento</h5></div>
                <div class="card-body">
                    <asp:Button ID="BtnPdf" runat="server" Text="Descargar PDF" CssClass="btn btn-secondary" OnClick="BtnPdf_Click" CausesValidation="false" />
                </div>
            </div>

            <asp:Panel ID="PanelEndosos" runat="server">
                <div class="accordion" id="accEndosos">
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endSusp">
                                Suspender / Reactivar
                            </button>
                        </h2>
                        <div id="endSusp" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><label class="form-label">Motivo (suspensión)</label>
                                    <asp:TextBox ID="TxtMotivoSusp" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvMotivoSusp" runat="server" ControlToValidate="TxtMotivoSusp"
                                        ErrorMessage="Indicá el motivo" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Suspender" /></div>
                                <div class="d-flex flex-wrap gap-2">
                                    <asp:Button ID="BtnSuspender" runat="server" Text="Suspender" CssClass="btn btn-warning" OnClick="BtnSuspender_Click" ValidationGroup="Suspender" />
                                    <asp:Button ID="BtnReactivar" runat="server" Text="Reactivar" CssClass="btn btn-success" OnClick="BtnReactivar_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endCob">
                                Cambiar cobertura
                            </button>
                        </h2>
                        <div id="endCob" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3">
                                    <asp:DropDownList ID="DdlNuevaCobertura" runat="server" CssClass="form-select" />
                                    <asp:RequiredFieldValidator ID="RfvNuevaCobertura" runat="server" ControlToValidate="DdlNuevaCobertura"
                                        InitialValue="" ErrorMessage="Seleccioná una cobertura" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="CambiarCobertura" />
                                </div>
                                <asp:Button ID="BtnCambiarCob" runat="server" Text="Cambiar cobertura" CssClass="btn btn-info text-white" OnClick="BtnCambiarCob_Click" ValidationGroup="CambiarCobertura" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endRen">
                                Renovar
                            </button>
                        </h2>
                        <div id="endRen" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><label class="form-label">Meses adicionales</label>
                                    <asp:TextBox ID="TxtMesesRenov" runat="server" CssClass="form-control" Text="12" TextMode="Number" />
                                    <asp:RequiredFieldValidator ID="RfvMesesRenov" runat="server" ControlToValidate="TxtMesesRenov"
                                        ErrorMessage="Ingresá los meses" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Renovar" />
                                    <asp:RangeValidator ID="RvMesesRenov" runat="server" ControlToValidate="TxtMesesRenov"
                                        Type="Integer" MinimumValue="1" MaximumValue="60"
                                        ErrorMessage="Entre 1 y 60 meses" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Renovar" /></div>
                                <asp:Button ID="BtnRenovar" runat="server" Text="Renovar" CssClass="btn btn-primary" OnClick="BtnRenovar_Click" ValidationGroup="Renovar" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endAlta">
                                Alta de vehículo en flota
                            </button>
                        </h2>
                        <div id="endAlta" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3">
                                    <asp:DropDownList ID="DdlVehiculoAlta" runat="server" CssClass="form-select" />
                                    <asp:RequiredFieldValidator ID="RfvVehiculoAlta" runat="server" ControlToValidate="DdlVehiculoAlta"
                                        InitialValue="" ErrorMessage="Seleccioná un vehículo" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" />
                                </div>
                                <div class="mb-3"><label class="form-label">Prima del vehículo</label>
                                    <asp:TextBox ID="TxtPrimaAlta" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvPrimaAlta" runat="server" ControlToValidate="TxtPrimaAlta"
                                        ErrorMessage="Ingresá la prima" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" />
                                    <asp:CompareValidator ID="CvPrimaAlta" runat="server" ControlToValidate="TxtPrimaAlta"
                                        Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                        ErrorMessage="Debe ser un número válido" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" />
                                    <asp:RangeValidator ID="RvPrimaAlta" runat="server" ControlToValidate="TxtPrimaAlta"
                                        Type="Double" CultureInvariantValues="true" MinimumValue="0.01" MaximumValue="999999999"
                                        ErrorMessage="Debe ser mayor a 0" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" /></div>
                                <asp:Button ID="BtnAltaVeh" runat="server" Text="Agregar vehículo" CssClass="btn btn-info text-white" OnClick="BtnAltaVeh_Click" ValidationGroup="AltaVehiculo" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endCanc">
                                Cancelar póliza
                            </button>
                        </h2>
                        <div id="endCanc" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><label class="form-label">Motivo (obligatorio)</label>
                                    <asp:TextBox ID="TxtMotivoCanc" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvMotivoCanc" runat="server" ControlToValidate="TxtMotivoCanc"
                                        ErrorMessage="Indicá el motivo" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="CancelarPoliza" /></div>
                                <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar póliza" CssClass="btn btn-danger" OnClick="BtnCancelar_Click" ValidationGroup="CancelarPoliza"
                                    OnClientClick="return confirm('Confirma cancelar definitivamente esta poliza?');" />
                            </div>
                        </div>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>

    <div class="card mt-3">
        <div class="card-header"><h5 class="card-title mb-0">Historial de versiones</h5></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridVersiones" runat="server" AutoGenerateColumns="false" CssClass="table table-striped align-middle mb-0">
                <Columns>
                    <asp:BoundField DataField="NumeroRevision" HeaderText="Rev" ItemStyle-CssClass="text-end" />
                    <asp:BoundField DataField="NumeroEndoso" HeaderText="Endoso" />
                    <asp:BoundField DataField="FechaVigencia" HeaderText="Vigencia" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="TipoEndoso" HeaderText="Tipo" />
                    <asp:BoundField DataField="NombreCobertura" HeaderText="Cobertura" />
                    <asp:BoundField DataField="Prima" HeaderText="Prima" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:BoundField DataField="PrimaAjuste" HeaderText="Ajuste" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:BoundField DataField="Motivo" HeaderText="Motivo" />
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted">Sin versiones.</div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <div class="card mt-3">
        <div class="card-header"><h5 class="card-title mb-0">Historial de endosos</h5></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridEndosos" runat="server" AutoGenerateColumns="false" CssClass="table table-striped align-middle mb-0">
                <Columns>
                    <asp:BoundField DataField="FechaEndoso" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:BoundField DataField="TipoEndoso" HeaderText="Tipo" />
                    <asp:BoundField DataField="Motivo" HeaderText="Motivo" />
                    <asp:BoundField DataField="DatosAnteriores" HeaderText="Antes" />
                    <asp:BoundField DataField="DatosNuevos" HeaderText="Despues" />
                    <asp:CheckBoxField DataField="Revertido" HeaderText="Revertido" />
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted">Sin endosos registrados.</div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
