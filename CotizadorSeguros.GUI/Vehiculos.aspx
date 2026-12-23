<%@ Page Title="Vehículos" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Vehiculos.aspx.cs" Inherits="CotizadorSeguros.GUI.Vehiculos" ClaveTitulo="VEHICULOS_TIT" %>
<%@ Register Src="~/CambiosRegistro.ascx" TagPrefix="im" TagName="CambiosRegistro" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfVehId" runat="server" Value="0" />
    <asp:HiddenField ID="HfVersion" runat="server" />
    <asp:HiddenField ID="HfClienteId" runat="server" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><asp:Label runat="server" Text="Vehículos" data-i18n="VEHICULOS_TIT" /></h2>
            <small class="text-muted"><asp:Label runat="server" Text="Unidades aseguradas por cliente" data-i18n="VEHICULOS_SUB" /> &middot; <asp:Label ID="LblCliente" runat="server" /></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo vehículo" data-i18n="VEHICULOS_BTN_NUEVO" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-6">
                    <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small mb-1" Text="Buscar" data-i18n="LBL_BUSCAR" />
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Patente, marca, modelo, motor o chasis" data-i18n-placeholder="VEHICULOS_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="DdlFiltroTipo" CssClass="form-label small mb-1" Text="Tipo" data-i18n="VEHICULOS_COL_TIPO" />
                    <asp:DropDownList ID="DdlFiltroTipo" runat="server" CssClass="form-select form-select-sm" />
                </div>
                <div class="col-md-3 d-flex gap-2">
                    <asp:Button ID="BtnBuscar" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-sm btn-outline-primary"
                        CausesValidation="false" OnClick="BtnBuscar_Click" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small></div>
        <div class="card-body p-0 table-responsive">
<asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                              DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                AllowPaging="true" PageSize="15" OnPageIndexChanging="Grid_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                    <Columns>
                        <asp:BoundField DataField="Patente" HeaderText="Patente" AccessibleHeaderText="VEHICULOS_COL_PATENTE" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                        <asp:BoundField DataField="DescripcionCompleta" HeaderText="Descripcion" AccessibleHeaderText="COL_DESCRIPCION" ItemStyle-CssClass="celda-descripcion" HeaderStyle-CssClass="celda-descripcion" />
                        <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="VEHICULOS_COL_TIPO">
                            <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TCodigo("TIPOVEHICULO_", Eval("TipoVehiculo")) %>' /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="ValorAsegurado" HeaderText="Valor aseg." AccessibleHeaderText="VEHICULOS_COL_VALOR" DataFormatString="{0:C0}" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                        <asp:TemplateField HeaderText="Acciones" AccessibleHeaderText="VEHICULOS_COL_ACCIONES">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                    OnClientClick='<%# ConfirmarBaja(Eval("Patente")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin vehiculos para este cliente." data-i18n="VEHICULOS_VACIO" /></div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalVehiculo" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloModal" runat="server" ClientIDMode="Static" Text="Nuevo vehículo" data-i18n="VEHICULOS_TIT_NUEVO" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <%-- Pestanas solo al editar: un alta todavia no tiene historial (M-05) --%>
                    <asp:PlaceHolder ID="PhPestanas" runat="server" Visible="false">
                        <ul class="nav nav-tabs mb-3" role="tablist">
                            <li class="nav-item" role="presentation"><asp:HyperLink runat="server" NavigateUrl="#panelDatos" CssClass="nav-link active" data-bs-toggle="tab" role="tab" aria-controls="panelDatos" aria-selected="true" Text="Datos" data-i18n="CAMBIOS_PESTANA_DATOS" /></li>
                            <li class="nav-item" role="presentation"><asp:HyperLink runat="server" NavigateUrl="#panelCambios" CssClass="nav-link" data-bs-toggle="tab" role="tab" aria-controls="panelCambios" aria-selected="false" Text="Historial de cambios" data-i18n="CAMBIOS_TIT" /></li>
                        </ul>
                    </asp:PlaceHolder>
                    <div class="tab-content">
                    <div class="tab-pane show active" id="panelDatos">                    <div class="row g-3">
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtPatente" CssClass="form-label" Text="Patente" data-i18n="VEHICULOS_COL_PATENTE" />
                            <asp:TextBox ID="TxtPatente" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvPatente" runat="server" ControlToValidate="TxtPatente"
                                ErrorMessage="Patente requerida" data-i18n="VEHICULOS_VAL_PATENTE" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RegularExpressionValidator ID="RevPatente" runat="server" ControlToValidate="TxtPatente"
                                ValidationExpression="^([A-Za-z]{3}[0-9]{3}|[A-Za-z]{2}[0-9]{3}[A-Za-z]{2}|[0-9]{3}[A-Za-z]{3}|[A-Za-z][0-9]{3}[A-Za-z]{3})$"
                                ErrorMessage="Patente inválida" data-i18n="VEHICULOS_VAL_PATENTE_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtMarca" CssClass="form-label" Text="Marca" data-i18n="VEHICULOS_LBL_MARCA" />
                            <%-- Combobox: sugiere las marcas del catalogo (datalist) pero admite cualquier valor. --%>
                            <asp:TextBox ID="TxtMarca" runat="server" CssClass="form-control" list="dlMarcas" autocomplete="off" />
                            <datalist id="dlMarcas"><asp:Literal ID="LitMarcas" runat="server" /></datalist>
                            <asp:RequiredFieldValidator ID="RfvMarca" runat="server" ControlToValidate="TxtMarca"
                                ErrorMessage="Marca requerida" data-i18n="VEHICULOS_VAL_MARCA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RegularExpressionValidator ID="RevMarca" runat="server" ControlToValidate="TxtMarca"
                                ValidationExpression="^(?=.*[a-zA-ZÀ-ÖØ-öø-ÿ0-9])[a-zA-ZÀ-ÖØ-öø-ÿ0-9 .\-]{2,50}$"
                                ErrorMessage="Marca inválida" data-i18n="VEHICULOS_VAL_MARCA_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtModelo" CssClass="form-label" Text="Modelo" data-i18n="VEHICULOS_LBL_MODELO" />
                            <%-- Las opciones las carga el script del final segun la marca elegida. --%>
                            <asp:TextBox ID="TxtModelo" runat="server" CssClass="form-control" list="dlModelos" autocomplete="off" />
                            <datalist id="dlModelos"></datalist>
                            <asp:RequiredFieldValidator ID="RfvModelo" runat="server" ControlToValidate="TxtModelo"
                                ErrorMessage="Modelo requerido" data-i18n="VEHICULOS_VAL_MODELO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RegularExpressionValidator ID="RevModelo" runat="server" ControlToValidate="TxtModelo"
                                ValidationExpression="^(?=.*[a-zA-ZÀ-ÖØ-öø-ÿ0-9])[a-zA-ZÀ-ÖØ-öø-ÿ0-9 .\-]{1,50}$"
                                ErrorMessage="Modelo inválido" data-i18n="VEHICULOS_VAL_MODELO_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="DdlAnio" CssClass="form-label" Text="Año de fabricación" data-i18n="VEHICULOS_LBL_ANIO" />
                            <%-- Los anios (del proximo a 1950) se cargan en Page_Load; el rango lo valida BO_Vehiculo. --%>
                            <asp:DropDownList ID="DdlAnio" runat="server" CssClass="form-select" />
                            <asp:RequiredFieldValidator ID="RfvAnio" runat="server" ControlToValidate="DdlAnio" InitialValue=""
                                ErrorMessage="Anio requerido" data-i18n="VEHICULOS_VAL_ANIO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="DdlTipo" CssClass="form-label" Text="Tipo" data-i18n="VEHICULOS_COL_TIPO" />
                            <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select">
                                <asp:ListItem Value="SEDAN" data-i18n="TIPOVEHICULO_SEDAN">Sedán</asp:ListItem>
                                <asp:ListItem Value="FAMILIAR" data-i18n="TIPOVEHICULO_FAMILIAR">Familiar</asp:ListItem>
                                <asp:ListItem Value="SUV" data-i18n="TIPOVEHICULO_SUV">SUV</asp:ListItem>
                                <asp:ListItem Value="CAMIONETA" data-i18n="TIPOVEHICULO_CAMIONETA">Camioneta</asp:ListItem>
                                <asp:ListItem Value="COMERCIAL" data-i18n="TIPOVEHICULO_COMERCIAL">Comercial</asp:ListItem>
                                <asp:ListItem Value="DEPORTIVO" data-i18n="TIPOVEHICULO_DEPORTIVO">Deportivo</asp:ListItem>
                                <asp:ListItem Value="COUPE" data-i18n="TIPOVEHICULO_COUPE">Coupé</asp:ListItem>
                                <asp:ListItem Value="PREMIUM" data-i18n="TIPOVEHICULO_PREMIUM">Premium</asp:ListItem>
                                <asp:ListItem Value="LUJO" data-i18n="TIPOVEHICULO_LUJO">Lujo</asp:ListItem>
                                <asp:ListItem Value="MOTO" data-i18n="TIPOVEHICULO_MOTO">Moto</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtMotor" CssClass="form-label" Text="Número de motor" data-i18n="VEHICULOS_LBL_MOTOR" />
                            <asp:TextBox ID="TxtMotor" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevMotor" runat="server" ControlToValidate="TxtMotor"
                                ValidationExpression="^[A-Za-z0-9\-\.]{5,30}$"
                                ErrorMessage="Motor inválido" data-i18n="VEHICULOS_VAL_MOTOR_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtChasis" CssClass="form-label" Text="Número de chasis" data-i18n="VEHICULOS_LBL_CHASIS" />
                            <asp:TextBox ID="TxtChasis" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevChasis" runat="server" ControlToValidate="TxtChasis"
                                ValidationExpression="^[A-HJ-NPR-Za-hj-npr-z0-9]{11,17}$"
                                ErrorMessage="Chasis inválido" data-i18n="VEHICULOS_VAL_CHASIS_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                        <div class="col-md-6"><asp:Label runat="server" AssociatedControlID="TxtValorMercado" CssClass="form-label" Text="Valor de mercado" data-i18n="VEHICULOS_LBL_VALOR_MERCADO" />
                            <asp:TextBox ID="TxtValorMercado" runat="server" CssClass="form-control" TextMode="Number" step="0.01" />
                            <asp:RequiredFieldValidator ID="RfvValor" runat="server" ControlToValidate="TxtValorMercado"
                                ErrorMessage="Valor de mercado requerido" data-i18n="VEHICULOS_VAL_VALOR" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:RegularExpressionValidator ID="CvValor" runat="server" ControlToValidate="TxtValorMercado" ValidationExpression="^\s*[0-9]{1,12}([.,][0-9]{1,4})?\s*$"
                                ErrorMessage="Debe ser un numero valido" data-i18n="VEHICULOS_VAL_VALOR_NUMERO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                            <asp:CustomValidator ID="RvValor" runat="server" ControlToValidate="TxtValorMercado" OnServerValidate="ValidarRangoDecimal" data-min="1" data-max="999999999"
                                ErrorMessage="Debe ser mayor a 0" data-i18n="VEHICULOS_VAL_VALOR_MAYOR" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="VehForm" />
                        </div>
                    </div>
                    </div>
                    <div class="tab-pane" id="panelCambios"><im:CambiosRegistro ID="Cambios" runat="server" /></div>
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-outline-secondary" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear vehículo" data-i18n="VEHICULOS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="VehForm" />
                </div>
            </div>
        </div>
    </div>

    <%-- Catalogo marca -> modelos (CatalogoVehiculos), serializado una sola vez.
         Es JSON con < > & ' escapados: no se interpreta como HTML ni como script. --%>
    <script type="application/json" id="catalogoVehiculos"><%= CatalogoJson %></script>
    <script>
        // Filtra las sugerencias de Modelo segun la Marca. Solo cambia la lista:
        // el TextBox de modelo conserva lo que tenga (en edicion, aunque no este
        // en el catalogo) y se puede seguir tipeando un valor nuevo.
        (function () {
            var fuente = document.getElementById('catalogoVehiculos');
            var marca = document.getElementById('<%= TxtMarca.ClientID %>');
            var lista = document.getElementById('dlModelos');
            if (!fuente || !marca || !lista) { return; }

            var catalogo;
            try { catalogo = JSON.parse(fuente.textContent || '{}'); } catch (e) { return; }

            // "citroen", "CITROËN" y " Citroën " son la misma marca.
            function normalizar(texto) {
                var s = (texto || '').trim().toUpperCase();
                return s.normalize ? s.normalize('NFD').replace(/[\u0300-\u036f]/g, '') : s;
            }

            var modelosPorMarca = {};
            Object.keys(catalogo).forEach(function (m) { modelosPorMarca[normalizar(m)] = catalogo[m]; });

            var ultima = null;
            function actualizarModelos() {
                var clave = normalizar(marca.value);
                if (clave === ultima) { return; }
                ultima = clave;
                while (lista.firstChild) { lista.removeChild(lista.firstChild); }
                (modelosPorMarca[clave] || []).forEach(function (modelo) {
                    var opcion = document.createElement('option');
                    opcion.value = modelo;
                    lista.appendChild(opcion);
                });
            }

            marca.addEventListener('input', actualizarModelos);
            marca.addEventListener('change', actualizarModelos);
            // Al editar, o al volver con un error de validacion, la marca ya viene cargada.
            actualizarModelos();
        })();
    </script>
</asp:Content>
