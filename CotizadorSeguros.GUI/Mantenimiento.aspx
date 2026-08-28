<%@ Page Title="Sistema en mantenimiento" Language="C#" AutoEventWireup="true" CodeBehind="Mantenimiento.aspx.cs" Inherits="CotizadorSeguros.GUI.Mantenimiento" %>

<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Sistema en mantenimiento</title>
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
</head>
<body class="bg-light">
    <form id="form1" runat="server">
        <div class="container" style="max-width: 840px; margin-top: 4rem;">
            <div class="text-center mb-4">
                <h1 class="h3 mb-2">Sistema en mantenimiento</h1>
                <p class="text-muted mb-0">El servicio no está disponible en este momento.</p>
            </div>

            <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

            <asp:Panel ID="PanelWebmaster" runat="server" Visible="false">
                <div class="card mb-3">
                    <div class="card-header">Qué se detectó</div>
                    <div class="card-body p-0 table-responsive">
                        <asp:Repeater ID="RepDetalle" runat="server">
                            <HeaderTemplate>
                                <table class="table table-sm mb-0 align-middle">
                                    <thead><tr><th style="width: 40%;">Dónde</th><th>Qué pasó</th></tr></thead>
                                    <tbody>
                            </HeaderTemplate>
                            <ItemTemplate>
                                <tr>
                                    <td class="text-nowrap"><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Ubicacion"))) %></strong></td>
                                    <td><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Problema"))) %></td>
                                </tr>
                            </ItemTemplate>
                            <FooterTemplate>
                                    </tbody>
                                </table>
                            </FooterTemplate>
                        </asp:Repeater>
                    </div>
                </div>

                <div class="card mb-3">
                    <div class="card-body d-flex justify-content-between align-items-center">
                        <div>
                            <strong>Recalcular dígito verificador</strong>
                            <div class="small text-muted">Aceptar los datos actuales como correctos.</div>
                        </div>
                        <asp:Button ID="BtnRecalcular" runat="server" Text="Recalcular"
                            CssClass="btn btn-warning" CausesValidation="false"
                            OnClientClick="return confirm('Aceptar los datos actuales como correctos?');"
                            OnClick="BtnRecalcular_Click" />
                    </div>
                </div>

                <div class="card">
                    <div class="card-header">Restaurar desde backup</div>
                    <div class="card-body p-0 table-responsive">
                        <asp:GridView ID="GridBackups" runat="server" AutoGenerateColumns="false"
                                      CssClass="table table-striped mb-0 align-middle"
                                      DataKeyNames="Ruta" OnRowCommand="GridBackups_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="FechaBackup"       HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                <asp:BoundField DataField="EtiquetaTipo"      HeaderText="Tipo" />
                                <asp:BoundField DataField="TamanioFormateado" HeaderText="Tamano" ItemStyle-CssClass="text-end" />
                                <asp:BoundField DataField="Ruta"              HeaderText="Archivo" />
                                <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server" CommandName="Restaurar"
                                            CommandArgument='<%# Eval("Ruta") %>'
                                            CssClass="btn btn-sm btn-warning" Text="Restaurar"
                                            Visible='<%# (bool)Eval("EsCompleto") %>'
                                            OnClientClick="return confirm('Esto REEMPLAZA la base actual con este backup y desconecta a todos los usuarios. Esta accion no se puede deshacer. Continuar?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate><div class="p-3 text-muted">Sin backups disponibles.</div></EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </asp:Panel>

            <div class="text-center mt-4">
                <a href="Logout.aspx" class="btn btn-link text-muted">Cerrar sesión</a>
            </div>
        </div>
    </form>
</body>
</html>
