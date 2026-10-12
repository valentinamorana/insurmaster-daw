<%@ Page Title="Detalle de Póliza" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="PolizaDetalle.aspx.cs" Inherits="CotizadorSeguros.GUI.PolizaDetalle" ClaveTitulo="POLIZADETALLE_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-1"><%: T("POLIZADETALLE_LBL_POLIZA") %> <asp:Literal ID="LitNumero" runat="server" /></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <p><a href="Polizas.aspx" class="btn btn-secondary btn-sm">&laquo; <%: T("BTN_VOLVER") %></a></p>

    <form runat="server">
    <div class="row g-3">
        <div class="col-md-6">
            <div class="card mb-3">
                <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("POLIZADETALLE_LBL_INFORMACION") %></h3></div>
                <div class="card-body p-0 table-responsive">
                    <table class="table table-sm align-middle mb-0">
                        <tr><th class="ps-3" style="width: 40%;"><%: T("COL_ESTADO") %></th><td><asp:Literal ID="LitEstado" runat="server" /></td></tr>
                        <tr><th class="ps-3"><%: T("POLIZAS_COL_CLIENTE") %></th><td><asp:Literal ID="LitCliente" runat="server" /></td></tr>
                        <tr><th class="ps-3"><%: T("POLIZAS_COL_PRODUCTO") %></th><td><asp:Literal ID="LitProducto" runat="server" /></td></tr>
                        <tr><th class="ps-3"><%: T("POLIZADETALLE_COL_COBERTURA") %></th><td><asp:Literal ID="LitCobertura" runat="server" /></td></tr>
                        <tr><th class="ps-3"><%: T("POLIZADETALLE_COL_VIGENCIA") %></th><td><asp:Literal ID="LitVigencia" runat="server" /></td></tr>
                        <tr><th class="ps-3"><%: T("POLIZAS_COL_PRIMA") %></th><td><asp:Literal ID="LitPrima" runat="server" /></td></tr>
                        <tr><th class="ps-3"><%: T("POLIZAS_LBL_FORMA_PAGO") %></th><td><asp:Literal ID="LitFormaPago" runat="server" /></td></tr>
                    </table>
                </div>
            </div>

            <div class="card">
                <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("CLIENTES_BTN_VEHICULOS") %></h3></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridVeh" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-striped align-middle mb-0"
                                  DataKeyNames="Id" OnRowCommand="GridVeh_RowCommand"
                                  AllowPaging="true" PageSize="10" OnPageIndexChanging="GridVeh_PageIndexChanging"
                                  PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                        <Columns>
                            <asp:TemplateField HeaderText="Patente" AccessibleHeaderText="VEHICULOS_COL_PATENTE">
                                <ItemTemplate><%#: Eval("Vehiculo.Patente") %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Vehiculo" AccessibleHeaderText="POLIZADETALLE_COL_VEHICULO">
                                <ItemTemplate><%#: Eval("Vehiculo.DescripcionCompleta") %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="PrimaVehiculo" HeaderText="Prima" AccessibleHeaderText="POLIZAS_COL_PRIMA" DataFormatString="{0:C2}" />
                            <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                                <ItemTemplate>
                                    <%#: (object)Eval("FechaBaja") == null ? T("POLIZADETALLE_LBL_VEH_ACTIVO") : T("POLIZADETALLE_LBL_VEH_BAJA", Eval("FechaBaja", "{0:dd/MM/yy}")) %>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-warning" CommandName="BajaVehiculo" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Dar de baja" data-i18n="POLIZADETALLE_BTN_BAJA_VEH"
                                        Visible='<%# (object)Eval("FechaBaja") == null %>'
                                        OnClientClick='<%# Confirmar("POLIZADETALLE_CONFIRMAR_BAJA_VEH") %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

        <div class="col-md-6">
            <div class="card mb-3">
                <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("POLIZADETALLE_LBL_DOCUMENTO") %></h3></div>
                <div class="card-body">
                    <asp:Button ID="BtnPdf" runat="server" Text="Descargar PDF" data-i18n="POLIZADETALLE_BTN_PDF" CssClass="btn btn-secondary" OnClick="BtnPdf_Click" CausesValidation="false" />
                </div>
            </div>

            <asp:Panel ID="PanelEndosos" runat="server">
                <div class="accordion" id="accEndosos">
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endSusp">
                                <%: T("POLIZADETALLE_END_SUSPENDER") %>
                            </button>
                        </h2>
                        <div id="endSusp" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><label class="form-label" for="<%= TxtMotivoSusp.ClientID %>"><%: T("POLIZADETALLE_LBL_MOTIVO_SUSP") %></label>
                                    <asp:TextBox ID="TxtMotivoSusp" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvMotivoSusp" runat="server" ControlToValidate="TxtMotivoSusp"
                                        ErrorMessage="Indicá el motivo" data-i18n="POLIZADETALLE_VAL_MOTIVO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Suspender" /></div>
                                <div class="d-flex flex-wrap gap-2">
                                    <asp:Button ID="BtnSuspender" runat="server" Text="Suspender" data-i18n="POLIZADETALLE_BTN_SUSPENDER" CssClass="btn btn-warning" OnClick="BtnSuspender_Click" ValidationGroup="Suspender" />
                                    <asp:Button ID="BtnReactivar" runat="server" Text="Reactivar" data-i18n="POLIZADETALLE_BTN_REACTIVAR" CssClass="btn btn-success" OnClick="BtnReactivar_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endCob">
                                <%: T("POLIZADETALLE_BTN_CAMBIAR_COB") %>
                            </button>
                        </h2>
                        <div id="endCob" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3">
                                    <asp:DropDownList ID="DdlNuevaCobertura" runat="server" CssClass="form-select" />
                                    <asp:RequiredFieldValidator ID="RfvNuevaCobertura" runat="server" ControlToValidate="DdlNuevaCobertura"
                                        InitialValue="" ErrorMessage="Seleccioná una cobertura" data-i18n="POLIZADETALLE_VAL_COBERTURA" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="CambiarCobertura" />
                                </div>
                                <asp:Button ID="BtnCambiarCob" runat="server" Text="Cambiar cobertura" data-i18n="POLIZADETALLE_BTN_CAMBIAR_COB" CssClass="btn btn-info text-white" OnClick="BtnCambiarCob_Click" ValidationGroup="CambiarCobertura" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endRen">
                                <%: T("POLIZADETALLE_BTN_RENOVAR") %>
                            </button>
                        </h2>
                        <div id="endRen" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><label class="form-label" for="<%= TxtMesesRenov.ClientID %>"><%: T("POLIZADETALLE_LBL_MESES") %></label>
                                    <asp:TextBox ID="TxtMesesRenov" runat="server" CssClass="form-control" Text="12" TextMode="Number" />
                                    <asp:RequiredFieldValidator ID="RfvMesesRenov" runat="server" ControlToValidate="TxtMesesRenov"
                                        ErrorMessage="Ingresá los meses" data-i18n="POLIZADETALLE_VAL_MESES" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Renovar" />
                                    <asp:RangeValidator ID="RvMesesRenov" runat="server" ControlToValidate="TxtMesesRenov"
                                        Type="Integer" MinimumValue="1" MaximumValue="60"
                                        ErrorMessage="Entre 1 y 60 meses" data-i18n="POLIZADETALLE_VAL_MESES_RANGO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Renovar" /></div>
                                <asp:Button ID="BtnRenovar" runat="server" Text="Renovar" data-i18n="POLIZADETALLE_BTN_RENOVAR" CssClass="btn btn-primary" OnClick="BtnRenovar_Click" ValidationGroup="Renovar" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endAlta">
                                <%: T("POLIZADETALLE_END_ALTA_VEH") %>
                            </button>
                        </h2>
                        <div id="endAlta" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3">
                                    <asp:DropDownList ID="DdlVehiculoAlta" runat="server" CssClass="form-select" />
                                    <asp:RequiredFieldValidator ID="RfvVehiculoAlta" runat="server" ControlToValidate="DdlVehiculoAlta"
                                        InitialValue="" ErrorMessage="Seleccioná un vehículo" data-i18n="POLIZADETALLE_VAL_VEHICULO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" />
                                </div>
                                <div class="mb-3"><label class="form-label" for="<%= TxtPrimaAlta.ClientID %>"><%: T("POLIZADETALLE_LBL_PRIMA_VEH") %></label>
                                    <asp:TextBox ID="TxtPrimaAlta" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvPrimaAlta" runat="server" ControlToValidate="TxtPrimaAlta"
                                        ErrorMessage="Ingresá la prima" data-i18n="POLIZADETALLE_VAL_PRIMA" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" />
                                    <asp:CompareValidator ID="CvPrimaAlta" runat="server" ControlToValidate="TxtPrimaAlta"
                                        Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                                        ErrorMessage="Debe ser un número válido" data-i18n="POLIZADETALLE_VAL_PRIMA_NUMERO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" />
                                    <asp:RangeValidator ID="RvPrimaAlta" runat="server" ControlToValidate="TxtPrimaAlta"
                                        Type="Double" CultureInvariantValues="true" MinimumValue="0.01" MaximumValue="999999999"
                                        ErrorMessage="Debe ser mayor a 0" data-i18n="VEHICULOS_VAL_VALOR_MAYOR" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" /></div>
                                <asp:Button ID="BtnAltaVeh" runat="server" Text="Agregar vehículo" data-i18n="POLIZADETALLE_BTN_AGREGAR_VEH" CssClass="btn btn-info text-white" OnClick="BtnAltaVeh_Click" ValidationGroup="AltaVehiculo" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <button class="accordion-button collapsed" type="button" data-bs-toggle="collapse" data-bs-target="#endCanc">
                                <%: T("POLIZADETALLE_BTN_CANCELAR_POL") %>
                            </button>
                        </h2>
                        <div id="endCanc" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><label class="form-label" for="<%= TxtMotivoCanc.ClientID %>"><%: T("POLIZADETALLE_LBL_MOTIVO_CANC") %></label>
                                    <asp:TextBox ID="TxtMotivoCanc" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvMotivoCanc" runat="server" ControlToValidate="TxtMotivoCanc"
                                        ErrorMessage="Indicá el motivo" data-i18n="POLIZADETALLE_VAL_MOTIVO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="CancelarPoliza" /></div>
                                <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar póliza" data-i18n="POLIZADETALLE_BTN_CANCELAR_POL" CssClass="btn btn-danger" OnClick="BtnCancelar_Click" ValidationGroup="CancelarPoliza" />
                            </div>
                        </div>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>

    <div class="card mt-3">
        <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("POLIZADETALLE_LBL_VERSIONES") %></h3></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridVersiones" runat="server" AutoGenerateColumns="false" CssClass="table table-striped align-middle mb-0"
                AllowPaging="true" PageSize="10" OnPageIndexChanging="GridVersiones_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="NumeroRevision" HeaderText="Rev" AccessibleHeaderText="POLIZADETALLE_COL_REV" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Endoso" AccessibleHeaderText="POLIZADETALLE_COL_ENDOSO">
                        <ItemTemplate><%#: TMotivo(Eval("NumeroEndoso")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="FechaVigencia" HeaderText="Vigencia" AccessibleHeaderText="POLIZADETALLE_COL_VIGENCIA" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="VEHICULOS_COL_TIPO">
                        <ItemTemplate><%#: TEnum(Eval("TipoEndoso")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="NombreCobertura" HeaderText="Cobertura" AccessibleHeaderText="POLIZADETALLE_COL_COBERTURA" />
                    <asp:BoundField DataField="Prima" HeaderText="Prima" AccessibleHeaderText="POLIZAS_COL_PRIMA" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:BoundField DataField="PrimaAjuste" HeaderText="Ajuste" AccessibleHeaderText="POLIZADETALLE_COL_AJUSTE" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Motivo" AccessibleHeaderText="POLIZADETALLE_COL_MOTIVO">
                        <ItemTemplate><%#: TMotivo(Eval("Motivo")) %></ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><%# T("POLIZADETALLE_VERSIONES_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <div class="card mt-3">
        <div class="card-header"><h3 class="h5 card-title mb-0"><%: T("POLIZADETALLE_LBL_ENDOSOS") %></h3></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridEndosos" runat="server" AutoGenerateColumns="false" CssClass="table table-striped align-middle mb-0"
                AllowPaging="true" PageSize="10" OnPageIndexChanging="GridEndosos_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="FechaEndoso" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="VEHICULOS_COL_TIPO">
                        <ItemTemplate><%#: TEnum(Eval("TipoEndoso")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Motivo" AccessibleHeaderText="POLIZADETALLE_COL_MOTIVO">
                        <ItemTemplate><%#: TMotivo(Eval("Motivo")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Antes" AccessibleHeaderText="POLIZADETALLE_COL_ANTES">
                        <ItemTemplate><%#: TDatosEndoso(Eval("DatosAnteriores")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Despues" AccessibleHeaderText="POLIZADETALLE_COL_DESPUES">
                        <ItemTemplate><%#: TDatosEndoso(Eval("DatosNuevos")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:CheckBoxField DataField="Revertido" HeaderText="Revertido" AccessibleHeaderText="POLIZADETALLE_COL_REVERTIDO" />
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><%# T("POLIZADETALLE_ENDOSOS_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
    </form>
</asp:Content>
