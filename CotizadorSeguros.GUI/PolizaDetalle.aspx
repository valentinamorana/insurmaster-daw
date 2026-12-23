<%@ Page Title="Detalle de Póliza" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="PolizaDetalle.aspx.cs" Inherits="CotizadorSeguros.GUI.PolizaDetalle" ClaveTitulo="POLIZADETALLE_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-1"><asp:Label runat="server" Text="Póliza" data-i18n="POLIZADETALLE_LBL_POLIZA" /> <asp:Label ID="LitNumero" runat="server" Text="-" /></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <p><asp:HyperLink ID="LnkVolver" runat="server" NavigateUrl="Polizas.aspx" CssClass="btn btn-sm btn-outline-secondary">&laquo; <asp:Label runat="server" Text="Volver" data-i18n="BTN_VOLVER" /></asp:HyperLink></p>

    <div class="row g-3">
        <div class="col-md-6">
            <div class="card mb-3">
                <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Información" data-i18n="POLIZADETALLE_LBL_INFORMACION" /></h3></div>
                <div class="card-body p-0 table-responsive">
                    <%-- asp:Table (Toolbox): renderiza la misma <table> de Bootstrap. Los valores
                         son Label para que la vista Diseño muestre cada campo. --%>
                    <asp:Table ID="TablaInfo" runat="server" CssClass="table table-sm align-middle mb-0">
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3" Width="40%"><asp:Label runat="server" Text="Estado" data-i18n="COL_ESTADO" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitEstado" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3"><asp:Label runat="server" Text="Cliente" data-i18n="POLIZAS_COL_CLIENTE" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitCliente" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3"><asp:Label runat="server" Text="Producto" data-i18n="POLIZAS_COL_PRODUCTO" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitProducto" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3"><asp:Label runat="server" Text="Cobertura" data-i18n="POLIZADETALLE_COL_COBERTURA" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitCobertura" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3"><asp:Label runat="server" Text="Vigencia" data-i18n="POLIZADETALLE_COL_VIGENCIA" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitVigencia" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3"><asp:Label runat="server" Text="Prima anual" data-i18n="POLIZADETALLE_LBL_PRIMA_ANUAL" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitPrima" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3"><asp:Label ID="LitEtiquetaPeriodo" runat="server" Text="Total del período (12 meses)" data-i18n="POLIZADETALLE_LBL_TOTAL_PERIODO" data-i18n-arg="12" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitTotalPeriodo" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                        <asp:TableRow>
                            <asp:TableHeaderCell CssClass="ps-3"><asp:Label runat="server" Text="Forma de pago" data-i18n="POLIZAS_LBL_FORMA_PAGO" /></asp:TableHeaderCell>
                            <asp:TableCell><asp:Label ID="LitFormaPago" runat="server" Text="-" /></asp:TableCell>
                        </asp:TableRow>
                    </asp:Table>
                </div>
            </div>

            <div class="card">
                <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Vehiculos" data-i18n="CLIENTES_BTN_VEHICULOS" /></h3></div>
                <div class="card-body p-0 table-responsive">
                    <asp:GridView ID="GridVeh" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-striped align-middle mb-0"
                                  DataKeyNames="Id" OnRowCommand="GridVeh_RowCommand"
                                  AllowPaging="true" PageSize="10" OnPageIndexChanging="GridVeh_PageIndexChanging"
                                  PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                        <Columns>
                            <asp:TemplateField HeaderText="Patente" AccessibleHeaderText="VEHICULOS_COL_PATENTE" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Vehiculo.Patente") %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Vehiculo" AccessibleHeaderText="POLIZADETALLE_COL_VEHICULO">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Vehiculo.DescripcionCompleta") %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="PrimaVehiculo" HeaderText="Prima" AccessibleHeaderText="POLIZAS_COL_PRIMA" DataFormatString="{0:C2}" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                            <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                                <ItemTemplate>
                                    <asp:Label runat="server" CssClass='<%# CssActivo((object)Eval("FechaBaja") == null) %>' Text='<%# HttpUtility.HtmlEncode((object)Eval("FechaBaja") == null ? T("POLIZADETALLE_LBL_VEH_ACTIVO") : T("POLIZADETALLE_LBL_VEH_BAJA", MostrarFecha(Eval("FechaBaja")))) %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="BajaVehiculo" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Dar de baja" data-i18n="POLIZADETALLE_BTN_BAJA_VEH"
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
                <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Documento" data-i18n="POLIZADETALLE_LBL_DOCUMENTO" /></h3></div>
                <div class="card-body">
                    <asp:Button ID="BtnPdf" runat="server" Text="Descargar PDF" data-i18n="POLIZADETALLE_BTN_PDF" CssClass="btn btn-outline-secondary" OnClick="BtnPdf_Click" CausesValidation="false" />
                    <asp:HyperLink ID="LnkSiniestro" runat="server" CssClass="btn btn-outline-primary" Text="Denunciar siniestro" data-i18n="SINIESTROS_BTN_DENUNCIAR" />
                </div>
            </div>

            <asp:Panel ID="PanelEndosos" runat="server">
                <div class="accordion" id="accEndosos">
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <asp:HyperLink runat="server" NavigateUrl="#endSusp" CssClass="accordion-button collapsed text-decoration-none" role="button"
                                data-bs-toggle="collapse" data-bs-target="#endSusp" aria-expanded="false" aria-controls="endSusp"
                                Text="Suspender / Reactivar" data-i18n="POLIZADETALLE_END_SUSPENDER" />
                        </h2>
                        <div id="endSusp" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><asp:Label runat="server" AssociatedControlID="TxtMotivoSusp" CssClass="form-label" Text="Motivo (suspensión)" data-i18n="POLIZADETALLE_LBL_MOTIVO_SUSP" />
                                    <asp:TextBox ID="TxtMotivoSusp" runat="server" MaxLength="300" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvMotivoSusp" runat="server" ControlToValidate="TxtMotivoSusp"
                                        ErrorMessage="Indicá el motivo" data-i18n="POLIZADETALLE_VAL_MOTIVO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Suspender" /></div>
                                <div class="d-flex flex-wrap gap-2">
                                    <asp:Button ID="BtnSuspender" runat="server" Text="Suspender" data-i18n="POLIZADETALLE_BTN_SUSPENDER" CssClass="btn btn-primary" OnClick="BtnSuspender_Click" ValidationGroup="Suspender" />
                                    <asp:Button ID="BtnReactivar" runat="server" Text="Reactivar" data-i18n="POLIZADETALLE_BTN_REACTIVAR" CssClass="btn btn-primary" OnClick="BtnReactivar_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <asp:HyperLink runat="server" NavigateUrl="#endCob" CssClass="accordion-button collapsed text-decoration-none" role="button"
                                data-bs-toggle="collapse" data-bs-target="#endCob" aria-expanded="false" aria-controls="endCob"
                                Text="Cambiar cobertura" data-i18n="POLIZADETALLE_BTN_CAMBIAR_COB" />
                        </h2>
                        <div id="endCob" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3">
                                    <asp:Label runat="server" AssociatedControlID="DdlNuevaCobertura" CssClass="form-label" Text="Nueva cobertura" data-i18n="POLIZADETALLE_LBL_NUEVA_COBERTURA" />
                                    <asp:DropDownList ID="DdlNuevaCobertura" runat="server" CssClass="form-select" />
                                    <asp:RequiredFieldValidator ID="RfvNuevaCobertura" runat="server" ControlToValidate="DdlNuevaCobertura"
                                        InitialValue="" ErrorMessage="Seleccioná una cobertura" data-i18n="POLIZADETALLE_VAL_COBERTURA" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="CambiarCobertura" />
                                </div>
                                <asp:Button ID="BtnCambiarCob" runat="server" Text="Cambiar cobertura" data-i18n="POLIZADETALLE_BTN_CAMBIAR_COB" CssClass="btn btn-primary" OnClick="BtnCambiarCob_Click" ValidationGroup="CambiarCobertura" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <asp:HyperLink runat="server" NavigateUrl="#endRen" CssClass="accordion-button collapsed text-decoration-none" role="button"
                                data-bs-toggle="collapse" data-bs-target="#endRen" aria-expanded="false" aria-controls="endRen"
                                Text="Renovar" data-i18n="POLIZADETALLE_BTN_RENOVAR" />
                        </h2>
                        <div id="endRen" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><asp:Label runat="server" AssociatedControlID="TxtMesesRenov" CssClass="form-label" Text="Meses adicionales" data-i18n="POLIZADETALLE_LBL_MESES" />
                                    <asp:TextBox ID="TxtMesesRenov" runat="server" CssClass="form-control" Text="12" TextMode="Number" />
                                    <asp:RequiredFieldValidator ID="RfvMesesRenov" runat="server" ControlToValidate="TxtMesesRenov"
                                        ErrorMessage="Ingresá los meses" data-i18n="POLIZADETALLE_VAL_MESES" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Renovar" />
                                    <asp:RangeValidator ID="RvMesesRenov" runat="server" ControlToValidate="TxtMesesRenov"
                                        Type="Integer" MinimumValue="1" MaximumValue="24"
                                        ErrorMessage="Entre 1 y 24 meses" data-i18n="POLIZADETALLE_VAL_MESES_RANGO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="Renovar" /></div>
                                <asp:Button ID="BtnRenovar" runat="server" Text="Renovar" data-i18n="POLIZADETALLE_BTN_RENOVAR" CssClass="btn btn-primary" OnClick="BtnRenovar_Click" ValidationGroup="Renovar" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <asp:HyperLink runat="server" NavigateUrl="#endAlta" CssClass="accordion-button collapsed text-decoration-none" role="button"
                                data-bs-toggle="collapse" data-bs-target="#endAlta" aria-expanded="false" aria-controls="endAlta"
                                Text="Alta de vehículo en flota" data-i18n="POLIZADETALLE_END_ALTA_VEH" />
                        </h2>
                        <div id="endAlta" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3">
                                    <asp:Label runat="server" AssociatedControlID="DdlVehiculoAlta" CssClass="form-label" Text="Vehículo a agregar" data-i18n="POLIZADETALLE_LBL_VEHICULO_ALTA" />
                                    <asp:DropDownList ID="DdlVehiculoAlta" runat="server" CssClass="form-select" />
                                    <asp:RequiredFieldValidator ID="RfvVehiculoAlta" runat="server" ControlToValidate="DdlVehiculoAlta"
                                        InitialValue="" ErrorMessage="Seleccioná un vehículo" data-i18n="POLIZADETALLE_VAL_VEHICULO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="AltaVehiculo" />
                                </div>
                                <p class="form-text"><asp:Label runat="server" Text="La prima del vehículo la calcula el sistema con el producto, la cobertura y los factores de la póliza." data-i18n="POLIZADETALLE_LBL_PRIMA_AUTO" /></p>
                                <asp:Button ID="BtnAltaVeh" runat="server" Text="Agregar vehículo" data-i18n="POLIZADETALLE_BTN_AGREGAR_VEH" CssClass="btn btn-primary" OnClick="BtnAltaVeh_Click" ValidationGroup="AltaVehiculo" />
                            </div>
                        </div>
                    </div>
                    <div class="accordion-item">
                        <h2 class="accordion-header">
                            <asp:HyperLink runat="server" NavigateUrl="#endCanc" CssClass="accordion-button collapsed text-decoration-none" role="button"
                                data-bs-toggle="collapse" data-bs-target="#endCanc" aria-expanded="false" aria-controls="endCanc"
                                Text="Cancelar póliza" data-i18n="POLIZADETALLE_BTN_CANCELAR_POL" />
                        </h2>
                        <div id="endCanc" class="accordion-collapse collapse" data-bs-parent="#accEndosos">
                            <div class="accordion-body">
                                <div class="mb-3"><asp:Label runat="server" AssociatedControlID="TxtMotivoCanc" CssClass="form-label" Text="Motivo (obligatorio)" data-i18n="POLIZADETALLE_LBL_MOTIVO_CANC" />
                                    <asp:TextBox ID="TxtMotivoCanc" runat="server" MaxLength="300" CssClass="form-control" />
                                    <asp:RequiredFieldValidator ID="RfvMotivoCanc" runat="server" ControlToValidate="TxtMotivoCanc"
                                        ErrorMessage="Indicá el motivo" data-i18n="POLIZADETALLE_VAL_MOTIVO" CssClass="text-danger" Display="Dynamic"
                                        ValidationGroup="CancelarPoliza" /></div>
                                <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar póliza" data-i18n="POLIZADETALLE_BTN_CANCELAR_POL" CssClass="btn btn-outline-danger" OnClick="BtnCancelar_Click" ValidationGroup="CancelarPoliza" />
                            </div>
                        </div>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>

    <div class="card mt-3">
        <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Cuotas" data-i18n="CUOTAS_TIT" /></h3></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridCuotas" runat="server" AutoGenerateColumns="false" CssClass="table table-striped align-middle mb-0"
                AllowPaging="true" PageSize="12" OnPageIndexChanging="GridCuotas_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="Numero" HeaderText="Cuota" AccessibleHeaderText="CUOTAS_COL_NUMERO" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                    <asp:BoundField DataField="FechaVencimiento" HeaderText="Vence" AccessibleHeaderText="CUOTAS_COL_VENCE" DataFormatString="{0:d}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:BoundField DataField="Importe" HeaderText="Importe" AccessibleHeaderText="CUOTAS_COL_IMPORTE" DataFormatString="{0:C2}" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                        <ItemTemplate><asp:Label runat="server" CssClass='<%# CuotaCss(Container.DataItem) %>' Text='<%# HttpUtility.HtmlEncode(CuotaEstado(Container.DataItem)) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="FechaPago" HeaderText="Pagada el" AccessibleHeaderText="CUOTAS_COL_FECHA_PAGO" DataFormatString="{0:d}" NullDisplayText="-" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="Medio de pago" AccessibleHeaderText="CUOTAS_LBL_MEDIO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# CuotaMedio(Container.DataItem) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Acciones" AccessibleHeaderText="COL_ACCIONES" ItemStyle-CssClass="text-end text-nowrap" HeaderStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:HyperLink runat="server" CssClass="btn btn-sm btn-outline-primary" Visible='<%# CuotaPagable(Container.DataItem) %>'
                                NavigateUrl='<%# "CuotasVencidas.aspx?de=poliza&cuota=" + Eval("Id") %>' Text="Registrar pago" data-i18n="CUOTAS_BTN_PAGAR" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Esta póliza no tiene cuotas registradas." data-i18n="CUOTAS_POLIZA_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <div class="card mt-3">
        <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Historial de versiones" data-i18n="POLIZADETALLE_LBL_VERSIONES" /></h3></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridVersiones" runat="server" AutoGenerateColumns="false" CssClass="table table-striped align-middle mb-0"
                AllowPaging="true" PageSize="10" OnPageIndexChanging="GridVersiones_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="NumeroRevision" HeaderText="Rev" AccessibleHeaderText="POLIZADETALLE_COL_REV" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Endoso" AccessibleHeaderText="POLIZADETALLE_COL_ENDOSO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TMotivo(Eval("NumeroEndoso")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="FechaVigencia" HeaderText="Vigencia" AccessibleHeaderText="POLIZADETALLE_COL_VIGENCIA" DataFormatString="{0:d}" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="VEHICULOS_COL_TIPO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TEnum(Eval("TipoEndoso")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="NombreCobertura" HeaderText="Cobertura" AccessibleHeaderText="POLIZADETALLE_COL_COBERTURA" />
                    <asp:BoundField DataField="Prima" HeaderText="Prima" AccessibleHeaderText="POLIZAS_COL_PRIMA" DataFormatString="{0:C2}" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                    <asp:BoundField DataField="PrimaAjuste" HeaderText="Ajuste" AccessibleHeaderText="POLIZADETALLE_COL_AJUSTE" DataFormatString="{0:C2}" ItemStyle-CssClass="text-end" />
                    <asp:TemplateField HeaderText="Motivo" AccessibleHeaderText="POLIZADETALLE_COL_MOTIVO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TMotivo(Eval("Motivo")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin versiones." data-i18n="POLIZADETALLE_VERSIONES_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <div class="card mt-3">
        <div class="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
            <h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Historial de endosos" data-i18n="POLIZADETALLE_LBL_ENDOSOS" /></h3>
            <%-- Command (undo): visible solo si el ultimo endoso de la poliza lo hizo
                 esta sesion y sigue sin revertir, y el usuario tiene ENDOSAR_POLIZA. --%>
            <asp:Button ID="BtnDeshacer" runat="server" Text="Deshacer último endoso" data-i18n="POLIZADETALLE_BTN_DESHACER"
                CssClass="btn btn-sm btn-outline-danger" OnClick="BtnDeshacer_Click" CausesValidation="false" Visible="false" />
        </div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridEndosos" runat="server" AutoGenerateColumns="false" CssClass="table table-striped align-middle mb-0"
                AllowPaging="true" PageSize="10" OnPageIndexChanging="GridEndosos_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="FechaEndoso" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:g}" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="VEHICULOS_COL_TIPO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TEnum(Eval("TipoEndoso")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Motivo" AccessibleHeaderText="POLIZADETALLE_COL_MOTIVO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TMotivo(Eval("Motivo")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Antes" AccessibleHeaderText="POLIZADETALLE_COL_ANTES">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TDatosEndoso(Eval("DatosAnteriores")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Despues" AccessibleHeaderText="POLIZADETALLE_COL_DESPUES">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TDatosEndoso(Eval("DatosNuevos")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Revertido" AccessibleHeaderText="POLIZADETALLE_COL_REVERTIDO">
                        <ItemTemplate>
                            <asp:Label runat="server" CssClass='<%# CssMarca("revertido") %>' Visible='<%# (bool)Eval("Revertido") %>'
                                Text='<%# HttpUtility.HtmlEncode(T("POLIZADETALLE_LBL_REVERTIDO_EL", MostrarFechaHora(Eval("FechaReversion")))) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin endosos registrados." data-i18n="POLIZADETALLE_ENDOSOS_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
