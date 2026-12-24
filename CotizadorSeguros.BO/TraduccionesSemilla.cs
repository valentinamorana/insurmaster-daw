using System.Collections.Generic;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Fuente unica de los textos del sistema en los idiomas de fabrica.
    // DatosSemilla la vuelca a la tabla Traduccion en cada arranque, insertando
    // solo las claves que falten: lo que el ABM ya edito no se pisa.
    //
    // Convencion de claves (igual que el sistema de escritorio): MODULO_TIPO_NOMBRE.
    // Las claves COMUN se reutilizan en todas las pantallas.
    public static partial class TraduccionesSemilla
    {
        public const string CodigoEspanol = "es";
        public const string CodigoIngles = "en";

        public static readonly Idioma[] Idiomas =
        {
            new Idioma(CodigoEspanol, "Español") { EsDefecto = true },
            new Idioma(CodigoIngles, "English")
        };

        public sealed class Entrada
        {
            public string Clave { get; }
            public string Modulo { get; }
            private readonly string _es;
            private readonly string _en;

            public Entrada(string modulo, string clave, string es, string en)
            {
                Modulo = modulo;
                Clave = clave;
                _es = es;
                _en = en;
            }

            public string Texto(string codigoIdioma) => codigoIdioma == CodigoIngles ? _en : _es;
        }

        private static readonly List<Entrada> _entradas = new List<Entrada>();
        public static IReadOnlyList<Entrada> Entradas => _entradas;

        private static void A(string modulo, string clave, string es, string en) =>
            _entradas.Add(new Entrada(modulo, clave, es, en));

        private static Dictionary<string, Entrada> _porClave;

        // Texto de fabrica de una clave (null si no existe). Lo usa SujetoIdioma
        // como ultimo recurso cuando la base no tiene la clave o no esta
        // disponible; sin idioma conocido devuelve el espanol.
        public static string TextoDeFabrica(string clave, string codigoIdioma)
        {
            if (string.IsNullOrEmpty(clave)) return null;
            var indice = _porClave;
            if (indice == null)
            {
                indice = new Dictionary<string, Entrada>();
                foreach (var e in _entradas) indice[e.Clave] = e;
                _porClave = indice;
            }
            return indice.TryGetValue(clave, out var entrada) ? entrada.Texto(codigoIdioma ?? CodigoEspanol) : null;
        }

        static TraduccionesSemilla()
        {
            Comun();
            Menu();
            Login();
            Patentes();
            PantallaIdiomas();
            Coberturas();
            Productos();
            Factores();
            Descuentos();
            Usuarios();
            Familias();
            Bitacora();
            Backup();
            Dashboard();
            Error();
            Mantenimiento();
            Clientes();
            Vehiculos();
            Cotizaciones();
            Polizas();
            PolizaDetalle();
            Cotizar();
            ErroresNegocio();
            Endosos();
            Catalogos();
            Pdf();
            Integridad();
            ComponentesDeFabrica();
            ModulosBitacora();
            DatosEndoso();
            SeguridadUsuarios();
            SesionesActivas();
            DobleFactor();
            Chatbot();
            Incidencias();
            RecuperacionClave();
            TextosAuditoria();
            Reportes();
            ConfiguracionYApariencia();
            Siniestros();
            Cuotas();
            Cambios();
            AlertasCorreo();
            TextosAnterioresDeFabrica();
        }

        // -------- Configuracion del webmaster, modo oscuro y accesibilidad (RF-09) --------
        private static void ConfiguracionYApariencia()
        {
            const string M = "CONFIGURACION";
            A(M, "MENU_CONFIGURACION", "Configuración", "Settings");
            A(M, "BITACORA_MOD_CONFIGURACION", "Configuración", "Settings");
            A(M, "MENU_TEMA_OSCURO", "Modo oscuro", "Dark mode");
            A(M, "MENU_TEMA_CLARO", "Modo claro", "Light mode");
            A(M, "MENU_SALTAR_CONTENIDO", "Saltar al contenido", "Skip to content");

            A(M, "CONFIG_TIT", "Configuración", "Settings");
            A(M, "CONFIG_SUB", "Valores de seguridad del sistema. Cada cambio queda registrado en la bitácora.",
                               "System security values. Every change is recorded in the audit log.");
            A(M, "CONFIG_REVISAR", "Revisá los valores marcados.", "Check the highlighted values.");
            A(M, "CONFIG_BTN_GUARDAR", "Guardar", "Save");
            A(M, "CONFIG_BTN_DESHACER", "Deshacer cambios", "Discard changes");
            A(M, "CONFIG_RANGO", "Entre {0} y {1}; por defecto, {2}.", "Between {0} and {1}; default {2}.");
            A(M, "CONFIG_MSG_GUARDADO", "Se guardaron {0} cambios.", "{0} changes saved.");
            A(M, "CONFIG_MSG_SIN_CAMBIOS", "No había cambios para guardar.", "There were no changes to save.");
            A(M, "CONFIG_UNIDAD_MINUTOS", "minutos", "minutes");
            A(M, "CONFIG_UNIDAD_INTENTOS", "intentos", "attempts");
            A(M, "CONFIG_UNIDAD_USUARIOS", "usuarios", "users");

            A(M, "CONFIG_SESION_MINUTOS", "Tiempo de sesión", "Session timeout");
            A(M, "CONFIG_SESION_MINUTOS_AYUDA", "Minutos sin actividad hasta que la sesión se cierra. Rige desde el próximo ingreso.",
                                                "Minutes of inactivity before the session ends. Applies from the next sign-in.");
            A(M, "CONFIG_LOGIN_INTENTOS_BLOQUEO", "Intentos antes del bloqueo", "Attempts before lockout");
            A(M, "CONFIG_LOGIN_INTENTOS_BLOQUEO_AYUDA", "Contraseñas incorrectas seguidas que bloquean la cuenta.",
                                                        "Consecutive wrong passwords that lock the account.");
            A(M, "CONFIG_SEGURIDAD_IP_FALLOS", "Fallos desde una IP", "Failures from one IP");
            A(M, "CONFIG_SEGURIDAD_IP_FALLOS_AYUDA", "Ingresos fallidos desde una misma IP, dentro de la ventana, que bloquean esa IP.",
                                                     "Failed sign-ins from the same IP, within the window, that block that IP.");
            A(M, "CONFIG_SEGURIDAD_IP_USUARIOS", "Usuarios distintos desde una IP", "Different users from one IP");
            A(M, "CONFIG_SEGURIDAD_IP_USUARIOS_AYUDA", "Usuarios distintos probados desde una misma IP, dentro de la ventana, que bloquean esa IP.",
                                                       "Different users tried from the same IP, within the window, that block that IP.");
            A(M, "CONFIG_SEGURIDAD_IP_VENTANA_MINUTOS", "Ventana de detección", "Detection window");
            A(M, "CONFIG_SEGURIDAD_IP_VENTANA_MINUTOS_AYUDA", "Período en el que se cuentan los fallos y los usuarios de una IP.",
                                                              "Period in which failures and users from one IP are counted.");
            A(M, "CONFIG_SEGURIDAD_IP_BLOQUEO_MINUTOS", "Duración del bloqueo de IP", "IP block duration");
            A(M, "CONFIG_SEGURIDAD_IP_BLOQUEO_MINUTOS_AYUDA", "Minutos que una IP queda bloqueada.", "Minutes an IP stays blocked.");
            A(M, "CONFIG_RECUPERACION_MINUTOS", "Vigencia del link de recuperación", "Recovery link lifetime");
            A(M, "CONFIG_RECUPERACION_MINUTOS_AYUDA", "Minutos que vale el link para restablecer la contraseña.",
                                                      "Minutes the password reset link is valid.");

            A(M, "ERR_CONFIG_RANGO", "{0}: ingresá un número entero entre {1} y {2}.", "{0}: enter a whole number between {1} and {2}.");
            A(M, "ERR_CONFIG_CLAVE", "Hay un valor de configuración desconocido.", "There is an unknown setting.");
            A(M, "ERR_CONFIG_GUARDAR", "No se pudo guardar la configuración. Probá de nuevo.", "The settings could not be saved. Try again.");
        }

        // -------- Alertas por correo (M-03) --------
        private static void AlertasCorreo()
        {
            const string M = "ALERTAS";
            A(M, "ALERTA_CORREO_ASUNTO", "InsurMaster: incidencia crítica {0}", "InsurMaster: critical incident {0}");
            A(M, "ALERTA_CORREO_CUERPO",
                "Se abrió una incidencia crítica en InsurMaster.\r\n\r\nNúmero: {0}\r\nTipo: {1}\r\nFecha: {2}\r\n\r\nIniciá sesión y mirá el detalle en:\r\n{3}\r\n\r\nSi se repite, los eventos nuevos se suman a esta incidencia sin mandar otro correo.",
                "A critical incident was opened in InsurMaster.\r\n\r\nNumber: {0}\r\nType: {1}\r\nDate: {2}\r\n\r\nSign in and see the details at:\r\n{3}\r\n\r\nIf it happens again, new events are added to this incident without sending another email.");
            A(M, "ALERTA_CORREO_SIN_LINK", "Menú Seguridad, Incidencias", "Security menu, Incidents");
            A(M, "CONFIG_ALERTAS_CORREO", "Alertas por correo", "Email alerts");
            A(M, "CONFIG_ALERTAS_CORREO_AYUDA", "Avisa a los webmasters por correo cuando se abre una incidencia crítica: 1 activadas, 0 desactivadas.", "Emails the webmasters when a critical incident is opened: 1 on, 0 off.");
            A(M, "CONFIG_UNIDAD_SI_NO", "1 = sí, 0 = no", "1 = yes, 0 = no");
            // Correo de prueba (M-07)
            A(M, "CORREOPRUEBA_TIT", "Correo", "Email");
            A(M, "CORREOPRUEBA_SUB", "Manda un correo a tu propio email para comprobar que el servidor de correo funciona.", "Sends an email to your own address to check that the mail server works.");
            A(M, "CORREOPRUEBA_BTN", "Enviar correo de prueba", "Send test email");
            A(M, "CORREOPRUEBA_ASUNTO", "InsurMaster: correo de prueba", "InsurMaster: test email");
            A(M, "CORREOPRUEBA_CUERPO", "Este es un correo de prueba de InsurMaster, enviado el {0}. Si lo recibiste, el servidor de correo está bien configurado.", "This is an InsurMaster test email, sent on {0}. If you received it, the mail server is configured correctly.");
            A(M, "CORREOPRUEBA_MSG_ENVIADO", "El servidor de correo aceptó el mensaje para {0}. Si no llega en unos minutos, revisá la carpeta de correo no deseado.", "The mail server accepted the message for {0}. If it does not arrive in a few minutes, check the spam folder.");
            A(M, "CORREOPRUEBA_MSG_CARPETA", "El sistema está en modo Carpeta: el correo se guardó como archivo .eml y no se envió.", "The system is in Folder mode: the email was saved as an .eml file and was not sent.");
            A(M, "CORREOPRUEBA_ERR_SIN_EMAIL", "Tu usuario no tiene un email válido cargado.", "Your user has no valid email address.");
            A(M, "CORREOPRUEBA_ERR_CONFIGURACION", "Falta configurar el servidor de correo: revisá las variables de entorno INSURMASTER_SMTP_HOST, INSURMASTER_SMTP_USUARIO, INSURMASTER_SMTP_CLAVE e INSURMASTER_CORREO_REMITENTE.", "The mail server is not configured: check the environment variables INSURMASTER_SMTP_HOST, INSURMASTER_SMTP_USUARIO, INSURMASTER_SMTP_CLAVE and INSURMASTER_CORREO_REMITENTE.");
            A(M, "CORREOPRUEBA_ERR_CREDENCIALES", "El servidor de correo rechazó el usuario o la contraseña.", "The mail server rejected the username or password.");
            A(M, "CORREOPRUEBA_ERR_CONEXION", "No se pudo conectar con el servidor de correo. Revisá el servidor, el puerto y si usa SSL.", "Could not connect to the mail server. Check the server, the port and whether it uses SSL.");
            A(M, "CORREOPRUEBA_ERR_DESTINATARIO", "El servidor de correo rechazó la dirección de destino.", "The mail server rejected the recipient address.");
            A(M, "CORREOPRUEBA_ERR_ENVIO", "El servidor de correo no aceptó el mensaje. Revisá el remitente, el usuario y la contraseña configurados.", "The mail server did not accept the message. Check the configured sender, username and password.");
        }

        // -------- Historial de cambios (M-05) --------
        private static void Cambios()
        {
            const string M = "CAMBIOS";
            A(M, "CAMBIOS_TIT", "Historial de cambios", "Change history");
            A(M, "BITACORA_MOD_HISTORIAL", "Historial de cambios", "Change history");
            A(M, "CAMBIOS_SUB", "Qué valor tenía y cuál tiene cada campo modificado de clientes, vehículos, usuarios, catálogos y configuración. Las contraseñas no se registran.", "The previous and new value of every modified field of customers, vehicles, users, catalogs and settings. Passwords are never recorded.");
            A(M, "CAMBIOS_PESTANA_DATOS", "Datos", "Details");
            A(M, "CAMBIOS_VACIO", "Sin cambios registrados.", "No recorded changes.");
            A(M, "CAMBIOS_LBL_TODAS", "(Todas)", "(All)");
            A(M, "CAMBIOS_LBL_SISTEMA", "Sistema", "System");
            A(M, "CAMBIOS_COL_USUARIO", "Usuario", "User");
            A(M, "CAMBIOS_COL_TABLA", "Tabla", "Table");
            A(M, "CAMBIOS_COL_REGISTRO", "Registro", "Record");
            A(M, "CAMBIOS_COL_CAMPO", "Campo", "Field");
            A(M, "CAMBIOS_COL_ANTERIOR", "Antes", "Before");
            A(M, "CAMBIOS_COL_NUEVO", "Después", "After");
            A(M, "CAMBIOS_PDF_TOTAL", "{0} cambio(s)", "{0} change(s)");
            A(M, "CAMBIOS_PDF_PARCIAL", "Los {0} cambios más recientes de {1}", "The {0} most recent changes out of {1}");
            A(M, "CAMBIOS_TABLA_CLIENTE", "Cliente", "Customer");
            A(M, "CAMBIOS_TABLA_VEHICULO", "Vehículo", "Vehicle");
            A(M, "CAMBIOS_TABLA_USUARIO", "Usuario", "User");
            A(M, "CAMBIOS_TABLA_PRODUCTO", "Producto", "Product");
            A(M, "CAMBIOS_TABLA_TIPOCOBERTURA", "Cobertura", "Coverage");
            A(M, "CAMBIOS_TABLA_FACTORRIESGO", "Factor de riesgo", "Risk factor");
            A(M, "CAMBIOS_TABLA_DESCUENTO", "Descuento", "Discount");
            A(M, "CAMBIOS_TABLA_CONFIGURACION", "Configuración", "Settings");
            A(M, "CAMBIOS_CAMPO_DNI", "DNI", "National ID");
            A(M, "CAMBIOS_CAMPO_NOMBRE", "Nombre", "Name");
            A(M, "CAMBIOS_CAMPO_APELLIDO", "Apellido", "Last name");
            A(M, "CAMBIOS_CAMPO_FECHANACIMIENTO", "Fecha de nacimiento", "Date of birth");
            A(M, "CAMBIOS_CAMPO_EMAIL", "Email", "Email");
            A(M, "CAMBIOS_CAMPO_TELEFONO", "Teléfono", "Phone");
            A(M, "CAMBIOS_CAMPO_DIRECCION", "Dirección", "Address");
            A(M, "CAMBIOS_CAMPO_CODIGOPOSTAL", "Zona", "Zone");
            A(M, "CAMBIOS_CAMPO_ANTECEDENTESNEGATIVOS", "Antecedentes negativos", "Negative record");
            A(M, "CAMBIOS_CAMPO_VALIDADO", "Validado", "Validated");
            A(M, "CAMBIOS_CAMPO_REQUIEREAPROBACIONESPECIAL", "Requiere aprobación especial", "Requires special approval");
            A(M, "CAMBIOS_CAMPO_ACTIVO", "Activo", "Active");
            A(M, "CAMBIOS_CAMPO_CLIENTEID", "N.º de cliente", "Customer no.");
            A(M, "CAMBIOS_CAMPO_PATENTE", "Patente", "License plate");
            A(M, "CAMBIOS_CAMPO_MARCA", "Marca", "Make");
            A(M, "CAMBIOS_CAMPO_MODELO", "Modelo", "Model");
            A(M, "CAMBIOS_CAMPO_ANIOFABRICACION", "Año de fabricación", "Year of manufacture");
            A(M, "CAMBIOS_CAMPO_NUMEROMOTOR", "Número de motor", "Engine number");
            A(M, "CAMBIOS_CAMPO_NUMEROCHASIS", "Número de chasis", "Chassis number");
            A(M, "CAMBIOS_CAMPO_TIPOVEHICULO", "Tipo de vehículo", "Vehicle type");
            A(M, "CAMBIOS_CAMPO_VALORMERCADO", "Valor de mercado", "Market value");
            A(M, "CAMBIOS_CAMPO_VALORASEGURADO", "Valor asegurado", "Insured value");
            A(M, "CAMBIOS_CAMPO_NOMBREUSUARIO", "Nombre de usuario", "Username");
            A(M, "CAMBIOS_CAMPO_BLOQUEADO", "Bloqueado", "Locked");
            A(M, "CAMBIOS_CAMPO_BLOQUEOMANUAL", "Bloqueo manual", "Manual lock");
            A(M, "CAMBIOS_CAMPO_DEBECAMBIARCLAVE", "Cambio de contraseña pendiente", "Password change pending");
            A(M, "CAMBIOS_CAMPO_TIPOSEGURO", "Tipo de seguro", "Insurance type");
            A(M, "CAMBIOS_CAMPO_PRIMABASE", "Prima base", "Base premium");
            A(M, "CAMBIOS_CAMPO_EDADMINIMA", "Edad mínima", "Minimum age");
            A(M, "CAMBIOS_CAMPO_EDADMAXIMA", "Edad máxima", "Maximum age");
            A(M, "CAMBIOS_CAMPO_ANIOMINIMOVEHICULO", "Año mínimo del vehículo", "Minimum vehicle year");
            A(M, "CAMBIOS_CAMPO_DESCRIPCION", "Descripción", "Description");
            A(M, "CAMBIOS_CAMPO_TIPO", "Tipo", "Type");
            A(M, "CAMBIOS_CAMPO_PORCENTAJEPRIMA", "Porcentaje de la prima", "Premium percentage");
            A(M, "CAMBIOS_CAMPO_MONTOFIJO", "Monto fijo", "Fixed amount");
            A(M, "CAMBIOS_CAMPO_FRANQUICIA", "Franquicia", "Deductible");
            A(M, "CAMBIOS_CAMPO_LIMITECOBERTURA", "Límite de cobertura", "Coverage limit");
            A(M, "CAMBIOS_CAMPO_SUMAASEGURADA", "Suma asegurada", "Insured sum");
            A(M, "CAMBIOS_CAMPO_CLAVE", "Clave", "Key");
            A(M, "CAMBIOS_CAMPO_MULTIPLICADOR", "Multiplicador", "Multiplier");
            A(M, "CAMBIOS_CAMPO_CODIGO", "Código", "Code");
            A(M, "CAMBIOS_CAMPO_VALOR", "Valor", "Value");
            A(M, "CAMBIOS_CAMPO_VALOREXTRA", "Valor extra", "Extra value");
            A(M, "CAMBIOS_CAMPO_MONTOMINIMO", "Monto mínimo", "Minimum amount");
            A(M, "CAMBIOS_CAMPO_FECHAINICIOVIGENCIA", "Vigente desde", "Valid from");
            A(M, "CAMBIOS_CAMPO_FECHAFINVIGENCIA", "Vigente hasta", "Valid until");
            A(M, "CAMBIOS_CAMPO_REQUIEREAPROBACION", "Requiere aprobación", "Requires approval");
            A(M, "CAMBIOS_CAMPO_CANTIDADSINIESTROS", "Cantidad de siniestros", "Number of claims");
        }

        // -------- Cuotas y mora (M-04) --------
        private static void Cuotas()
        {
            const string M = "CUOTAS";
            A(M, "MENU_CUOTAS", "Cuotas", "Installments");
            A(M, "PATENTE_REGISTRAR_PAGO", "Registrar pagos de cuotas", "Record installment payments");
            A(M, "BITACORA_MOD_CUOTAS", "Cuotas", "Installments");
            A(M, "CUOTAS_TIT", "Cuotas", "Installments");
            A(M, "CUOTAS_TIT_VENCIDAS", "Cuotas vencidas", "Overdue installments");
            A(M, "CUOTAS_SUB_VENCIDAS", "Cuotas sin pagar con el vencimiento pasado. Con más de {0} días de atraso, la póliza se suspende hasta que se pagan todas las vencidas.", "Unpaid installments past their due date. After more than {0} days late, the policy is suspended until all overdue ones are paid.");
            A(M, "CUOTAS_TIT_PAGO", "Pago de la cuota {0}/{1} de la póliza {2}", "Payment of installment {0}/{1} of policy {2}");
            A(M, "CUOTAS_COL_NUMERO", "Cuota", "Installment");
            A(M, "CUOTAS_COL_VENCE", "Vence", "Due");
            A(M, "CUOTAS_COL_IMPORTE", "Importe", "Amount");
            A(M, "CUOTAS_COL_FECHA_PAGO", "Pagada el", "Paid on");
            A(M, "CUOTAS_COL_ESTADO_POLIZA", "Estado de la póliza", "Policy status");
            A(M, "CUOTAS_LBL_MEDIO", "Medio de pago", "Payment method");
            A(M, "CUOTAS_LBL_BUSCAR", "Cliente o póliza", "Customer or policy");
            A(M, "CUOTAS_BTN_PAGAR", "Registrar pago", "Record payment");
            A(M, "CUOTAS_VAL_MEDIO", "Elegí el medio de pago.", "Choose the payment method.");
            A(M, "CUOTAS_CONFIRMAR_PAGAR", "¿Registrar el pago de esta cuota?", "Record the payment of this installment?");
            A(M, "CUOTAS_VACIO", "No hay cuotas vencidas.", "There are no overdue installments.");
            A(M, "CUOTAS_POLIZA_VACIO", "Esta póliza no tiene cuotas registradas.", "This policy has no installments on record.");
            A(M, "CUOTAS_MSG_PAGADA", "Se registró el pago de la cuota {0}/{1} de la póliza {2}.", "Payment of installment {0}/{1} of policy {2} was recorded.");
            A(M, "CUOTAS_MSG_PAGADA_REACTIVADA", "Se registró el pago de la cuota {0}/{1}. No quedan cuotas vencidas: la póliza {2} se reactivó.", "Payment of installment {0}/{1} was recorded. Nothing is overdue: policy {2} was reactivated.");
            A(M, "CUOTAS_MSG_SUSPENDIDA", "La póliza se suspendió por mora: tiene cuotas vencidas sin pagar.", "The policy was suspended for non-payment: it has unpaid overdue installments.");
            A(M, "ESTADOCUOTA_PENDIENTE", "Pendiente", "Pending");
            A(M, "ESTADOCUOTA_PAGADA", "Pagada", "Paid");
            A(M, "ESTADOCUOTA_VENCIDA", "Vencida", "Overdue");
            A(M, "MEDIOPAGO_EFECTIVO", "Efectivo", "Cash");
            A(M, "MEDIOPAGO_TRANSFERENCIA", "Transferencia", "Bank transfer");
            A(M, "MEDIOPAGO_TARJETADEBITO", "Tarjeta de débito", "Debit card");
            A(M, "MEDIOPAGO_TARJETACREDITO", "Tarjeta de crédito", "Credit card");
            A(M, "ERR_CUOTA_NO_EXISTE", "La cuota no existe.", "The installment does not exist.");
            A(M, "ERR_CUOTA_PAGADA", "La cuota ya está pagada.", "The installment is already paid.");
            A(M, "ERR_CUOTA_MEDIO", "El medio de pago no es válido.", "The payment method is not valid.");
            A(M, "ERR_CUOTA_POLIZA_CANCELADA", "La póliza está cancelada: esta cuota vencía después de la cancelación y no se cobra.", "The policy is cancelled: this installment was due after the cancellation and is not collected.");
            A(M, "ERR_ENDOSO_REACTIVAR_MORA", "La póliza tiene cuotas en mora: se reactiva sola al registrar el pago de todas las vencidas.", "The policy has installments in arrears: it is reactivated automatically once all overdue ones are paid.");
            A(M, "ERR_ENDOSO_DESHACER_CUOTA_PAGADA", "No se puede deshacer la renovación: ya se pagó una de sus cuotas.", "The renewal cannot be undone: one of its installments has already been paid.");
            A(M, "ENDOSO_MOTIVO_MORA", "Mora", "Non-payment");
            A(M, "REPORTES_TIT_MORA", "Pólizas con cuotas vencidas", "Policies with overdue installments");
            A(M, "REPORTES_COL_CUOTAS", "Cuotas vencidas", "Overdue installments");
            A(M, "REPORTES_COL_ATRASO", "Días de atraso", "Days late");
            A(M, "REPORTES_COL_ADEUDADO", "Adeudado", "Amount owed");
            A(M, "CONFIG_MORA_DIAS", "Días de mora", "Days in arrears");
            A(M, "CONFIG_MORA_DIAS_AYUDA", "Una cuota con más de estos días de vencida suspende la póliza.", "An installment overdue by more than this number of days suspends the policy.");
            A(M, "CONFIG_UNIDAD_DIAS", "días", "days");
        }

        // -------- Siniestros (M-01) --------
        private static void Siniestros()
        {
            const string M = "SINIESTROS";
            A(M, "MENU_SINIESTROS", "Siniestros", "Claims");
            A(M, "PATENTE_DENUNCIAR_SINIESTRO", "Denunciar siniestros", "Report claims");
            A(M, "PATENTE_RESOLVER_SINIESTRO", "Resolver siniestros", "Settle claims");
            A(M, "BITACORA_MOD_SINIESTROS", "Siniestros", "Claims");
            A(M, "SINIESTROS_TIT", "Siniestros", "Claims");
            A(M, "SINIESTROS_SUB", "Denuncias sobre las pólizas, su evaluación y su pago. Para denunciar uno, abrí la póliza y usá el botón Denunciar siniestro.", "Claims on policies, their assessment and payment. To report one, open the policy and use the Report claim button.");
            A(M, "SINIESTROS_TIT_DENUNCIA", "Denunciar un siniestro de la póliza {0}", "Report a claim on policy {0}");
            A(M, "SINIESTROS_TIT_RESOLVER", "Resolución", "Settlement");
            A(M, "SINIESTROS_COL_NUMERO", "Número", "Number");
            A(M, "SINIESTROS_COL_OCURRENCIA", "Ocurrió", "Occurred");
            A(M, "SINIESTROS_COL_DENUNCIA", "Denunciado", "Reported");
            A(M, "SINIESTROS_COL_POLIZA", "Póliza", "Policy");
            A(M, "SINIESTROS_COL_TIPO", "Tipo", "Type");
            A(M, "SINIESTROS_COL_ESTIMADO", "Monto estimado", "Estimated amount");
            A(M, "SINIESTROS_COL_APROBADO", "Monto aprobado", "Approved amount");
            A(M, "SINIESTROS_LBL_SINIESTRO", "Siniestro", "Claim");
            A(M, "SINIESTROS_LBL_VEHICULO", "Vehículo", "Vehicle");
            A(M, "SINIESTROS_LBL_FECHA_OCURRENCIA", "Fecha en que ocurrió", "Date it occurred");
            A(M, "SINIESTROS_LBL_DESCRIPCION", "Descripción", "Description");
            A(M, "SINIESTROS_LBL_COMENTARIO", "Comentario", "Comment");
            A(M, "SINIESTROS_LBL_MONTO_APROBADO", "Monto aprobado (solo para aprobar)", "Approved amount (only to approve)");
            A(M, "SINIESTROS_LBL_BUSCAR", "Número, cliente, póliza o patente", "Number, customer, policy or plate");
            A(M, "SINIESTROS_LBL_HISTORICO", "Histórico", "Historical");
            A(M, "SINIESTROS_VACIO", "No hay siniestros.", "There are no claims.");
            A(M, "SINIESTROS_BTN_DENUNCIAR", "Denunciar siniestro", "Report claim");
            A(M, "SINIESTROS_BTN_EVALUAR", "Pasar a evaluación", "Start assessment");
            A(M, "SINIESTROS_BTN_APROBAR", "Aprobar", "Approve");
            A(M, "SINIESTROS_BTN_RECHAZAR", "Rechazar", "Reject");
            A(M, "SINIESTROS_BTN_PAGAR", "Registrar pago", "Record payment");
            A(M, "SINIESTROS_CONFIRMAR_APROBAR", "¿Aprobar este siniestro?", "Approve this claim?");
            A(M, "SINIESTROS_CONFIRMAR_APROBAR_CONSEC", "Desde ahora cuenta como antecedente del cliente y puede subir el precio de sus próximas cotizaciones.", "From now on it counts towards the customer's history and may raise the price of their next quotes.");
            A(M, "SINIESTROS_CONFIRMAR_RECHAZAR", "¿Rechazar este siniestro?", "Reject this claim?");
            A(M, "SINIESTROS_CONFIRMAR_PAGAR", "¿Registrar el pago de este siniestro?", "Record the payment of this claim?");
            A(M, "SINIESTROS_VAL_VEHICULO", "Elegí el vehículo.", "Choose the vehicle.");
            A(M, "SINIESTROS_VAL_MONTO", "Ingresá el monto.", "Enter the amount.");
            A(M, "SINIESTROS_VAL_MONTO_FORMATO", "Número sin separador de miles y con hasta 2 decimales.", "Number without thousands separator and up to 2 decimals.");
            A(M, "SINIESTROS_VAL_DESCRIPCION", "Contá qué pasó.", "Describe what happened.");
            A(M, "SINIESTROS_MSG_DENUNCIADO", "Se registró el siniestro {0}.", "Claim {0} was recorded.");
            A(M, "SINIESTROS_MSG_ESTADO", "Se cambió el estado del siniestro.", "The claim status was changed.");
            A(M, "ESTADOSINIESTRO_DENUNCIADO", "Denunciado", "Reported");
            A(M, "ESTADOSINIESTRO_ENEVALUACION", "En evaluación", "Under assessment");
            A(M, "ESTADOSINIESTRO_APROBADO", "Aprobado", "Approved");
            A(M, "ESTADOSINIESTRO_RECHAZADO", "Rechazado", "Rejected");
            A(M, "ESTADOSINIESTRO_PAGADO", "Pagado", "Paid");
            A(M, "TIPOSINIESTRO_CHOQUE", "Choque", "Collision");
            A(M, "TIPOSINIESTRO_ROBO", "Robo", "Theft");
            A(M, "TIPOSINIESTRO_INCENDIO", "Incendio", "Fire");
            A(M, "TIPOSINIESTRO_GRANIZO", "Granizo", "Hail");
            A(M, "TIPOSINIESTRO_CRISTALES", "Cristales", "Glass");
            A(M, "TIPOSINIESTRO_OTRO", "Otro", "Other");
            A(M, "ERR_SINIESTRO_NO_EXISTE", "El siniestro no existe.", "The claim does not exist.");
            A(M, "ERR_SINIESTRO_DESCRIPCION", "Contá qué pasó en la descripción.", "Describe what happened.");
            A(M, "ERR_SINIESTRO_COMENTARIO", "El comentario es obligatorio.", "A comment is required.");
            A(M, "ERR_SINIESTRO_TIPO", "El tipo de siniestro no es válido.", "The claim type is not valid.");
            A(M, "ERR_SINIESTRO_MONTO", "El monto tiene que ser mayor que cero.", "The amount must be greater than zero.");
            A(M, "ERR_SINIESTRO_MONTO_APROBADO", "Para aprobar, ingresá el monto aprobado.", "To approve, enter the approved amount.");
            A(M, "ERR_SINIESTRO_FECHA_FUTURA", "La fecha en que ocurrió no puede ser futura.", "The date it occurred cannot be in the future.");
            A(M, "ERR_SINIESTRO_VEHICULO_AJENO", "El vehículo no pertenece a esta póliza.", "The vehicle does not belong to this policy.");
            A(M, "ERR_SINIESTRO_POLIZA_NO_VIGENTE", "La póliza no estaba vigente el {0}: no se puede denunciar el siniestro.", "The policy was not in force on {0}: the claim cannot be reported.");
            A(M, "ERR_SINIESTRO_VEHICULO_SIN_COBERTURA", "El vehículo {0} no estaba cubierto por la póliza el {1}.", "Vehicle {0} was not covered by the policy on {1}.");
            A(M, "ERR_SINIESTRO_DUPLICADO", "Ya hay un siniestro denunciado de ese vehículo, con esa fecha y ese tipo.", "There is already a claim for that vehicle with that date and type.");
            A(M, "ERR_SINIESTRO_TRANSICION", "Un siniestro en estado {0} no puede pasar a {1}.", "A claim in status {0} cannot move to {1}.");
            A(M, "ERR_SINIESTRO_CAMBIADO", "Otra persona cambió el estado del siniestro. Volvé a abrirlo.", "Someone else changed the claim status. Open it again.");
            A(M, "CLIENTES_AYUDA_SINIESTROS", "Se calcula de los siniestros aprobados o pagados.", "Calculated from approved or paid claims.");
            A(M, "CLIENTES_MSG_IMPORTAR_SINIESTROS", "Cliente {0} del archivo: traía {1} siniestros, que no se importan porque se calculan de los registrados.", "Customer {0} in the file: it had {1} claims, which are not imported because they are calculated from the recorded ones.");
            A(M, "CONFIG_SINIESTROS_ANIOS", "Antigüedad de los siniestros", "Claims look-back period");
            A(M, "CONFIG_SINIESTROS_ANIOS_AYUDA", "Años hacia atrás en los que un siniestro aprobado o pagado cuenta como antecedente del cliente.", "Years back in which an approved or paid claim counts towards the customer's history.");
            A(M, "CONFIG_UNIDAD_ANIOS", "años", "years");
            A(M, "ERR_RESTORE_ESQUEMA", "No se puede restaurar: el backup es anterior al script {0} y esta versión del sistema no funciona con esa base. Elegí un backup posterior.", "Cannot restore: the backup predates script {0} and this version of the system does not work with that database. Choose a later backup.");
            A(M, "ERR_RESTORE_ESQUEMA_DESCONOCIDO", "No se puede restaurar: no se pudo comprobar con qué versión de la base se hizo el backup.", "Cannot restore: the database version of the backup could not be determined.");
        }

        // -------- Reportes de gestion (RF-08) --------
        private static void Reportes()
        {
            const string M = "REPORTES";
            A(M, "MENU_REPORTES", "Reportes", "Reports");
            A(M, "PATENTE_VER_REPORTES", "Ver reportes de gestión", "View management reports");
            A(M, "BITACORA_MOD_REPORTES", "Reportes", "Reports");
            A(M, "REPORTES_TIT", "Reportes", "Reports");
            A(M, "REPORTES_SUB", "Conversión, primas emitidas, pólizas por vencer, mora y seguridad, con exportación a Excel y PDF",
                                 "Conversion, written premiums, policies about to expire, arrears and security, with Excel and PDF export");
            A(M, "REPORTES_AYUDA_PERIODO", "El período se aplica a conversión, primas y seguridad. Las pólizas por vencer y la mora se cuentan desde hoy.",
                                           "The period applies to conversion, premiums and security. Policies about to expire and arrears are counted from today.");
            A(M, "REPORTES_BTN_CSV", "Excel (CSV)", "Excel (CSV)");
            A(M, "REPORTES_BTN_PDF", "PDF", "PDF");
            A(M, "REPORTES_VACIO", "Sin datos en el período.", "No data for the period.");
            A(M, "REPORTES_POR_VENCER_VACIO", "No hay pólizas que venzan en ese plazo.", "No policies expire within that time.");
            A(M, "REPORTES_LBL_TOTAL", "Total", "Total");
            A(M, "REPORTES_LBL_VENCEN_EN", "Vencen en", "Expire within");
            A(M, "REPORTES_LBL_DIAS_N", "{0} días", "{0} days");
            A(M, "REPORTES_LBL_PRIMAS_TOTAL", "{0} pólizas · {1}", "{0} policies · {1}");
            A(M, "REPORTES_PDF_RANGO", "Período: {0} a {1}", "Period: {0} to {1}");
            A(M, "REPORTES_PDF_AL", "Al {0}", "As of {0}");

            A(M, "REPORTES_TIT_CONVERSION", "Conversión de cotizaciones", "Quote conversion");
            A(M, "REPORTES_TIT_PRIMAS", "Primas emitidas", "Written premiums");
            A(M, "REPORTES_TIT_PRIMAS_PRODUCTO", "Por producto", "By product");
            A(M, "REPORTES_TIT_PRIMAS_COBERTURA", "Por cobertura", "By coverage");
            A(M, "REPORTES_TIT_PRIMAS_ZONA", "Por zona", "By area");
            A(M, "REPORTES_TIT_PRIMAS_MES", "Por mes", "By month");
            A(M, "REPORTES_TIT_PORVENCER", "Pólizas por vencer", "Policies about to expire");
            A(M, "REPORTES_TIT_POR_VENCER", "Pólizas que vencen en {0} días", "Policies expiring within {0} days");
            A(M, "REPORTES_TIT_SEGURIDAD", "Seguridad", "Security");
            A(M, "REPORTES_TIT_INTENTOS", "Intentos de ingreso por resultado", "Login attempts by result");
            A(M, "REPORTES_TIT_BLOQUEOS", "Bloqueos de usuarios e IP", "User and IP blocks");
            A(M, "REPORTES_TIT_INCIDENCIAS", "Incidencias por estado", "Incidents by status");

            A(M, "REPORTES_COL_MES", "Mes", "Month");
            A(M, "REPORTES_COL_COTIZADAS", "Cotizadas", "Quoted");
            A(M, "REPORTES_COL_CONVERTIDAS", "Convertidas", "Converted");
            A(M, "REPORTES_COL_VENCIDAS", "Vencidas", "Expired");
            A(M, "REPORTES_COL_CONVERSION", "% de conversión", "Conversion rate");
            A(M, "REPORTES_COL_PRODUCTO", "Producto", "Product");
            A(M, "REPORTES_COL_COBERTURA", "Cobertura", "Coverage");
            A(M, "REPORTES_COL_ZONA", "Zona", "Area");
            A(M, "REPORTES_COL_POLIZAS", "Pólizas", "Policies");
            A(M, "REPORTES_COL_PRIMA", "Prima", "Premium");
            A(M, "REPORTES_COL_POLIZA", "Póliza", "Policy");
            A(M, "REPORTES_COL_CLIENTE", "Cliente", "Customer");
            A(M, "REPORTES_COL_VENCE", "Vence", "Expires");
            A(M, "REPORTES_COL_DIAS", "Días", "Days");
            A(M, "REPORTES_COL_CANTIDAD", "Cantidad", "Count");
            A(M, "REPORTES_COL_INDICADOR", "Indicador", "Indicator");

            A(M, "REPORTES_LBL_BLOQUEOS_USUARIO", "Bloqueos por contraseña incorrecta en el período", "Lockouts for wrong password in the period");
            A(M, "REPORTES_LBL_USUARIOS_BLOQUEADOS", "Usuarios bloqueados ahora", "Users locked now");
            A(M, "REPORTES_LBL_USUARIOS_BLOQUEADOS_MANUAL", "De ellos, bloqueados por el webmaster", "Of those, locked by the webmaster");
            A(M, "REPORTES_LBL_BLOQUEOS_IP", "Bloqueos de IP en el período", "IP blocks in the period");
            A(M, "REPORTES_LBL_IPS_BLOQUEADAS", "IP bloqueadas ahora", "IPs blocked now");

            A(M, "ERR_REPORTES_FECHA", "Ingresá las fechas desde y hasta con el formato AAAA/MM/DD.", "Enter the from and to dates as YYYY/MM/DD.");
            A(M, "ERR_REPORTES_RANGO", "La fecha hasta no puede ser anterior a la fecha desde.", "The to date cannot be earlier than the from date.");
            A(M, "ERR_REPORTES_RANGO_LARGO", "El período no puede superar los {0} años.", "The period cannot be longer than {0} years.");
            A(M, "ERR_REPORTES_DIAS", "Elegí 30, 60 o 90 días.", "Choose 30, 60 or 90 days.");
        }

        // -------- Textos que estaban fijos en las paginas (RF-10) --------
        private static void TextosAuditoria()
        {
            const string M = "COMUN";
            A(M, "ARIA_RUTA_NAVEGACION", "Ruta de navegación", "Breadcrumb");
            A(M, "POLIZAS_BTN_PDF", "PDF", "PDF");
            A(M, "POLIZAS_ARIA_PDF", "Descargar la póliza en PDF", "Download the policy as PDF");
        }

        // -------- Recuperacion de contrasena (RF-07) --------
        private static void RecuperacionClave()
        {
            const string M = "SEGURIDAD";
            A(M, "LOGIN_LNK_OLVIDE", "¿Olvidaste tu contraseña?", "Forgot your password?");
            A(M, "RECUPERAR_TIT", "Recuperar contraseña", "Recover password");
            A(M, "RECUPERAR_SUB", "Ingresá tu usuario o tu correo y te enviamos un link para elegir una contraseña nueva.", "Enter your user name or email and we will send you a link to choose a new password.");
            A(M, "RECUPERAR_LBL_USUARIO", "Usuario o correo", "User name or email");
            A(M, "RECUPERAR_VAL_USUARIO", "Ingresá tu usuario o tu correo", "Enter your user name or email");
            A(M, "RECUPERAR_BTN_ENVIAR", "Enviar link", "Send link");
            A(M, "RECUPERAR_LNK_LOGIN", "Volver a iniciar sesión", "Back to sign in");
            A(M, "RECUPERAR_MSG_ENVIADO", "Si el usuario existe, vas a recibir un correo con un link para elegir una contraseña nueva.", "If the user exists, you will receive an email with a link to choose a new password.");
            A(M, "RECUPERAR_CORREO_ASUNTO", "InsurMaster: recuperación de contraseña", "InsurMaster: password recovery");
            A(M, "RECUPERAR_CORREO_CUERPO",
                "Hola, {0}:\r\n\r\nPediste elegir una contraseña nueva para InsurMaster. Entrá a este link (sirve una sola vez y vence en {2} minutos):\r\n\r\n{1}\r\n\r\nSi no lo pediste, ignorá este correo: tu contraseña no cambia.",
                "Hello, {0}:\r\n\r\nYou asked to choose a new InsurMaster password. Open this link (it works only once and expires in {2} minutes):\r\n\r\n{1}\r\n\r\nIf you did not ask for it, ignore this email: your password does not change.");
            A(M, "RESTABLECER_TIT", "Elegí una contraseña nueva", "Choose a new password");
            A(M, "RESTABLECER_BTN_GUARDAR", "Guardar contraseña", "Save password");
            A(M, "RESTABLECER_LNK_LOGIN", "Ir a iniciar sesión", "Go to sign in");
            A(M, "RESTABLECER_LNK_OTRO", "Pedir otro link", "Request another link");
            A(M, "RESTABLECER_MSG_LISTO", "Listo: tu contraseña cambió. Ya podés iniciar sesión con la nueva.", "Done: your password changed. You can now sign in with the new one.");
            A(M, "ERR_RECUPERAR_TOKEN", "El link no es válido, ya se usó o venció. Pedí otro.", "The link is not valid, was already used or has expired. Request another one.");
        }

        // -------- Incidencias (RF-06) --------
        private static void Incidencias()
        {
            const string M = "INCIDENCIAS";
            A(M, "MENU_INCIDENCIAS", "Incidencias", "Incidents");
            A(M, "MENU_REPORTAR", "Reportar un problema", "Report a problem");
            A(M, "PATENTE_GESTIONAR_INCIDENCIAS", "Gestión de incidencias", "Incident management");
            A(M, "BITACORA_MOD_INCIDENCIAS", "Incidencias", "Incidents");
            A(M, "INCIDENCIAS_TIT", "Incidencias", "Incidents");
            A(M, "INCIDENCIAS_SUB", "Eventos graves detectados por el sistema y problemas reportados por los usuarios, hasta su resolución", "Serious events detected by the system and problems reported by users, until they are resolved");
            A(M, "INCIDENCIAS_COL_NUMERO", "Número", "Number");
            A(M, "INCIDENCIAS_COL_DETECTADA", "Detectada", "Detected");
            A(M, "INCIDENCIAS_COL_TIPO", "Tipo", "Type");
            A(M, "INCIDENCIAS_COL_SEVERIDAD", "Severidad", "Severity");
            A(M, "INCIDENCIAS_COL_TITULO", "Título", "Title");
            A(M, "INCIDENCIAS_COL_RESPONSABLE", "Responsable", "Assignee");
            A(M, "INCIDENCIAS_COL_ORIGEN", "Origen", "Source");
            A(M, "INCIDENCIAS_COL_REPORTADA", "Reportada por", "Reported by");
            A(M, "INCIDENCIAS_COL_TIEMPO", "Tiempo de resolución", "Resolution time");
            A(M, "INCIDENCIAS_COL_DESCRIPCION", "Descripción", "Description");
            A(M, "INCIDENCIAS_COL_ACCIONES", "Acciones tomadas", "Actions taken");
            A(M, "INCIDENCIAS_BTN_VER", "Ver", "View");
            A(M, "INCIDENCIAS_BTN_ESTADO", "Cambiar estado", "Change status");
            A(M, "INCIDENCIAS_BTN_ASIGNAR", "Asignar", "Assign");
            A(M, "INCIDENCIAS_TIT_ESTADO", "Cambiar estado", "Change status");
            A(M, "INCIDENCIAS_TIT_HISTORIAL", "Historial", "History");
            A(M, "INCIDENCIAS_LBL_TODOS", "(Todos)", "(All)");
            A(M, "INCIDENCIAS_LBL_NUEVO_ESTADO", "Nuevo estado", "New status");
            A(M, "INCIDENCIAS_LBL_COMENTARIO", "Comentario", "Comment");
            A(M, "INCIDENCIAS_LBL_ACCIONES", "Acciones tomadas (opcional)", "Actions taken (optional)");
            A(M, "INCIDENCIAS_LBL_ASIGNAR", "Asignar a", "Assign to");
            A(M, "INCIDENCIAS_LBL_SIN_RESPONSABLE", "(Sin responsable)", "(Unassigned)");
            A(M, "INCIDENCIAS_LBL_OCURRENCIAS", "({0} eventos)", "({0} events)");
            A(M, "INCIDENCIAS_LBL_SIN_RESOLVER", "Sin resolver", "Not resolved");
            A(M, "INCIDENCIAS_LBL_EN_OBJETIVO", "dentro del objetivo de 4 h", "within the 4 h target");
            A(M, "INCIDENCIAS_LBL_FUERA_OBJETIVO", "fuera del objetivo de 4 h", "outside the 4 h target");
            A(M, "INCIDENCIAS_VAL_COMENTARIO", "El comentario es obligatorio.", "A comment is required.");
            A(M, "INCIDENCIAS_VACIO", "No hay incidencias.", "There are no incidents.");
            A(M, "INCIDENCIAS_MSG_ESTADO", "Estado actualizado.", "Status updated.");
            A(M, "INCIDENCIAS_MSG_ASIGNADA", "Responsable actualizado.", "Assignee updated.");
            A(M, "INCIDENCIA_TIT_INTEGRIDAD", "Integridad de datos comprometida", "Data integrity compromised");
            A(M, "INCIDENCIA_TIT_BLOQUEO_IP", "IP bloqueada por intentos fallidos", "IP blocked after failed attempts");
            A(M, "INCIDENCIA_TIT_INYECCION", "Posible intento de inyección", "Possible injection attempt");
            A(M, "INCIDENCIA_TIT_RESTORE", "Restauración de la base de datos", "Database restore");
            A(M, "INCIDENCIA_TIT_ERROR", "Error no controlado", "Unhandled error");
            A(M, "INCIDENCIA_TIT_REPORTE", "Problema reportado por un usuario", "Problem reported by a user");
            A(M, "ESTADOINCIDENCIA_ABIERTA", "Abierta", "Open");
            A(M, "ESTADOINCIDENCIA_ENANALISIS", "En análisis", "Under analysis");
            A(M, "ESTADOINCIDENCIA_RESUELTA", "Resuelta", "Resolved");
            A(M, "ESTADOINCIDENCIA_CERRADA", "Cerrada", "Closed");
            A(M, "TIPOINCIDENCIA_SEGURIDAD", "Seguridad", "Security");
            A(M, "TIPOINCIDENCIA_INTEGRIDAD", "Integridad", "Integrity");
            A(M, "TIPOINCIDENCIA_FUNCIONAL", "Funcional", "Functional");
            A(M, "TIPOINCIDENCIA_DISPONIBILIDAD", "Disponibilidad", "Availability");
            A(M, "ORIGENINCIDENCIA_AUTOMATICA", "Automática", "Automatic");
            A(M, "ORIGENINCIDENCIA_REPORTADAPORUSUARIO", "Reportada por un usuario", "Reported by a user");
            A(M, "DASHBOARD_KPI_INCIDENCIAS", "Incidencias abiertas", "Open incidents");
            A(M, "DASHBOARD_KPI_INCIDENCIAS_OBJETIVO", "Resueltas en menos de 4 h (30 días)", "Resolved within 4 h (30 days)");
            A(M, "DASHBOARD_KPI_OBJETIVO_VALOR", "{0}/{1} ({2} %)", "{0}/{1} ({2}%)");
            A(M, "ERR_INCIDENCIA_NO_EXISTE", "La incidencia no existe.", "The incident does not exist.");
            A(M, "ERR_INCIDENCIA_TRANSICION", "No se puede pasar de {0} a {1}.", "Cannot change from {0} to {1}.");
            A(M, "ERR_INCIDENCIA_CAMBIADA", "Otro usuario cambió la incidencia. Volvé a abrirla.", "Another user changed the incident. Open it again.");
            A(M, "ERR_INCIDENCIA_COMENTARIO", "El comentario es obligatorio.", "A comment is required.");
            A(M, "ERR_INCIDENCIA_TEXTO_LARGO", "El texto no puede superar los {0} caracteres.", "The text cannot exceed {0} characters.");
            A(M, "ERR_INCIDENCIA_TEXTO_INVALIDO", "El texto tiene caracteres no permitidos.", "The text contains characters that are not allowed.");
            A(M, "ERR_INCIDENCIA_RESPONSABLE", "El responsable tiene que ser un usuario activo que gestione incidencias.", "The assignee must be an active user who manages incidents.");
            A(M, "ERR_INCIDENCIA_REPORTE_REQUERIDO", "Contanos qué pasó y qué esperabas que pasara.", "Tell us what happened and what you expected.");
            A(M, "ERR_INCIDENCIA_LIMITE", "Enviaste muchos reportes en la última hora. Probá más tarde.", "You sent too many reports in the last hour. Try again later.");
            A(M, "REPORTE_TIT", "Reportar un problema", "Report a problem");
            A(M, "REPORTE_SUB", "Contanos qué pasó. Se adjuntan solo la página, la fecha, tu usuario y el último error de tu sesión.", "Tell us what happened. Only the page, the date, your user and your session's last error are attached.");
            A(M, "REPORTE_LBL_QUE_PASO", "¿Qué pasó?", "What happened?");
            A(M, "REPORTE_LBL_ESPERABA", "¿Qué esperabas que pasara?", "What did you expect to happen?");
            A(M, "REPORTE_VAL_REQUERIDO", "Completá este campo.", "Fill in this field.");
            A(M, "REPORTE_VAL_LARGO", "Hasta 1000 caracteres.", "Up to 1000 characters.");
            A(M, "REPORTE_BTN_ENVIAR", "Enviar reporte", "Send report");
            A(M, "REPORTE_MSG_ENVIADO", "Gracias. Registramos tu reporte con el número {0}.", "Thank you. Your report was registered as {0}.");
            A(M, "REPORTE_TIT_MIS", "Mis reportes", "My reports");
            A(M, "REPORTE_VACIO", "Todavía no reportaste problemas.", "You have not reported any problems yet.");
        }


        // RF-04: asistente de ayuda (boton flotante y pantalla de administracion).
        // Las preguntas y respuestas de fabrica son CHATBOT_P_* / CHATBOT_R_*; sus palabras
        // clave y la patente que piden estan en DatosSemilla.RespuestasChatbot.
        private static void Chatbot()
        {
            const string M = "CHATBOT";
            // Ventana del asistente (Site.Master)
            A(M, "CHATBOT_BTN_ABRIR", "Ayuda", "Help");
            A(M, "CHATBOT_TIT", "Asistente de ayuda", "Help assistant");
            A(M, "CHATBOT_BTN_CERRAR", "Cerrar el asistente", "Close the assistant");
            A(M, "CHATBOT_BIENVENIDA", "Hola. Preguntame cómo usar el sistema. Por ejemplo:", "Hi. Ask me how to use the system. For example:");
            A(M, "CHATBOT_PLACEHOLDER", "Escribí tu pregunta", "Type your question");
            A(M, "CHATBOT_BTN_ENVIAR", "Enviar", "Send");
            A(M, "CHATBOT_LBL_VOS", "Vos", "You");
            A(M, "CHATBOT_LBL_ASISTENTE", "Asistente", "Assistant");
            A(M, "CHATBOT_NO_ENTENDI", "No entendí la pregunta. Probá con alguna de estas:", "I didn't understand the question. Try one of these:");
            A(M, "CHATBOT_SIN_PERMISO", "Esa función no está disponible para tu rol.", "That feature is not available for your role.");
            A(M, "CHATBOT_ERR_LARGO", "El mensaje es demasiado largo (máximo {0} caracteres).", "The message is too long ({0} characters max).");
            A(M, "CHATBOT_ERR_VACIO", "Escribí una pregunta.", "Type a question.");
            A(M, "CHATBOT_ERR_LIMITE", "Mandaste muchos mensajes seguidos. Esperá un minuto y volvé a intentar.", "You sent too many messages in a row. Wait a minute and try again.");
            A(M, "CHATBOT_ERR_SESION", "Tu sesión terminó. Volvé a iniciar sesión.", "Your session has ended. Please sign in again.");
            A(M, "CHATBOT_ERR_GENERAL", "No se pudo responder. Probá de nuevo en un momento.", "Could not answer. Please try again in a moment.");

            // Consultas AJAX (A-01 RENAPER, A-02 vehiculos del cliente)
            A(M, "AJAX_ERR_GENERAL", "No se pudo completar la consulta. Probá de nuevo en un momento.", "The request could not be completed. Please try again in a moment.");
            A(M, "AJAX_ERR_SESION", "Tu sesión terminó. Volvé a iniciar sesión.", "Your session has ended. Please sign in again.");
            A(M, "AJAX_ERR_LIMITE", "Hiciste muchas consultas seguidas. Esperá un minuto y volvé a intentar.", "You made too many requests in a row. Wait a minute and try again.");
            A(M, "AJAX_ERR_CAMBIAR_CLAVE", "Antes de seguir tenés que cambiar tu contraseña.", "You must change your password before you continue.");
            A(M, "AJAX_ERR_MANTENIMIENTO", "El sistema está en mantenimiento. Volvé a intentar más tarde.", "The system is under maintenance. Please try again later.");

            // Pantalla de administracion (Chatbot.aspx)
            A(M, "MENU_CHATBOT", "Asistente de ayuda", "Help assistant");
            A(M, "PATENTE_ABM_CHATBOT", "Administración del asistente de ayuda", "Help assistant management");
            A(M, "BITACORA_MOD_CHATBOT", "Asistente", "Assistant");
            A(M, "CHATBOTADM_TIT", "Asistente de ayuda", "Help assistant");
            A(M, "CHATBOTADM_SUB", "Preguntas frecuentes que contesta el asistente, sus palabras clave y quién las puede ver", "Frequently asked questions the assistant answers, their keywords and who can see them");
            A(M, "CHATBOTADM_BTN_NUEVA", "Nueva respuesta", "New answer");
            A(M, "CHATBOTADM_COL_PREGUNTA", "Pregunta", "Question");
            A(M, "CHATBOTADM_COL_PALABRAS", "Palabras clave", "Keywords");
            A(M, "CHATBOTADM_COL_PATENTE", "Patente requerida", "Required permission");
            A(M, "CHATBOTADM_LBL_TODOS", "Todos los usuarios", "All users");
            A(M, "CHATBOTADM_TIT_NUEVA", "Nueva respuesta", "New answer");
            A(M, "CHATBOTADM_TIT_EDITAR", "Editar respuesta #{0}", "Edit answer #{0}");
            A(M, "CHATBOTADM_LBL_CODIGO", "Código", "Code");
            A(M, "CHATBOTADM_AYUDA_CODIGO", "Identifica la respuesta (letras, números y guiones bajos). No se puede cambiar después.", "Identifies the answer (letters, digits and underscores). It cannot be changed later.");
            A(M, "CHATBOTADM_AYUDA_PALABRAS", "Separadas por coma, en español y en inglés. Gana la respuesta con más palabras encontradas en la pregunta.", "Comma-separated, in Spanish and English. The answer with the most words found in the question wins.");
            A(M, "CHATBOTADM_LBL_PREGUNTA_ES", "Pregunta (español)", "Question (Spanish)");
            A(M, "CHATBOTADM_LBL_RESPUESTA_ES", "Respuesta (español)", "Answer (Spanish)");
            A(M, "CHATBOTADM_LBL_PREGUNTA_EN", "Pregunta (inglés)", "Question (English)");
            A(M, "CHATBOTADM_LBL_RESPUESTA_EN", "Respuesta (inglés)", "Answer (English)");
            A(M, "CHATBOTADM_LBL_ACTIVA", "Activa", "Active");
            A(M, "CHATBOTADM_VAL_REQUERIDO", "Completá este campo.", "Fill in this field.");
            A(M, "CHATBOTADM_VAL_CODIGO", "Usá solo letras, números y guiones bajos (hasta 40).", "Use only letters, digits and underscores (up to 40).");
            A(M, "CHATBOTADM_BTN_GUARDAR", "Guardar", "Save");
            A(M, "CHATBOTADM_MSG_GUARDADA", "Respuesta guardada.", "Answer saved.");
            A(M, "CHATBOTADM_VACIO", "Todavía no hay respuestas.", "There are no answers yet.");
            A(M, "ERR_CHATBOT_CODIGO", "El código es obligatorio y puede tener hasta 40 caracteres.", "The code is required and can have up to 40 characters.");
            A(M, "ERR_CHATBOT_CODIGO_EXISTE", "Ya hay una respuesta con el código {0}.", "There is already an answer with code {0}.");
            A(M, "ERR_CHATBOT_NO_EXISTE", "La respuesta no existe.", "The answer does not exist.");
            A(M, "ERR_CHATBOT_PALABRAS", "Cargá al menos una palabra clave.", "Enter at least one keyword.");
            A(M, "ERR_CHATBOT_PALABRAS_LARGO", "Las palabras clave pueden tener hasta {0} caracteres en total.", "Keywords can have up to {0} characters in total.");
            A(M, "ERR_CHATBOT_PATENTE", "La patente indicada no existe.", "The given permission does not exist.");
            A(M, "ERR_CHATBOT_TEXTO_ES", "La pregunta y la respuesta en español son obligatorias.", "The question and answer in Spanish are required.");
            A(M, "ERR_CHATBOT_TEXTO_LARGO", "La pregunta y la respuesta pueden tener hasta {0} caracteres.", "The question and answer can have up to {0} characters.");
            A(M, "ERR_CHATBOT_TEXTO_INVALIDO", "El texto tiene caracteres no permitidos.", "The text contains characters that are not allowed.");

            // Preguntas frecuentes de fabrica
            A(M, "CHATBOT_P_SALUDO", "¿Qué podés responder?", "What can you answer?");
            A(M, "CHATBOT_R_SALUDO", "Respondo preguntas sobre cómo usar InsurMaster: clientes, vehículos, cotizaciones, pólizas y endosos, y temas de tu cuenta como la contraseña o el idioma. Escribí tu pregunta con tus palabras.", "I answer questions about how to use InsurMaster: customers, vehicles, quotes, policies and endorsements, and account topics such as your password or language. Type your question in your own words.");
            A(M, "CHATBOT_P_EMITIR_POLIZA", "¿Cómo emito una póliza?", "How do I issue a policy?");
            A(M, "CHATBOT_R_EMITIR_POLIZA", "1) Entrá a Cotizaciones. 2) Buscá la cotización activa del cliente. 3) Tocá Emitir y revisá los datos. 4) Confirmá. La póliza queda vigente y aparece en Pólizas. La cotización tiene que estar vigente y el cliente, validado.", "1) Go to Quotes. 2) Find the customer's active quote. 3) Click Issue and review the data. 4) Confirm. The policy becomes active and appears under Policies. The quote must still be valid and the customer validated.");
            A(M, "CHATBOT_P_COTIZAR", "¿Cómo hago una cotización?", "How do I create a quote?");
            A(M, "CHATBOT_R_COTIZAR", "1) Entrá a Cotizaciones y tocá Nueva cotización. 2) Elegí el cliente y sus vehículos. 3) Elegí producto y cobertura. 4) Revisá la prima, que se calcula con los factores de riesgo y los descuentos que correspondan. 5) Guardá. Después la podés emitir desde Cotizaciones.", "1) Go to Quotes and click New quote. 2) Choose the customer and their vehicles. 3) Choose product and coverage. 4) Review the premium, calculated with the applicable risk factors and discounts. 5) Save. You can then issue it from Quotes.");
            A(M, "CHATBOT_P_ENDOSO", "¿Cómo hago un endoso?", "How do I make an endorsement?");
            A(M, "CHATBOT_R_ENDOSO", "En Pólizas abrí el detalle de la póliza. Ahí están los endosos: Cambiar cobertura, Agregar vehículo, Dar de baja un vehículo, Suspender, Reactivar, Renovar y Cancelar póliza. Cada uno pide confirmación y queda en la historia de la póliza. El último endoso se puede deshacer.", "Under Policies open the policy details. The endorsements are there: Change coverage, Add vehicle, Remove a vehicle, Suspend, Reactivate, Renew and Cancel policy. Each one asks for confirmation and is kept in the policy history. The last endorsement can be undone.");
            A(M, "CHATBOT_P_CANCELAR_POLIZA", "¿Cómo cancelo una póliza?", "How do I cancel a policy?");
            A(M, "CHATBOT_R_CANCELAR_POLIZA", "En Pólizas abrí el detalle de la póliza y tocá Cancelar póliza. Indicá el motivo y confirmá. La cancelación es un endoso: queda en la historia y, si fue el último, se puede deshacer.", "Under Policies open the policy details and click Cancel policy. Enter the reason and confirm. The cancellation is an endorsement: it stays in the history and, if it was the last one, it can be undone.");
            A(M, "CHATBOT_P_RENOVAR", "¿Cómo renuevo una póliza?", "How do I renew a policy?");
            A(M, "CHATBOT_R_RENOVAR", "En Pólizas abrí el detalle de la póliza vigente y tocá Renovar. Se extiende la vigencia y se recalcula la prima. Queda como endoso en la historia de la póliza.", "Under Policies open the active policy details and click Renew. The term is extended and the premium recalculated. It is recorded as an endorsement in the policy history.");
            A(M, "CHATBOT_P_SUSPENDER", "¿Cómo suspendo o reactivo una póliza?", "How do I suspend or reactivate a policy?");
            A(M, "CHATBOT_R_SUSPENDER", "En Pólizas abrí el detalle de la póliza y tocá Suspender. Mientras está suspendida no cubre. Para volver a activarla, tocá Reactivar en el mismo lugar.", "Under Policies open the policy details and click Suspend. While suspended it provides no coverage. To activate it again, click Reactivate in the same place.");
            A(M, "CHATBOT_P_PDF_POLIZA", "¿Cómo descargo una póliza en PDF?", "How do I download a policy as PDF?");
            A(M, "CHATBOT_R_PDF_POLIZA", "En Pólizas abrí el detalle de la póliza y tocá Descargar PDF. El documento tiene los datos del cliente, los vehículos, la cobertura y la prima vigente.", "Under Policies open the policy details and click Download PDF. The document has the customer data, vehicles, coverage and current premium.");
            A(M, "CHATBOT_P_CLIENTE_ALTA", "¿Cómo doy de alta un cliente?", "How do I add a customer?");
            A(M, "CHATBOT_R_CLIENTE_ALTA", "1) Entrá a Clientes y tocá Nuevo cliente. 2) Cargá el DNI y tocá Consultar RENAPER para completar nombre, apellido y fecha de nacimiento. 3) Completá contacto y dirección. 4) Tocá Crear cliente. Solo un cliente validado se puede cotizar.", "1) Go to Customers and click New customer. 2) Enter the ID number and click Check RENAPER to fill in name, last name and date of birth. 3) Fill in contact and address. 4) Click Create customer. Only a validated customer can be quoted.");
            A(M, "CHATBOT_P_CLIENTE_VALIDADO", "¿Por qué un cliente queda sin validar?", "Why is a customer not validated?");
            A(M, "CHATBOT_R_CLIENTE_VALIDADO", "Al guardar, el sistema consulta el padrón con el DNI. Si el documento no figura o el titular figura como fallecido, el cliente queda sin validar y no se puede cotizar. Revisá el número y volvé a consultar.", "When saving, the system checks the registry with the ID number. If the document is not found or the holder is listed as deceased, the customer is not validated and cannot be quoted. Check the number and try again.");
            A(M, "CHATBOT_P_VEHICULO", "¿Cómo agrego un vehículo a un cliente?", "How do I add a vehicle to a customer?");
            A(M, "CHATBOT_R_VEHICULO", "En Clientes tocá Vehículos en la fila del cliente y después Nuevo vehículo. Elegí marca, modelo y año, cargá patente, motor y chasis, y tocá Crear vehículo.", "Under Customers click Vehicles on the customer's row and then New vehicle. Choose make, model and year, enter plate, engine and chassis numbers, and click Create vehicle.");
            A(M, "CHATBOT_P_XML", "¿Cómo importo o exporto clientes?", "How do I import or export customers?");
            A(M, "CHATBOT_R_XML", "En Clientes, Exportar XML descarga el listado. Importar XML carga clientes desde un archivo con el mismo formato; los que el archivo trae validados se vuelven a verificar contra el padrón.", "Under Customers, Export XML downloads the list. Import XML loads customers from a file with the same format; those marked as validated in the file are checked again against the registry.");
            A(M, "CHATBOT_P_CLAVE", "¿Cómo cambio mi contraseña?", "How do I change my password?");
            A(M, "CHATBOT_R_CLAVE", "Abrí el menú de tu usuario, arriba a la derecha, y elegí Cambiar contraseña. Ingresá la actual y la nueva dos veces. La nueva tiene que cumplir los requisitos que se muestran en la pantalla.", "Open your user menu at the top right and choose Change password. Enter the current one and the new one twice. The new one must meet the requirements shown on the screen.");
            A(M, "CHATBOT_P_IDIOMA", "¿Cómo cambio el idioma?", "How do I change the language?");
            A(M, "CHATBOT_R_IDIOMA", "Usá el selector de idioma de la barra superior. El cambio se aplica enseguida a todas las pantallas.", "Use the language selector in the top bar. The change applies right away to every screen.");
            A(M, "CHATBOT_P_BLOQUEO", "Mi cuenta quedó bloqueada, ¿qué hago?", "My account is locked, what do I do?");
            A(M, "CHATBOT_R_BLOQUEO", "Después de varias contraseñas incorrectas la cuenta se bloquea. Pedile a un administrador o al webmaster que la desbloquee. Por seguridad, la pantalla de ingreso no indica el motivo.", "After several wrong passwords the account is locked. Ask an administrator or the webmaster to unlock it. For security reasons, the sign-in screen does not show the reason.");
            A(M, "CHATBOT_P_BITACORA", "¿Dónde veo la bitácora?", "Where do I see the audit log?");
            A(M, "CHATBOT_R_BITACORA", "En Bitácora podés filtrar los eventos por usuario, módulo, tipo, severidad y fechas, y descargarlos en PDF.", "Under Audit log you can filter events by user, module, type, severity and dates, and download them as PDF.");
            A(M, "CHATBOT_P_BACKUP", "¿Cómo hago un backup?", "How do I make a backup?");
            A(M, "CHATBOT_R_BACKUP", "En Backup tocá Ejecutar backup. En la misma pantalla ves los backups hechos, podés restaurar uno y configurar cada cuánto se hace el backup automático.", "Under Backup click Run backup. On the same screen you can see past backups, restore one and set how often the automatic backup runs.");
            A(M, "CHATBOT_P_USUARIO_ALTA", "¿Cómo creo un usuario?", "How do I create a user?");
            A(M, "CHATBOT_R_USUARIO_ALTA", "En Usuarios tocá Nuevo usuario, cargá nombre de usuario, email y contraseña inicial, y asignale las familias que correspondan a su rol.", "Under Users click New user, enter user name, email and initial password, and assign the families that match their role.");
            A(M, "CHATBOT_P_PERMISOS", "¿Cómo asigno permisos?", "How do I assign permissions?");
            A(M, "CHATBOT_R_PERMISOS", "Los permisos son patentes agrupadas en familias. En Familias armás cada familia con sus patentes, y en Usuarios le asignás a cada usuario las familias o patentes que necesita.", "Permissions are grouped into families. Under Families you build each family with its permissions, and under Users you assign each user the families or permissions they need.");
            A(M, "CHATBOT_P_DESCUENTO", "¿Cómo cargo un descuento?", "How do I add a discount?");
            A(M, "CHATBOT_R_DESCUENTO", "En Descuentos tocá Nuevo descuento. Definí el código, el porcentaje, la vigencia y las condiciones. Las cotizaciones nuevas lo aplican solo si se cumplen.", "Under Discounts click New discount. Set the code, percentage, validity period and conditions. New quotes apply it only when they are met.");

            // Conceptos, uso diario, cuenta, administracion y webmaster
            A(M, "CHATBOT_P_ESTADOS_COTIZACION", "¿Qué estados tiene una cotización?", "What statuses can a quote have?");
            A(M, "CHATBOT_R_ESTADOS_COTIZACION", "Activa: se puede emitir. Convertida: ya se emitió su póliza. Vencida: pasaron los 15 días sin emitirla. Cancelada: se descartó. Solo una cotización Activa se puede convertir en póliza.",
                "Active: it can be issued. Converted: its policy was already issued. Expired: 15 days passed without issuing it. Cancelled: it was discarded. Only an Active quote can become a policy.");
            A(M, "CHATBOT_P_ESTADOS_POLIZA", "¿Qué estados tiene una póliza?", "What statuses can a policy have?");
            A(M, "CHATBOT_R_ESTADOS_POLIZA", "Vigente: cubre. Renovada: cubre, con la vigencia extendida. Suspendida: no cubre hasta que se reactive. Vencida: terminó su vigencia y se puede renovar. Cancelada: se dio de baja en forma definitiva. Anulada: quedó sin efecto.",
                "Active: it provides coverage. Renewed: it provides coverage, with an extended term. Suspended: no coverage until it is reactivated. Expired: its term ended and it can be renewed. Cancelled: permanently terminated. Voided: it has no effect.");
            A(M, "CHATBOT_P_QUE_ES_POLIZA", "¿Qué es una póliza?", "What is a policy?");
            A(M, "CHATBOT_R_QUE_ES_POLIZA", "Es el contrato del seguro. Dice quién es el cliente, qué vehículos están asegurados, qué cobertura tienen, desde y hasta cuándo rige y cuánto cuesta. Cada póliza tiene un número propio y sale de una cotización.",
                "It is the insurance contract. It states who the customer is, which vehicles are insured, their coverage, the dates it applies and the cost. Each policy has its own number and comes from a quote.");
            A(M, "CHATBOT_P_QUE_ES_PRIMA", "¿Qué es la prima?", "What is the premium?");
            A(M, "CHATBOT_R_QUE_ES_PRIMA", "Es el precio del seguro. El sistema muestra la prima anual y, según los meses de vigencia, el total del período. Se calcula con el producto, la cobertura y los factores de riesgo, menos los descuentos que correspondan.",
                "It is the price of the insurance. The system shows the annual premium and, depending on the months of the term, the total for the period. It is calculated from the product, the coverage and the risk factors, minus any applicable discounts.");
            A(M, "CHATBOT_P_QUE_ES_ENDOSO", "¿Qué es un endoso?", "What is an endorsement?");
            A(M, "CHATBOT_R_QUE_ES_ENDOSO", "Es un cambio sobre una póliza ya emitida: cambiar la cobertura, agregar o quitar un vehículo, suspender, reactivar, renovar o cancelar. Cada endoso queda en el historial de la póliza, con su fecha y su motivo.",
                "It is a change to a policy that was already issued: changing the coverage, adding or removing a vehicle, suspending, reactivating, renewing or cancelling. Each endorsement is kept in the policy history, with its date and reason.");
            A(M, "CHATBOT_P_COBERTURAS", "¿Qué cubre cada cobertura?", "What does each coverage include?");
            A(M, "CHATBOT_R_COBERTURAS", "RC Básica: daños a terceros. Terceros Completos Plata: suma robo e incendio total. Terceros Completos Oro: suma también robo parcial. Todo Riesgo Plata: suma los daños propios, con una franquicia a tu cargo. Todo Riesgo Premium: la más completa, con franquicia más baja. Al cotizar, elegís una en Tipo de cobertura.",
                "RC Básica: damage to third parties. Terceros Completos Plata: adds total theft and fire. Terceros Completos Oro: also adds partial theft. Todo Riesgo Plata: adds your own damage, with a deductible you pay. Todo Riesgo Premium: the most complete one, with a lower deductible. When quoting, choose one under Coverage type.");
            A(M, "CHATBOT_P_FACTORES_PRECIO", "¿Qué factores cambian el precio?", "Which factors change the price?");
            A(M, "CHATBOT_R_FACTORES_PRECIO", "Del cliente: la edad, la zona donde vive, los antecedentes (siniestros) y el historial. Del vehículo: la antigüedad, el tipo y el valor asegurado. También cambian el precio el producto, la cobertura elegida y los descuentos. El detalle de cada factor se ve al calcular la cotización.",
                "From the customer: age, area of residence, claims history and record. From the vehicle: age, type and insured value. The product, the chosen coverage and the discounts also change the price. The breakdown of each factor is shown when you calculate the quote.");
            A(M, "CHATBOT_P_FORMAS_PAGO", "¿Qué formas de pago hay?", "What payment options are there?");
            A(M, "CHATBOT_R_FORMAS_PAGO", "Contado, Mensual, Trimestral, Semestral y Anual. Se elige en Forma de pago al emitir la póliza, y después se ve en el detalle de la póliza.",
                "Single payment, Monthly, Quarterly, Semiannual and Annual. You choose it under Payment method when issuing the policy, and it is then shown in the policy details.");
            A(M, "CHATBOT_P_PRODUCTOS", "¿Qué productos hay?", "What products are available?");
            A(M, "CHATBOT_R_PRODUCTOS", "Hay tres: Auto Particular Standard, para vehículos de uso particular; Auto Comercial Flota, para uso comercial o flotas de empresas; y Moto Standard, para motos. Cada uno tiene su precio de base, su rango de edades y un año mínimo del vehículo. Se elige en Producto, al cotizar.",
                "There are three: Auto Particular Standard, for private vehicles; Auto Comercial Flota, for commercial use or company fleets; and Moto Standard, for motorcycles. Each has its own base price, age range and minimum vehicle year. You choose it under Product when quoting.");
            A(M, "CHATBOT_P_VIGENCIA", "¿Qué es la vigencia y cuánto puede durar?", "What is the term and how long can it last?");
            A(M, "CHATBOT_R_VIGENCIA", "Es el tiempo durante el cual la póliza cubre. Al cotizar elegís 6, 12 o 24 meses en Vigencia (meses). Para extenderla después, se renueva la póliza: entre 1 y 24 meses adicionales.",
                "It is the time during which the policy provides coverage. When quoting you choose 6, 12 or 24 months under Term (months). To extend it later, the policy is renewed: between 1 and 24 additional months.");
            A(M, "CHATBOT_P_COTIZACION_VALIDEZ", "¿Cuánto tiempo vale una cotización?", "How long is a quote valid?");
            A(M, "CHATBOT_R_COTIZACION_VALIDEZ", "Vale 15 días desde que se hace. Mientras está Activa se puede emitir la póliza. Pasado ese plazo queda Vencida y hay que hacer una nueva, porque el precio puede haber cambiado.",
                "It is valid for 15 days from the day it is made. While it is Active the policy can be issued. After that it becomes Expired and a new one is needed, because the price may have changed.");
            A(M, "CHATBOT_P_VEHICULO_ASEGURADO", "¿Por qué no puedo asegurar un vehículo que ya tiene póliza?", "Why can't I insure a vehicle that already has a policy?");
            A(M, "CHATBOT_R_VEHICULO_ASEGURADO", "Un vehículo no puede estar en dos pólizas vigentes a la vez, para que no haya doble cobertura. El mensaje de error dice en qué póliza está. Para asegurarlo de nuevo, primero hay que darlo de baja en esa póliza, cancelarla o esperar a que venza.",
                "A vehicle cannot be in two active policies at once, to avoid double coverage. The error message says which policy it is in. To insure it again, it must first be removed from that policy, or the policy must be cancelled or expire.");
            A(M, "CHATBOT_P_EDAD_CLIENTE", "¿Por qué no me deja cotizar por la edad del cliente?", "Why can't I quote because of the customer's age?");
            A(M, "CHATBOT_R_EDAD_CLIENTE", "Cada producto acepta un rango de edades. De fábrica: Auto Particular Standard, de 18 a 75 años; Auto Comercial Flota, de 21 a 70; Moto Standard, de 18 a 65. Si el cliente está fuera del rango, probá con otro producto. Revisá también que la fecha de nacimiento esté bien cargada.",
                "Each product accepts an age range. By default: Auto Particular Standard, 18 to 75; Auto Comercial Flota, 21 to 70; Moto Standard, 18 to 65. If the customer is outside the range, try another product. Also check that the date of birth is correct.");
            A(M, "CHATBOT_P_DESCUENTO_MAXIMO", "¿Cuánto descuento se puede aplicar como máximo?", "What is the maximum discount?");
            A(M, "CHATBOT_R_DESCUENTO_MAXIMO", "Entre todos los descuentos se puede bajar hasta el 70 % del precio. Se eligen al cotizar, en Descuentos a aplicar (opcional), y solo cuentan los que cumplen sus condiciones. Algunos requieren aprobación: los aplica un supervisor o un administrador.",
                "All discounts together can lower the price by up to 70%. You choose them when quoting, under Discounts to apply (optional), and only those whose conditions are met count. Some require approval: a supervisor or an administrator applies them.");
            A(M, "CHATBOT_P_BUSCAR", "¿Cómo busco o filtro en un listado?", "How do I search or filter a list?");
            A(M, "CHATBOT_R_BUSCAR", "Arriba de cada listado están los filtros. 1) Completá uno o más campos. 2) Tocá Buscar (en Bitácora, Reportes e Incidencias, Filtrar). 3) Para volver a ver todo, tocá Limpiar. Las fechas se escriben año/mes/día.",
                "The filters are above each list. 1) Fill in one or more fields. 2) Click Search (Filter in Audit log, Reports and Incidents). 3) To see everything again, click Clear. Dates are entered as year/month/day.");
            A(M, "CHATBOT_P_HISTORIAL_POLIZA", "¿Cómo veo el historial de versiones de una póliza?", "How do I see a policy's version history?");
            A(M, "CHATBOT_R_HISTORIAL_POLIZA", "1) Entrá a Pólizas. 2) Tocá Detalle en la fila de la póliza. 3) Bajá hasta Historial de versiones: muestra cada revisión con su fecha, su prima y su motivo. Debajo, Historial de endosos muestra el antes y el después de cada cambio.",
                "1) Go to Policies. 2) Click Details on the policy's row. 3) Scroll down to Version history: it shows each revision with its date, premium and reason. Below it, Endorsement history shows the before and after of each change.");
            A(M, "CHATBOT_P_DESHACER_ENDOSO", "¿Cómo deshago el último endoso?", "How do I undo the last endorsement?");
            A(M, "CHATBOT_R_DESHACER_ENDOSO", "En Pólizas tocá Detalle y después Deshacer último endoso. Confirmá en la ventana. Solo se puede con el último endoso, hecho por vos en esta sesión y si nadie cambió la póliza después. La reversión queda registrada como una versión nueva.",
                "Under Policies click Details and then Undo last endorsement. Confirm in the dialog. It only works for the last endorsement, made by you in this session and if nobody changed the policy afterwards. The reversal is recorded as a new version.");
            A(M, "CHATBOT_P_VEHICULO_BAJA", "¿Cómo doy de baja un vehículo?", "How do I remove a vehicle?");
            A(M, "CHATBOT_R_VEHICULO_BAJA", "1) Entrá a Clientes. 2) Tocá Vehículos en la fila del cliente. 3) Tocá Baja en el vehículo y confirmá. Si está asegurado en una póliza vigente no se puede: primero hay que sacarlo de la póliza o cancelarla.",
                "1) Go to Customers. 2) Click Vehicles on the customer's row. 3) Click Deactivate on the vehicle and confirm. If it is insured under an active policy it cannot be done: first remove it from the policy or cancel the policy.");
            A(M, "CHATBOT_P_FLOTA_VEHICULO", "¿Cómo agrego o quito un vehículo de una póliza de flota?", "How do I add or remove a vehicle from a fleet policy?");
            A(M, "CHATBOT_R_FLOTA_VEHICULO", "En Pólizas tocá Detalle. Para sumar uno: abrí Alta de vehículo en flota, elegí el vehículo del cliente y tocá Agregar vehículo; el precio lo calcula el sistema. Para quitarlo: tocá Dar de baja en su fila. No se puede quitar el único vehículo de la póliza.",
                "Under Policies click Details. To add one: open Add vehicle to fleet, choose the customer's vehicle and click Add vehicle; the system calculates the price. To take one out: click Remove on its row. The only vehicle on a policy cannot be removed.");
            A(M, "CHATBOT_P_RENAPER_NO_ENCUENTRA", "¿Qué hago si el RENAPER no encuentra el DNI?", "What do I do if RENAPER cannot find the ID number?");
            A(M, "CHATBOT_R_RENAPER_NO_ENCUENTRA", "1) Revisá que el DNI esté bien escrito, sin puntos. 2) Tocá Consultar RENAPER otra vez. 3) Si no figura, podés cargar los datos a mano y guardar, pero el cliente queda sin validar y no se puede cotizar. Cuando figure, editá el cliente y guardalo: se consulta de nuevo.",
                "1) Check that the ID number is correct, without dots. 2) Click Check RENAPER again. 3) If it is not found, you can enter the data manually and save, but the customer is not validated and cannot be quoted. Once it is listed, edit the customer and save: the check runs again.");
            A(M, "CHATBOT_P_COTIZAR_SIN_VEHICULOS", "¿Por qué no aparecen los vehículos del cliente al cotizar?", "Why don't the customer's vehicles appear when quoting?");
            A(M, "CHATBOT_R_COTIZAR_SIN_VEHICULOS", "Porque el cliente no tiene vehículos cargados o están dados de baja. Tocá Cargar vehículos, o entrá a Clientes, Vehículos y Nuevo vehículo, y volvé a elegir el cliente en la cotización. Si no se cargan solos al elegir el cliente, tocá Ver vehículos del cliente.",
                "Because the customer has no vehicles registered or they were deactivated. Click Add vehicles, or go to Customers, Vehicles and New vehicle, and choose the customer again in the quote. If they do not load when you choose the customer, click Show customer vehicles.");
            A(M, "CHATBOT_P_CLAVE_OLVIDADA", "Olvidé mi contraseña, ¿cómo la recupero?", "I forgot my password, how do I recover it?");
            A(M, "CHATBOT_R_CLAVE_OLVIDADA", "1) En la pantalla de ingreso tocá ¿Olvidaste tu contraseña? 2) Escribí tu usuario o tu correo y tocá Enviar link. 3) Abrí el link que te llega por correo y elegí una contraseña nueva. El link sirve una sola vez y vence a los 30 minutos. Si no te llega, pedile ayuda a un administrador.",
                "1) On the sign-in screen click Forgot your password? 2) Enter your user name or email and click Send link. 3) Open the link you receive by email and choose a new password. The link works only once and expires after 30 minutes. If it does not arrive, ask an administrator for help.");
            A(M, "CHATBOT_P_CLAVE_REQUISITOS", "¿Qué requisitos tiene que cumplir la contraseña?", "What are the password requirements?");
            A(M, "CHATBOT_R_CLAVE_REQUISITOS", "Al menos 8 caracteres, con una mayúscula, una minúscula, un número y un carácter especial (por ejemplo, ! o #). Al cambiarla, la nueva tiene que ser distinta de la actual. No uses la misma que en otros sitios.",
                "At least 8 characters, with one uppercase letter, one lowercase letter, one digit and one special character (for example, ! or #). When you change it, the new one must be different from the current one. Do not reuse a password from other sites.");
            A(M, "CHATBOT_P_CLAVE_OBLIGATORIA", "¿Por qué me pide cambiar la contraseña al entrar?", "Why am I asked to change my password when I sign in?");
            A(M, "CHATBOT_R_CLAVE_OBLIGATORIA", "Porque tu contraseña la eligió otra persona: la cargó un administrador al crear tu usuario o al cambiártela, o es la inicial del sistema. Hasta que pongas una tuya no podés usar las demás pantallas. Ingresá la que te dieron y la nueva dos veces; la nueva tiene que cumplir los requisitos que se muestran.",
                "Because your password was chosen by someone else: an administrator set it when creating your user or changing it, or it is the system's initial one. Until you set your own, the other screens are not available. Enter the one you were given and the new one twice; the new one must meet the requirements shown.");
            A(M, "CHATBOT_P_MIS_SESIONES", "¿Cómo veo y cierro mis sesiones?", "How do I see and end my sessions?");
            A(M, "CHATBOT_R_MIS_SESIONES", "Abrí el menú de tu usuario, arriba a la derecha, y elegí Mis sesiones. Ahí ves en qué navegadores tenés la sesión abierta. Tocá Cerrar sesión en la que quieras, o Cerrar las demás sesiones. Si no reconocés alguna, cerrala y cambiá tu contraseña.",
                "Open your user menu at the top right and choose My sessions. You see the browsers where you are signed in. Click End session on the one you want, or End my other sessions. If you do not recognize one, end it and change your password.");
            A(M, "CHATBOT_P_SESION_CERRADA", "¿Por qué se cerró mi sesión?", "Why was my session closed?");
            A(M, "CHATBOT_R_SESION_CERRADA", "Puede ser por: 20 minutos sin uso (el webmaster puede cambiar ese tiempo), un cambio en tus permisos, el bloqueo de tu cuenta, un cambio de contraseña o porque la cerraron desde Mis sesiones o la cerró el webmaster. Volvé a ingresar; si no podés, avisale a un administrador.",
                "It may be because of: 20 minutes without activity (the webmaster can change that time), a change in your permissions, your account being locked, a password change, or because it was ended from My sessions or by the webmaster. Sign in again; if you cannot, contact an administrator.");
            A(M, "CHATBOT_P_MODO_OSCURO", "¿Cómo activo el modo oscuro?", "How do I turn on dark mode?");
            A(M, "CHATBOT_R_MODO_OSCURO", "Abrí el menú de tu usuario, arriba a la derecha, y elegí Modo oscuro. Para volver, elegí Modo claro en el mismo lugar. Queda guardado en ese navegador.",
                "Open your user menu at the top right and choose Dark mode. To go back, choose Light mode in the same place. It is saved in that browser.");
            A(M, "CHATBOT_P_REPORTAR_PROBLEMA", "¿Cómo reporto un problema y veo cómo sigue?", "How do I report a problem and follow it?");
            A(M, "CHATBOT_R_REPORTAR_PROBLEMA", "1) Abrí el menú de tu usuario, arriba a la derecha, y elegí Reportar un problema. 2) Contá qué pasó y qué esperabas que pasara. 3) Tocá Enviar reporte: te da un número. En la misma pantalla, Mis reportes muestra el estado de cada uno.",
                "1) Open your user menu at the top right and choose Report a problem. 2) Describe what happened and what you expected. 3) Click Send report: you get a number. On the same screen, My reports shows the status of each one.");
            A(M, "CHATBOT_P_SISTEMA_NO_DISPONIBLE", "¿Qué significa «sistema no disponible»?", "What does “system not available” mean?");
            A(M, "CHATBOT_R_SISTEMA_NO_DISPONIBLE", "El servicio está detenido por un tiempo mientras lo revisa el webmaster. Tus datos no se pierden y no tenés que hacer nada: probá de nuevo más tarde. Si sigue igual, avisale al webmaster.",
                "The service is stopped for a while as the webmaster checks it. Your data is not lost and you do not need to do anything: try again later. If it stays the same, contact the webmaster.");
            A(M, "CHATBOT_P_DOBLE_FACTOR", "¿Cómo configuro el doble factor?", "How do I set up two-step verification?");
            A(M, "CHATBOT_R_DOBLE_FACTOR", "Lo piden las cuentas que administran el sistema. En el primer ingreso: 1) Instalá una app de autenticación en el celular. 2) Escaneá el código QR. 3) Escribí el código de 6 dígitos y tocá Verificar. 4) Guardá los códigos de recuperación en un lugar seguro: se muestran una sola vez.",
                "Accounts that manage the system require it. On your first sign-in: 1) Install an authenticator app on your phone. 2) Scan the QR code. 3) Enter the 6-digit code and click Verify. 4) Keep the recovery codes somewhere safe: they are shown only once.");
            A(M, "CHATBOT_P_DOBLE_FACTOR_PERDIDO", "Perdí el celular del doble factor, ¿qué hago?", "I lost my two-step verification phone, what do I do?");
            A(M, "CHATBOT_R_DOBLE_FACTOR_PERDIDO", "Al ingresar, escribí uno de tus códigos de recuperación en lugar del código de 6 dígitos: cada uno sirve una sola vez. Si no los tenés, pedile al webmaster que reinicie tu doble factor. En el próximo ingreso lo configurás de nuevo en otro celular.",
                "When signing in, enter one of your recovery codes instead of the 6-digit code: each one works only once. If you do not have them, ask the webmaster to reset your two-step verification. On your next sign-in you set it up again on another phone.");
            A(M, "CHATBOT_P_ASISTENTE_EDITAR", "¿Cómo edito una respuesta del asistente?", "How do I edit an assistant answer?");
            A(M, "CHATBOT_R_ASISTENTE_EDITAR", "1) En el menú Seguridad entrá a Asistente de ayuda. 2) Tocá Editar en la respuesta. 3) Cambiá las palabras clave, la patente o los textos en español e inglés. 4) Tocá Guardar. Con Nueva respuesta agregás una pregunta, y si destildás Activa el asistente deja de usarla.",
                "1) In the Security menu open Help assistant. 2) Click Edit on the answer. 3) Change the keywords, the permission or the texts in Spanish and English. 4) Click Save. Use New answer to add a question; if you clear Active, the assistant stops using it.");
            A(M, "CHATBOT_P_PRODUCTO_ALTA", "¿Cómo cargo un producto?", "How do I add a product?");
            A(M, "CHATBOT_R_PRODUCTO_ALTA", "1) En el menú Catálogos entrá a Productos. 2) Tocá Nuevo producto. 3) Completá nombre, tipo de seguro, prima base, edades mínima y máxima, y año mínimo del vehículo. 4) Tocá Crear producto. Aparece enseguida al cotizar.",
                "1) In the Catalogs menu open Products. 2) Click New product. 3) Fill in the name, insurance type, base premium, minimum and maximum age, and minimum vehicle year. 4) Click Create product. It is available right away when quoting.");
            A(M, "CHATBOT_P_COBERTURA_ALTA", "¿Cómo cargo una cobertura?", "How do I add a coverage type?");
            A(M, "CHATBOT_R_COBERTURA_ALTA", "1) En el menú Catálogos entrá a Tipos de cobertura. 2) Tocá Nueva cobertura. 3) Completá el nombre, el porcentaje sobre prima, la franquicia, el límite, la suma asegurada y la prima base. 4) Tocá Crear cobertura.",
                "1) In the Catalogs menu open Coverage types. 2) Click New coverage. 3) Fill in the name, percentage of premium, deductible, limit, sum insured and base premium. 4) Click Create coverage.");
            A(M, "CHATBOT_P_FACTOR_ALTA", "¿Cómo cargo un factor de riesgo?", "How do I add a risk factor?");
            A(M, "CHATBOT_R_FACTOR_ALTA", "1) En el menú Catálogos entrá a Factores de riesgo. 2) Tocá Nuevo factor. 3) Elegí el tipo (edad, zona, antigüedad del vehículo, etc.), la clave y el multiplicador: más de 1 sube el precio y menos de 1 lo baja. 4) Tocá Crear factor. Vale para las cotizaciones nuevas.",
                "1) In the Catalogs menu open Risk factors. 2) Click New factor. 3) Choose the type (age, zone, vehicle age, etc.), the key and the multiplier: above 1 raises the price and below 1 lowers it. 4) Click Create factor. It applies to new quotes.");
            A(M, "CHATBOT_P_REPORTES", "¿Cómo veo los reportes y los exporto a Excel o PDF?", "How do I see the reports and export them to Excel or PDF?");
            A(M, "CHATBOT_R_REPORTES", "1) Entrá a Reportes. 2) Elegí las fechas en Desde y Hasta y tocá Filtrar. 3) En cada reporte tocá Excel (CSV) o PDF para descargarlo. Vas a ver la conversión de cotizaciones, las primas emitidas y las pólizas por vencer.",
                "1) Go to Reports. 2) Choose the dates in From and To and click Filter. 3) On each report click Excel (CSV) or PDF to download it. You will see quote conversion, written premiums and policies about to expire.");
            A(M, "CHATBOT_P_IDIOMA_ALTA", "¿Cómo agrego un idioma o una traducción?", "How do I add a language or a translation?");
            A(M, "CHATBOT_R_IDIOMA_ALTA", "1) En el menú Seguridad entrá a Idiomas. 2) Tocá Nuevo idioma, cargá el código y el nombre, y tocá Crear idioma. 3) Tocá Traducciones en su fila y completá los textos marcados con *. Para sumar un texto suelto, tocá Nueva traducción.",
                "1) In the Security menu open Languages. 2) Click New language, enter the code and name, and click Create language. 3) Click Translations on its row and complete the texts marked with *. To add a single text, click New translation.");
            A(M, "CHATBOT_P_USUARIO_BLOQUEAR", "¿Cómo bloqueo o desbloqueo un usuario?", "How do I lock or unlock a user?");
            A(M, "CHATBOT_R_USUARIO_BLOQUEAR", "1) En el menú Seguridad entrá a Seguridad de usuarios. 2) En la pestaña Usuarios tocá Bloquear, escribí el motivo y confirmá con Bloquear cuenta: si tiene una sesión abierta, se cierra. Para levantarlo, tocá Desbloquear en la misma fila.",
                "1) In the Security menu open User security. 2) On the Users tab click Lock, enter the reason and confirm with Lock account: any open session is ended. To lift it, click Unlock on the same row.");
            A(M, "CHATBOT_P_INTENTOS_LOGIN", "¿Dónde veo los intentos de login?", "Where do I see the sign-in attempts?");
            A(M, "CHATBOT_R_INTENTOS_LOGIN", "En el menú Seguridad entrá a Seguridad de usuarios y abrí la pestaña Intentos de login. Podés filtrar por usuario, resultado, motivo y fechas, ver los totales por usuario y tocar Exportar PDF.",
                "In the Security menu open User security and go to the Sign-in attempts tab. You can filter by user, result, reason and dates, see the totals per user and click Export PDF.");
            A(M, "CHATBOT_P_IP_LEVANTAR", "¿Cómo levanto el bloqueo de una IP?", "How do I lift an IP block?");
            A(M, "CHATBOT_R_IP_LEVANTAR", "1) En el menú Seguridad entrá a Seguridad de usuarios. 2) Abrí la pestaña IP bloqueadas. 3) Tocá Levantar bloqueo en la fila y confirmá. Antes revisá en Intentos de login qué pasó con esa IP. Si no hacés nada, el bloqueo vence solo.",
                "1) In the Security menu open User security. 2) Go to the Blocked IPs tab. 3) Click Lift block on the row and confirm. First check under Sign-in attempts what happened with that IP. If you do nothing, the block expires on its own.");
            A(M, "CHATBOT_P_INCIDENCIA_GESTIONAR", "¿Cómo gestiono una incidencia?", "How do I handle an incident?");
            A(M, "CHATBOT_R_INCIDENCIA_GESTIONAR", "1) En el menú Seguridad entrá a Incidencias. 2) Tocá Ver en la fila. 3) Asigná un responsable. 4) Elegí el nuevo estado, escribí el comentario (es obligatorio) y tocá Cambiar estado. El historial muestra cada paso. El objetivo es resolverla en 4 horas.",
                "1) In the Security menu open Incidents. 2) Click View on the row. 3) Assign a person in charge. 4) Choose the new status, enter the comment (required) and click Change status. The history shows each step. The goal is to resolve it within 4 hours.");
            A(M, "CHATBOT_P_BACKUP_RESTAURAR", "¿Cómo restauro un backup y qué se pierde?", "How do I restore a backup and what is lost?");
            A(M, "CHATBOT_R_BACKUP_RESTAURAR", "1) En el menú Seguridad entrá a Backup. 2) Tocá Restaurar en la fila del backup. 3) Leé el aviso, marcá la casilla y confirmá. Se reemplaza toda la base: se pierde lo que se cargó después de ese backup y todos los usuarios quedan desconectados. No se puede deshacer; antes hacé un backup nuevo.",
                "1) In the Security menu open Backup. 2) Click Restore on the backup row. 3) Read the warning, tick the box and confirm. The whole database is replaced: anything entered after that backup is lost and all users are disconnected. It cannot be undone; make a new backup first.");
            A(M, "CHATBOT_P_INTEGRIDAD", "¿Qué hago si el sistema detecta un cambio en la integridad?", "What do I do if the system detects an integrity change?");
            A(M, "CHATBOT_R_INTEGRIDAD", "1) Entrá como webmaster y mirá qué tabla y qué fila se informan. 2) Averiguá si el cambio fue autorizado. 3) Si los datos son correctos, tocá Recalcular. 4) Si no lo son, o si afecta a usuarios o permisos, restaurá un backup anterior al cambio. Hasta resolverlo, el resto de los usuarios no puede entrar.",
                "1) Sign in as webmaster and check which table and row are reported. 2) Find out whether the change was authorized. 3) If the data is correct, click Recalculate. 4) If not, or if it affects users or permissions, restore a backup from before the change. Until it is solved, other users cannot sign in.");
            A(M, "CHATBOT_P_CONFIGURACION", "¿Cómo cambio la configuración de seguridad?", "How do I change the security settings?");
            A(M, "CHATBOT_R_CONFIGURACION", "1) En el menú Seguridad entrá a Configuración. 2) Cambiá los valores: tiempo de sesión, intentos antes del bloqueo, límites por IP y vigencia del link de recuperación. Cada campo muestra el rango permitido. 3) Tocá Guardar. Los cambios quedan en la bitácora.",
                "1) In the Security menu open Settings. 2) Change the values: session timeout, attempts before lockout, IP limits and recovery link lifetime. Each field shows the allowed range. 3) Click Save. The changes are recorded in the audit log.");

            // Siniestros (M-01)
            A(M, "CHATBOT_P_SINIESTRO_DENUNCIAR", "¿Cómo denuncio un siniestro?", "How do I report a claim?");
            A(M, "CHATBOT_R_SINIESTRO_DENUNCIAR", "1) Entrá a Pólizas y tocá Detalle en la póliza. 2) Tocá Denunciar siniestro. 3) Elegí el vehículo y el tipo, cargá la fecha en que ocurrió, el monto estimado y la descripción. 4) Confirmá con Denunciar siniestro. La póliza tenía que estar vigente ese día y cubrir ese vehículo.",
                "1) Go to Policies and click Details on the policy. 2) Click Report claim. 3) Choose the vehicle and the type, enter the date it occurred, the estimated amount and the description. 4) Confirm with Report claim. The policy must have been in force that day and cover that vehicle.");
            A(M, "CHATBOT_P_SINIESTRO_ESTADOS", "¿Qué estados tiene un siniestro?", "What statuses can a claim have?");
            A(M, "CHATBOT_R_SINIESTRO_ESTADOS", "Denunciado: recién cargado. En evaluación: se está analizando. Aprobado: se reconoce y tiene un monto aprobado. Rechazado: no corresponde. Pagado: ya se pagó. Se ven en Siniestros, con su historial. Los aprobados y los pagados cuentan como antecedente del cliente y pueden subir su próxima cotización.",
                "Reported: just recorded. Under assessment: being reviewed. Approved: accepted, with an approved amount. Rejected: not accepted. Paid: already paid. They are listed under Claims, with their history. Approved and paid ones count towards the customer's history and may raise their next quote.");
            // Cuotas y mora (M-04)
            A(M, "CHATBOT_P_CUOTA_PAGAR", "¿Cómo registro el pago de una cuota?", "How do I record an installment payment?");
            A(M, "CHATBOT_R_CUOTA_PAGAR", "1) Entrá a Pólizas y abrí el detalle de la póliza; en Cuotas tocá Registrar pago en la que se paga. Si ya venció, también la encontrás en el menú Cuotas. 2) Elegí el medio de pago. 3) Tocá Registrar pago y confirmá: no se puede deshacer. Si la póliza estaba suspendida por mora y no quedan cuotas vencidas, se reactiva sola.",
                "1) Go to Policies and open the policy details; under Installments click Record payment on the one being paid. If it is overdue, you can also find it in the Installments menu. 2) Choose the payment method. 3) Click Record payment and confirm: it cannot be undone. If the policy was suspended for non-payment and nothing is overdue, it is reactivated automatically.");
            A(M, "CHATBOT_P_CUOTA_MORA", "¿Qué pasa si no se paga una cuota?", "What happens if an installment is not paid?");
            A(M, "CHATBOT_R_CUOTA_MORA", "Al otro día de su vencimiento queda como Vencida y aparece en el menú Cuotas. Si pasan más de 30 días sin pagarse (el plazo se cambia en Configuración), la póliza se suspende sola por mora y deja de cubrir. Se reactiva sola al registrar el pago de todas las cuotas vencidas.",
                "The day after its due date it becomes Overdue and is listed in the Installments menu. If more than 30 days go by without payment (the period is set in Settings), the policy is suspended automatically and stops providing coverage. It is reactivated automatically once all overdue installments are paid.");
            // Correo de prueba (M-07)
            A(M, "CHATBOT_P_CORREO_PRUEBA", "¿Cómo envío un correo de prueba?", "How do I send a test email?");
            A(M, "CHATBOT_R_CORREO_PRUEBA", "1) En el menú Seguridad entrá a Configuración. 2) En Correo tocá Enviar correo de prueba. 3) Llega a tu propio email (tenés que tenerlo cargado en tu usuario) y la pantalla dice si se pudo enviar. Si falla, revisá las variables de entorno del servidor de correo. El intento queda en la bitácora.",
                "1) In the Security menu go to Settings. 2) Under Email click Send test email. 3) It goes to your own email address (it must be set on your user) and the screen tells you whether it was sent. If it fails, check the mail server environment variables. The attempt is recorded in the audit log.");
        }

        // RF-01/02/03: pantalla del webmaster SeguridadUsuarios.aspx y sus mensajes.
        private static void SeguridadUsuarios()
        {
            const string M = "SEGURIDAD_USUARIOS";
            A(M, "MENU_SEGURIDAD_USUARIOS", "Seguridad de usuarios", "User security");
            A(M, "SEGUSR_TIT", "Seguridad de usuarios", "User security");
            A(M, "SEGUSR_SUB", "Bloqueo de cuentas, intentos de login y actividad sospechosa", "Account locks, sign-in attempts and suspicious activity");
            A(M, "SEGUSR_TAB_USUARIOS", "Usuarios", "Users");
            A(M, "SEGUSR_COL_ROL", "Rol", "Role");
            A(M, "SEGUSR_COL_INTENTOS", "Intentos fallidos", "Failed attempts");
            A(M, "SEGUSR_LBL_BLOQUEO_MANUAL", "Bloqueado (manual)", "Locked (manual)");
            A(M, "SEGUSR_LBL_BLOQUEO_INTENTOS", "Bloqueado (intentos)", "Locked (failed attempts)");
            A(M, "SEGUSR_BTN_BLOQUEAR", "Bloquear", "Lock");
            A(M, "SEGUSR_BTN_DESBLOQUEAR", "Desbloquear", "Unlock");
            A(M, "SEGUSR_TIT_BLOQUEAR", "Bloquear a {0}", "Lock {0}");
            A(M, "SEGUSR_AYUDA_BLOQUEAR", "La cuenta queda bloqueada hasta que la desbloquee un webmaster. Si tiene una sesión abierta, se cierra en su próximo pedido.", "The account stays locked until a webmaster unlocks it. Any open session ends on its next request.");
            A(M, "SEGUSR_LBL_MOTIVO", "Motivo", "Reason");
            A(M, "SEGUSR_VAL_MOTIVO", "Ingresá el motivo del bloqueo", "Enter the reason for the lock");
            A(M, "SEGUSR_VAL_MOTIVO_LARGO", "El motivo admite hasta 200 caracteres", "The reason allows up to 200 characters");
            A(M, "SEGUSR_BTN_CONFIRMAR_BLOQUEO", "Bloquear cuenta", "Lock account");
            A(M, "SEGUSR_CONFIRMAR_DESBLOQUEO", "¿Desbloquear la cuenta y reiniciar sus intentos fallidos?", "Unlock the account and reset its failed attempts?");
            A(M, "SEGUSR_MSG_BLOQUEADO", "Usuario bloqueado.", "User locked.");
            A(M, "SEGUSR_MSG_DESBLOQUEADO", "Usuario desbloqueado.", "User unlocked.");
            A(M, "SEGUSR_LBL_PROPIO", "(vos)", "(you)");
            A(M, "PATENTE_BLOQUEAR_USUARIO", "Bloqueo y desbloqueo de usuarios", "User lock and unlock");
            A(M, "BITACORA_MOD_SEGURIDAD", "Seguridad", "Security");
            A(M, "ERR_USUARIO_BLOQUEO_MANUAL", "La cuenta la bloqueó un webmaster por seguridad: solo un webmaster puede desbloquearla.", "The account was locked by a webmaster for security reasons: only a webmaster can unlock it.");
            A(M, "ERR_SEGURIDAD_BLOQUEO_PROPIO", "No podés bloquear tu propia cuenta.", "You cannot lock your own account.");
            A(M, "ERR_SEGURIDAD_YA_BLOQUEADO", "La cuenta ya está bloqueada por un webmaster.", "The account is already locked by a webmaster.");
            A(M, "ERR_SEGURIDAD_NO_BLOQUEADO", "La cuenta no está bloqueada.", "The account is not locked.");
            A(M, "ERR_SEGURIDAD_ULTIMO_WEBMASTER", "Es el último webmaster activo: si se bloquea, nadie podría restaurar ni desbloquear.", "This is the last active webmaster: if it were locked, nobody could restore or unlock.");
            A(M, "ERR_SEGURIDAD_MOTIVO_REQUERIDO", "Ingresá el motivo del bloqueo.", "Enter the reason for the lock.");
            A(M, "ERR_SEGURIDAD_MOTIVO_LARGO", "El motivo admite hasta {0} caracteres, sin caracteres especiales.", "The reason allows up to {0} characters, with no special characters.");
            // RF-02: intentos de login
            A(M, "SEGUSR_TAB_INTENTOS", "Intentos de login", "Sign-in attempts");
            A(M, "SEGUSR_TAB_IPS", "IP bloqueadas", "Blocked IPs");
            A(M, "SEGUSR_AYUDA_IPS", "Una IP se bloquea sola cuando falla muchas veces contra varios usuarios en pocos minutos. Se listan los bloqueos vigentes y los de los últimos 7 días.", "An IP is blocked automatically when it fails many times against several users within a few minutes. Current blocks and those from the last 7 days are listed.");
            A(M, "SEGUSR_TOTAL_IPS", "{0} vigentes", "{0} active");
            A(M, "SEGUSR_BTN_LEVANTAR_IP", "Levantar bloqueo", "Lift block");
            A(M, "SEGUSR_CONFIRMAR_LEVANTAR_IP", "¿Levantar el bloqueo de esta IP?", "Lift the block on this IP?");
            A(M, "SEGUSR_MSG_IP_LEVANTADA", "Se levantó el bloqueo de la IP.", "The IP block was lifted.");
            A(M, "SEGUSR_LBL_IP_VIGENTE", "Bloqueada", "Blocked");
            A(M, "SEGUSR_LBL_IP_VENCIDA", "Vencido", "Expired");
            A(M, "SEGUSR_LBL_IP_LEVANTADA", "Levantado por {0}", "Lifted by {0}");
            A(M, "SEGUSR_IPS_VACIO", "No hay IP bloqueadas.", "There are no blocked IPs.");
            A(M, "SEGUSR_TIT_TOTALES", "Totales por usuario", "Totals per user");
            A(M, "SEGUSR_LBL_FILTRO_USUARIO", "Usuario", "User");
            A(M, "SEGUSR_LBL_FILTRO_RESULTADO", "Resultado", "Result");
            A(M, "SEGUSR_LBL_FILTRO_MOTIVO", "Motivo", "Reason");
            A(M, "SEGUSR_LBL_DESDE", "Desde", "From");
            A(M, "SEGUSR_LBL_HASTA", "Hasta", "To");
            A(M, "SEGUSR_LBL_EXITOSO", "Exitoso", "Successful");
            A(M, "SEGUSR_LBL_FALLIDO", "Fallido", "Failed");
            A(M, "SEGUSR_LBL_INTENTO_N", "intento {0}", "attempt {0}");
            A(M, "SEGUSR_LBL_NO_USUARIO", "{0} (no es un usuario)", "{0} (not a user)");
            A(M, "SEGUSR_COL_NOMBRE_INGRESADO", "Nombre ingresado", "Name entered");
            A(M, "SEGUSR_COL_RESULTADO", "Resultado", "Result");
            A(M, "SEGUSR_COL_MOTIVO", "Motivo", "Reason");
            A(M, "SEGUSR_COL_TOTAL", "Total", "Total");
            A(M, "SEGUSR_COL_EXITOSOS", "Exitosos", "Successful");
            A(M, "SEGUSR_COL_FALLIDOS", "Fallidos", "Failed");
            A(M, "SEGUSR_COL_ULTIMO", "Último intento", "Last attempt");
            A(M, "SEGUSR_BTN_EXPORTAR_PDF", "Exportar PDF", "Export PDF");
            A(M, "SEGUSR_INTENTOS_VACIO", "No hay intentos de login para el filtro elegido.", "No sign-in attempts match the selected filter.");
            A(M, "SEGUSR_VAL_FECHA", "Fecha inválida (aaaa/mm/dd)", "Invalid date (yyyy/mm/dd)");
            A(M, "SEGUSR_PDF_TITULO", "Intentos de login", "Sign-in attempts");
            A(M, "SEGUSR_PDF_RANGO", "Período: {0} a {1}", "Period: {0} to {1}");
            A(M, "ERR_SEGURIDAD_RANGO_FECHAS", "La fecha desde tiene que ser anterior a la fecha hasta.", "The start date must be before the end date.");
            A(M, "ERR_SEGURIDAD_IP_NO_VIGENTE", "Ese bloqueo de IP ya no está vigente.", "That IP block is no longer active.");
            A(M, "MOTIVOINTENTOLOGIN_CREDENCIALESVACIAS", "Credenciales vacías", "Empty credentials");
            A(M, "MOTIVOINTENTOLOGIN_USUARIOINEXISTENTE", "Usuario inexistente", "Unknown user");
            A(M, "MOTIVOINTENTOLOGIN_USUARIOINACTIVO", "Usuario inactivo", "Inactive user");
            A(M, "MOTIVOINTENTOLOGIN_USUARIOBLOQUEADO", "Usuario bloqueado", "Locked user");
            A(M, "MOTIVOINTENTOLOGIN_CONTRASENAINCORRECTA", "Contraseña incorrecta", "Wrong password");
            A(M, "MOTIVOINTENTOLOGIN_FILAALTERADA", "Registro alterado (DVH)", "Tampered record (DVH)");
            A(M, "MOTIVOINTENTOLOGIN_INTEGRIDADCOMPROMETIDA", "Integridad comprometida", "Integrity compromised");
            A(M, "MOTIVOINTENTOLOGIN_IPBLOQUEADA", "IP bloqueada", "Blocked IP");
            A(M, "MOTIVOINTENTOLOGIN_EXITOSO", "Exitoso", "Successful");
            A(M, "ERR_SEGURIDAD_BLOQUEO_NO_APLICADO", "No se pudo aplicar el cambio: la cuenta cambió mientras tanto o su registro no está íntegro. Actualizá la lista.", "The change could not be applied: the account changed in the meantime or its record is not intact. Refresh the list.");
        }

        // -------- Sesiones activas (M-06) --------
        private static void SesionesActivas()
        {
            const string M = "SESIONES";
            A(M, "SEGUSR_TAB_SESIONES", "Sesiones activas", "Active sessions");
            A(M, "MENU_MIS_SESIONES", "Mis sesiones", "My sessions");
            A(M, "SESIONES_TIT_PROPIAS", "Mis sesiones", "My sessions");
            A(M, "SESIONES_SUB_PROPIAS", "Dónde tenés la sesión abierta. Si no reconocés alguna, cerrala y cambiá tu contraseña.", "Where you are signed in. If you do not recognize a session, end it and change your password.");
            A(M, "SESIONES_AYUDA_WEBMASTER", "Sesiones abiertas en este momento. Al cerrar una, ese usuario queda afuera en su próximo pedido.", "Sessions open right now. When you end one, that user is signed out on their next request.");
            A(M, "SESIONES_LBL_ACTUAL", "(esta sesión)", "(this session)");
            A(M, "SESIONES_COL_NAVEGADOR", "Navegador", "Browser");
            A(M, "SESIONES_COL_INICIO", "Inicio", "Started");
            A(M, "SESIONES_LBL_NAVEGADOR", "{0} en {1}", "{0} on {1}");
            A(M, "SESIONES_LBL_OTRO_NAVEGADOR", "Otro navegador", "Other browser");
            A(M, "SESIONES_BTN_CERRAR", "Cerrar sesión", "End session");
            A(M, "SESIONES_BTN_CERRAR_TODAS", "Cerrar todas las sesiones de este usuario", "End all of this user's sessions");
            A(M, "SESIONES_BTN_CERRAR_OTRAS", "Cerrar las demás sesiones", "End my other sessions");
            A(M, "SESIONES_CONFIRMAR_CERRAR", "¿Cerrar esta sesión? Quien la esté usando va a tener que volver a iniciar sesión.", "End this session? Whoever is using it will have to sign in again.");
            A(M, "SESIONES_CONFIRMAR_CERRAR_TODAS", "¿Cerrar todas las sesiones abiertas de este usuario?", "End all open sessions of this user?");
            A(M, "SESIONES_CONFIRMAR_CERRAR_OTRAS", "¿Cerrar todas tus sesiones salvo esta?", "End all your sessions except this one?");
            A(M, "SESIONES_MSG_CERRADA", "Sesión cerrada.", "Session ended.");
            A(M, "SESIONES_MSG_CERRADAS", "Sesiones cerradas: {0}.", "Sessions ended: {0}.");
            A(M, "SESIONES_VACIO", "No hay sesiones abiertas.", "There are no open sessions.");
            A(M, "ERR_SESION_YA_CERRADA", "Esa sesión ya no está abierta. Actualizá la lista.", "That session is no longer open. Refresh the list.");
            A(M, "ERR_SESION_ACTUAL", "Es la sesión que estás usando: para cerrarla, usá Salir.", "This is the session you are using: to end it, use Sign out.");
            A(M, "MOTIVOCIERRESESION_LOGOUT", "Salió", "Signed out");
            A(M, "MOTIVOCIERRESESION_VENCIMIENTO", "Venció por inactividad", "Expired after inactivity");
            A(M, "MOTIVOCIERRESESION_FORZADO", "Cerrada a mano", "Ended manually");
            A(M, "MOTIVOCIERRESESION_BLOQUEO", "Cuenta bloqueada", "Account locked");
            A(M, "MOTIVOCIERRESESION_CAMBIOCLAVE", "Cambio de contraseña", "Password change");
            A(M, "MOTIVOCIERRESESION_BAJA", "Usuario dado de baja", "User deactivated");
            A(M, "MOTIVOCIERRESESION_INVALIDADA", "Sesión invalidada", "Session invalidated");
        }

        // -------- Doble factor (M-02) --------
        private static void DobleFactor()
        {
            const string M = "DOBLEFACTOR";
            A(M, "DOBLEFACTOR_TIT", "Verificación en dos pasos", "Two-step verification");
            A(M, "DOBLEFACTOR_SUB", "Escribí el código de 6 dígitos que muestra tu app de autenticación. Si no tenés el celular, usá uno de tus códigos de recuperación.", "Enter the 6-digit code shown by your authenticator app. If you do not have your phone, use one of your recovery codes.");
            A(M, "DOBLEFACTOR_ALTA_TIT", "Activá la verificación en dos pasos", "Turn on two-step verification");
            A(M, "DOBLEFACTOR_ALTA_SUB", "Tu cuenta administra el sistema: además de la contraseña, vas a necesitar un código de tu celular.", "Your account manages the system: besides your password, you will need a code from your phone.");
            A(M, "DOBLEFACTOR_ALTA_PASO1", "Instalá Google Authenticator, Microsoft Authenticator u otra app compatible.", "Install Google Authenticator, Microsoft Authenticator or another compatible app.");
            A(M, "DOBLEFACTOR_ALTA_PASO2", "Escaneá este código QR con la app.", "Scan this QR code with the app.");
            A(M, "DOBLEFACTOR_ALTA_PASO3", "Escribí abajo el código de 6 dígitos que te muestra.", "Enter below the 6-digit code it shows.");
            A(M, "DOBLEFACTOR_ALTA_QR_ALT", "Código QR para cargar la cuenta en la app de autenticación", "QR code to add the account to the authenticator app");
            A(M, "DOBLEFACTOR_ALTA_CLAVE", "¿No podés escanear? Cargá esta clave a mano (tipo: basada en el tiempo):", "Can't scan it? Enter this key manually (type: time-based):");
            A(M, "DOBLEFACTOR_LBL_CODIGO", "Código", "Code");
            A(M, "DOBLEFACTOR_VAL_CODIGO", "Escribí el código", "Enter the code");
            A(M, "DOBLEFACTOR_VAL_FORMATO", "El código tiene 6 dígitos (o es un código de recuperación como ABCD-2345)", "The code has 6 digits (or is a recovery code like ABCD-2345)");
            A(M, "DOBLEFACTOR_BTN_VERIFICAR", "Verificar", "Verify");
            A(M, "DOBLEFACTOR_LNK_VOLVER", "Volver a iniciar sesión", "Back to sign in");
            A(M, "DOBLEFACTOR_CODIGOS_TIT", "Guardá tus códigos de recuperación", "Save your recovery codes");
            A(M, "DOBLEFACTOR_CODIGOS_AVISO", "Se muestran una sola vez. Cada uno sirve para entrar una vez si no tenés el celular. Guardalos en un lugar seguro.", "They are shown only once. Each one lets you sign in once if you do not have your phone. Keep them somewhere safe.");
            A(M, "DOBLEFACTOR_BTN_CONTINUAR", "Ya los guardé, continuar", "I saved them, continue");
            A(M, "DOBLEFACTOR_EMERGENCIA_SUB", "El doble factor del webmaster solo se activa desde el propio servidor o con la clave de emergencia. Escribila para continuar.", "The webmaster's two-step verification can only be turned on from the server itself or with the emergency key. Enter it to continue.");
            A(M, "DOBLEFACTOR_EMERGENCIA_SIN_CLAVE", "El doble factor del webmaster solo se puede activar desde el propio servidor (localhost) o con la clave de emergencia, que no está configurada. Pedile a quien administra el servidor que lo haga.", "The webmaster's two-step verification can only be turned on from the server itself (localhost) or with the emergency key, which is not set. Ask whoever runs the server to do it.");
            A(M, "DOBLEFACTOR_LBL_EMERGENCIA", "Clave de emergencia", "Emergency key");
            A(M, "DOBLEFACTOR_VAL_EMERGENCIA", "Escribí la clave de emergencia", "Enter the emergency key");
            A(M, "DOBLEFACTOR_BTN_CONTINUAR_ALTA", "Continuar", "Continue");
            A(M, "ERR_DOBLEFACTOR_ALTA_WEBMASTER", "El doble factor del webmaster solo se puede activar desde el propio servidor o con la clave de emergencia correcta.", "The webmaster's two-step verification can only be turned on from the server itself or with the correct emergency key.");
            A(M, "ERR_DOBLEFACTOR_NO_PENDIENTE", "La verificación venció o ya no corresponde. Volvé a iniciar sesión.", "The verification expired or no longer applies. Sign in again.");
            A(M, "ERR_DOBLEFACTOR_CODIGO", "El código no es válido. Revisá que la hora del celular esté bien y probá con el código nuevo.", "The code is not valid. Check that your phone's time is correct and try the new code.");
            A(M, "ERR_DOBLEFACTOR_REINICIO_PROPIO", "No podés reiniciar tu propio doble factor: lo tiene que hacer otro webmaster.", "You cannot reset your own two-step verification: another webmaster has to do it.");
            A(M, "ERR_DOBLEFACTOR_SIN_ALTA", "Ese usuario no tiene el doble factor configurado.", "That user does not have two-step verification set up.");
            A(M, "MOTIVOINTENTOLOGIN_CODIGODOBLEFACTORINCORRECTO", "Código de doble factor incorrecto", "Wrong two-step code");
            A(M, "SEGUSR_COL_DOBLEFACTOR", "Doble factor", "Two-step");
            A(M, "SEGUSR_LBL_DF_ACTIVO", "Activo", "On");
            A(M, "SEGUSR_LBL_DF_PENDIENTE", "Pendiente de alta", "Not set up yet");
            A(M, "SEGUSR_LBL_DF_NO_REQUIERE", "No lo necesita", "Not required");
            A(M, "SEGUSR_BTN_REINICIAR_DF", "Reiniciar doble factor", "Reset two-step");
            A(M, "SEGUSR_TIT_REINICIAR_DF", "Reiniciar doble factor", "Reset two-step verification");
            A(M, "SEGUSR_TIT_REINICIAR_DF_DE", "Reiniciar el doble factor de {0}", "Reset two-step verification for {0}");
            A(M, "SEGUSR_AYUDA_REINICIAR_DF", "Se borran su clave y sus códigos de recuperación y se cierran sus sesiones. En el próximo inicio de sesión vuelve a configurar la app.", "Their key and recovery codes are deleted and their sessions are ended. On their next sign-in they set up the app again.");
            A(M, "SEGUSR_VAL_MOTIVO_DF", "Ingresá el motivo", "Enter the reason");
            A(M, "SEGUSR_MSG_DF_REINICIADO", "Doble factor reiniciado.", "Two-step verification reset.");
        }

        // Campos del Antes/Despues de un endoso (ver PaginaTraducible.TDatosEndoso).
        private static void DatosEndoso()
        {
            const string M = "POLIZADETALLE";
            A(M, "DATOENDOSO_NUMEROPOLIZA", "Número de póliza", "Policy number");
            A(M, "DATOENDOSO_PRIMA", "Prima", "Premium");
            A(M, "DATOENDOSO_ESTADO", "Estado", "Status");
            A(M, "DATOENDOSO_VEHICULOID", "Vehículo", "Vehicle");
            A(M, "DATOENDOSO_PRIMAAGREGADA", "Prima agregada", "Added premium");
            A(M, "DATOENDOSO_PRIMATOTAL", "Prima total", "Total premium");
            A(M, "DATOENDOSO_POLIZAVEHICULOID", "Vehículo en póliza", "Policy vehicle");
            A(M, "DATOENDOSO_PRIMAVEHICULO", "Prima del vehículo", "Vehicle premium");
            A(M, "DATOENDOSO_COBERTURAID", "Cobertura", "Coverage");
            A(M, "DATOENDOSO_FECHAFIN", "Fin de vigencia", "End date");
        }

        // Nombres de las familias y patentes que crea DatosSemilla (ver SujetoIdioma.NombreComponente).
        private static void ComponentesDeFabrica()
        {
            const string M = "SEGURIDAD";
            A(M, "FAMILIA_OPERADOR", "Operador", "Operator");
            A(M, "FAMILIA_SUPERVISOR", "Supervisor", "Supervisor");
            A(M, "FAMILIA_ADMINISTRADOR", "Administrador", "Administrator");
            A(M, "FAMILIA_WEBMASTER", "Webmaster", "Webmaster");
            A(M, "PATENTE_ABM_CLIENTE", "Administración de clientes", "Customer management");
            A(M, "PATENTE_ABM_VEHICULO", "Administración de vehículos", "Vehicle management");
            A(M, "PATENTE_COTIZAR", "Realizar cotizaciones", "Create quotes");
            A(M, "PATENTE_EMITIR_POLIZA", "Emitir pólizas", "Issue policies");
            A(M, "PATENTE_ENDOSAR_POLIZA", "Realizar endosos", "Endorse policies");
            A(M, "PATENTE_ABM_COBERTURA", "Administración de tipos de cobertura", "Coverage type management");
            A(M, "PATENTE_ABM_FACTOR", "Administración de factores de riesgo", "Risk factor management");
            A(M, "PATENTE_ABM_PRODUCTO", "Administración de productos", "Product management");
            A(M, "PATENTE_ABM_DESCUENTO", "Administración de descuentos", "Discount management");
            A(M, "PATENTE_ABM_USUARIO", "Administración de usuarios", "User management");
            A(M, "PATENTE_ABM_FAMILIA", "Administración de familias", "Family management");
            A(M, "PATENTE_ABM_PATENTE", "Administración de patentes", "Permission management");
            A(M, "PATENTE_ABM_IDIOMA", "Administración de idiomas", "Language management");
            A(M, "PATENTE_VER_BITACORA", "Ver bitácora del sistema", "View system log");
            A(M, "PATENTE_WEBMASTER", "Acceso de emergencia con bypass de DV", "Emergency access (integrity check bypass)");
        }

        // Valores de la columna Modulo de la bitacora (los escribe el sistema).
        private static void ModulosBitacora()
        {
            const string M = "BITACORA";
            A(M, "BITACORA_MOD_AUTH", "Autenticación", "Authentication");
            A(M, "BITACORA_MOD_BACKUP", "Backup", "Backup");
            A(M, "BITACORA_MOD_BITACORA", "Bitácora", "Audit log");
            A(M, "BITACORA_MOD_CLIENTE", "Cliente", "Customer");
            A(M, "BITACORA_MOD_COTIZACION", "Cotización", "Quote");
            A(M, "BITACORA_MOD_DESCUENTO", "Descuento", "Discount");
            A(M, "BITACORA_MOD_ERROR", "Error", "Error");
            A(M, "BITACORA_MOD_FACTORRIESGO", "Factor de riesgo", "Risk factor");
            A(M, "BITACORA_MOD_FAMILIA", "Familia", "Family");
            A(M, "BITACORA_MOD_IDIOMA", "Idioma", "Language");
            A(M, "BITACORA_MOD_INTEGRIDAD", "Integridad", "Integrity");
            A(M, "BITACORA_MOD_PATENTE", "Patente", "Permission");
            A(M, "BITACORA_MOD_POLIZA", "Póliza", "Policy");
            A(M, "BITACORA_MOD_PRODUCTO", "Producto", "Product");
            A(M, "BITACORA_MOD_RESTORE", "Restore", "Restore");
            A(M, "BITACORA_MOD_TIPOCOBERTURA", "Tipo de cobertura", "Coverage type");
            A(M, "BITACORA_MOD_TRADUCCION", "Traducción", "Translation");
            A(M, "BITACORA_MOD_USUARIO", "Usuario", "User");
            A(M, "BITACORA_MOD_VEHICULO", "Vehículo", "Vehicle");
        }

        private static void Comun()
        {
            const string M = "COMUN";
            A(M, "BTN_EDITAR", "Editar", "Edit");
            A(M, "BTN_BAJA", "Baja", "Deactivate");
            A(M, "BTN_ELIMINAR", "Eliminar", "Delete");
            A(M, "BTN_GUARDAR_CAMBIOS", "Guardar cambios", "Save changes");
            A(M, "BTN_CANCELAR", "Cancelar", "Cancel");
            A(M, "BTN_BUSCAR", "Buscar", "Search");
            A(M, "BTN_LIMPIAR", "Limpiar", "Clear");
            A(M, "BTN_VOLVER", "Volver", "Back");
            A(M, "BTN_CERRAR", "Cerrar", "Close");
            A(M, "BTN_ADMINISTRAR", "Administrar", "Manage");
            A(M, "COL_NOMBRE", "Nombre", "Name");
            A(M, "COL_CODIGO", "Código", "Code");
            A(M, "COL_DESCRIPCION", "Descripción", "Description");
            A(M, "COL_ESTADO", "Estado", "Status");
            A(M, "COL_FECHA", "Fecha", "Date");
            A(M, "COL_ACCIONES", "Acciones", "Actions");
            A(M, "LBL_SELECCIONAR", "Seleccionar...", "Select...");
            A(M, "LBL_TODOS", "Todos", "All");
            A(M, "LBL_SI", "Sí", "Yes");
            A(M, "LBL_NO", "No", "No");
            A(M, "LBL_ACTIVO", "Activo", "Active");
            A(M, "LBL_INACTIVO", "Inactivo", "Inactive");
            A(M, "CONFIRMAR_BAJA", "¿Dar de baja este registro?", "Deactivate this record?");
            A(M, "CONFIRMAR_BAJA_DE", "¿Dar de baja {0}?", "Deactivate {0}?");
            // Modal de confirmacion de acciones peligrosas (D-04).
            A(M, "CONFIRMAR_TIT", "Confirmar acción", "Confirm action");
            A(M, "BTN_CONFIRMAR", "Confirmar", "Confirm");
            A(M, "CONFIRMAR_CASILLA", "Revisé los datos y quiero continuar", "I checked the details and want to continue");
            A(M, "CONFIRMAR_CASILLA_IRREVERSIBLE", "Entiendo que esta acción no se puede deshacer", "I understand this action cannot be undone");
            A(M, "CONFIRMAR_LBL_ARCHIVO", "Archivo", "File");
            A(M, "CONFIRMAR_LBL_FECHA_BACKUP", "Fecha del backup", "Backup date");
            A(M, "CONFIRMAR_LBL_POLIZA", "Póliza", "Policy");
            A(M, "CONFIRMAR_LBL_USUARIO", "Usuario", "User");
            A(M, "CONFIRMAR_LBL_IP", "IP", "IP");
            A(M, "BACKUP_CONFIRMAR_TIT", "Restaurar backup", "Restore backup");
            A(M, "BACKUP_CONFIRMAR_PERDIDA", "Se pierde todo lo que se cargó o modificó después de la fecha del backup: pólizas, cotizaciones, usuarios, configuración y bitácora.", "Everything entered or changed after the backup date is lost: policies, quotes, users, settings and audit log.");
            A(M, "POLIZADETALLE_CONFIRMAR_CANCELAR_CONSEC", "La póliza queda sin cobertura y no se puede reactivar.", "The policy loses its coverage and cannot be reactivated.");
            A(M, "LBL_RESULTADOS", "{0} resultado(s)", "{0} result(s)");
            A(M, "LBL_BUSCAR", "Buscar", "Search");
            A(M, "LBL_FORMATO_FECHA", "AAAA/MM/DD", "YYYY/MM/DD");
            A(M, "LBL_AYUDA_FECHA", "Formato: {0}", "Format: {0}");
            A(M, "LBL_ABRIR_CALENDARIO", "Abrir calendario", "Open calendar");
        }

        private static void Menu()
        {
            const string M = "MENU";
            A(M, "MENU_DASHBOARD", "Dashboard", "Dashboard");
            A(M, "MENU_CLIENTES", "Clientes", "Customers");
            A(M, "MENU_COTIZACIONES", "Cotizaciones", "Quotes");
            A(M, "MENU_POLIZAS", "Pólizas", "Policies");
            A(M, "MENU_CATALOGOS", "Catálogos", "Catalogs");
            A(M, "MENU_PRODUCTOS", "Productos", "Products");
            A(M, "MENU_COBERTURAS", "Tipos de cobertura", "Coverage types");
            A(M, "MENU_FACTORES", "Factores de riesgo", "Risk factors");
            A(M, "MENU_DESCUENTOS", "Descuentos", "Discounts");
            A(M, "MENU_SEGURIDAD", "Seguridad", "Security");
            A(M, "MENU_USUARIOS", "Usuarios", "Users");
            A(M, "MENU_FAMILIAS", "Familias", "Families");
            A(M, "MENU_PATENTES", "Patentes", "Permissions");
            A(M, "MENU_BITACORA", "Bitácora", "Audit log");
            A(M, "MENU_BACKUP", "Backup", "Backup");
            A(M, "MENU_IDIOMAS", "Idiomas", "Languages");
            A(M, "MENU_IDIOMA", "Idioma", "Language");
            A(M, "MENU_USUARIO", "Usuario", "User");
            A(M, "MENU_SALIR", "Salir", "Sign out");
            A(M, "MENU_CAMBIAR_CLAVE", "Cambiar contraseña", "Change password");
            A(M, "MENU_TOGGLE", "Mostrar u ocultar el menú", "Toggle navigation");
            A(M, "MENU_FOOTER", "© 2026 InsurMaster. Todos los derechos reservados.", "© 2026 InsurMaster. All rights reserved.");
        }

        private static void Login()
        {
            const string M = "LOGIN";
            A(M, "LOGIN_TITULO", "Iniciar sesión", "Sign in");
            A(M, "LOGIN_USUARIO", "Usuario", "Username");
            A(M, "LOGIN_CONTRASENA", "Contraseña", "Password");
            A(M, "LOGIN_INGRESAR", "Ingresar", "Sign in");
            A(M, "LOGIN_SUBTITULO", "Ingresá con tu usuario y contraseña para continuar.", "Enter your username and password to continue.");
            A(M, "LOGIN_LEMA", "Cotización y gestión de seguros de autos, en un solo lugar.", "Car insurance quoting and management, all in one place.");
            A(M, "LOGIN_MOSTRAR_CLAVE", "Mostrar contraseña", "Show password");
            A(M, "LOGIN_OCULTAR_CLAVE", "Ocultar contraseña", "Hide password");
            A(M, "LOGIN_VAL_USUARIO", "Usuario requerido", "Username is required");
            A(M, "LOGIN_VAL_USUARIO_FORMATO", "Usuario inválido", "Invalid username");
            A(M, "LOGIN_VAL_CONTRASENA", "Contraseña requerida", "Password is required");
            A(M, "LOGIN_VAL_CONTRASENA_MIN", "Mínimo 6 caracteres", "At least 6 characters");
            // Formularios sin sesion (login, doble factor, recuperacion): A-15.
            A(M, "ERR_FORMULARIO_VENCIDO", "El formulario venció o no se pudo verificar. Completalo de nuevo.", "The form expired or could not be verified. Please fill it in again.");
        }

        private static void Patentes()
        {
            const string M = "PATENTES";
            A(M, "PATENTES_TIT", "Patentes", "Permissions");
            A(M, "PATENTES_COL_ORIGEN", "Origen", "Origin");
            A(M, "PATENTES_LBL_SISTEMA", "Sistema", "System");
            A(M, "PATENTES_LBL_PROPIA", "Propia", "Custom");
            A(M, "PATENTES_VACIO", "Todavía no hay patentes.", "There are no permissions yet.");
            A(M, "PATENTES_TIT_EDITAR", "Editar patente", "Edit permission");
            A(M, "PATENTES_VAL_NOMBRE", "Ingresá un nombre", "Enter a name");
            A(M, "PATENTES_MSG_ACTUALIZADA", "Patente actualizada.", "Permission updated.");
            A(M, "PATENTES_MSG_BAJA", "Patente dada de baja.", "Permission deactivated.");
            A(M, "PATENTES_PH_BUSCAR", "Código o nombre", "Code or name");
            A(M, "PATENTES_PH_NOMBRE", "Reporte mensual", "Monthly report");
            A(M, "PATENTES_SUB_FIJAS", "Permisos que define el sistema, uno por funcionalidad. Se reparten armando familias en la pantalla Familias.", "Permissions defined by the system, one per feature. They are handed out by building families in the Families screen.");
            A(M, "PATENTES_COL_ASIGNADA", "Asignada a", "Assigned to");
            A(M, "PATENTES_LBL_SIN_ASIGNAR", "Sin asignar", "Not assigned");
            A(M, "PATENTES_LBL_FAMILIAS", "Familias: {0}", "Families: {0}");
            A(M, "PATENTES_LBL_USUARIOS", "Usuarios: {0}", "Users: {0}");
            A(M, "PATENTES_LBL_CODIGO_EN_CODIGO", "El código no se puede cambiar: lo usa el sistema para habilitar la funcionalidad.", "The code cannot be changed: the system uses it to enable the feature.");
        }

        private static void PantallaIdiomas()
        {
            const string M = "IDIOMAS";
            A(M, "IDIOMAS_TIT", "Idiomas", "Languages");
            A(M, "IDIOMAS_SUB", "Idiomas disponibles y textos de cada pantalla", "Available languages and the texts of every screen");
            A(M, "IDIOMAS_BTN_NUEVO", "Nuevo idioma", "New language");
            A(M, "IDIOMAS_BTN_CREAR", "Crear idioma", "Create language");
            A(M, "IDIOMAS_BTN_TRADUCCIONES", "Traducciones", "Translations");
            A(M, "IDIOMAS_BTN_DEFECTO", "Usar por defecto", "Set as default");
            A(M, "IDIOMAS_COL_TRADUCCIONES", "Traducciones", "Translations");
            A(M, "IDIOMAS_LBL_DEFECTO", "Defecto", "Default");
            A(M, "IDIOMAS_LBL_PENDIENTES", "{0} pendientes", "{0} pending");
            A(M, "IDIOMAS_LBL_PENDIENTE", "Pendiente", "Pending");
            A(M, "IDIOMAS_VACIO", "Todavía no hay idiomas.", "There are no languages yet.");
            A(M, "IDIOMAS_TIT_NUEVO", "Nuevo idioma", "New language");
            A(M, "IDIOMAS_TIT_EDITAR", "Editar idioma: {0}", "Edit language: {0}");
            A(M, "IDIOMAS_CHK_DEFECTO", "Idioma por defecto", "Default language");
            A(M, "IDIOMAS_AYUDA_COPIA", "Al crear un idioma se copian todos los textos del idioma por defecto marcados con * para que los completes.", "When a language is created, every text of the default language is copied and marked with * so you can complete it.");
            A(M, "IDIOMAS_VAL_CODIGO", "Ingresá un código", "Enter a code");
            A(M, "IDIOMAS_VAL_CODIGO_FORMATO", "Dos letras, o dos-dos: por ejemplo en o pt-br", "Two letters, or two-two: for example en or pt-br");
            A(M, "IDIOMAS_VAL_NOMBRE", "Ingresá un nombre", "Enter a name");
            A(M, "IDIOMAS_MSG_CREADO", "Idioma creado. Se copiaron {0} traducciones marcadas con * para completar.", "Language created. {0} translations were copied and marked with * to be completed.");
            A(M, "IDIOMAS_MSG_GUARDADO", "Idioma guardado.", "Language saved.");
            A(M, "IDIOMAS_MSG_DEFECTO", "El idioma por defecto se actualizó.", "The default language was updated.");
            A(M, "IDIOMAS_MSG_BAJA", "Idioma dado de baja.", "Language deactivated.");
            A(M, "IDIOMAS_TIT_TRADUCCIONES", "Traducciones", "Translations");
            A(M, "IDIOMAS_TIT_TRADUCCIONES_DE", "Traducciones de {0}", "{0} translations");
            A(M, "IDIOMAS_BTN_NUEVA_TRAD", "Nueva traducción", "New translation");
            A(M, "IDIOMAS_BTN_CREAR_TRAD", "Crear traducción", "Create translation");
            A(M, "IDIOMAS_LBL_MODULO", "Módulo", "Module");
            A(M, "IDIOMAS_LBL_BUSCAR", "Buscar", "Search");
            A(M, "IDIOMAS_PH_BUSCAR", "Clave o texto", "Key or text");
            A(M, "IDIOMAS_COL_CLAVE", "Clave", "Key");
            A(M, "IDIOMAS_COL_TEXTO", "Texto", "Text");
            A(M, "IDIOMAS_TRAD_VACIO", "No hay traducciones para mostrar.", "There are no translations to show.");
            A(M, "IDIOMAS_TIT_NUEVA_TRAD", "Nueva traducción", "New translation");
            A(M, "IDIOMAS_TIT_EDITAR_TRAD", "Editar traducción: {0}", "Edit translation: {0}");
            A(M, "IDIOMAS_VAL_CLAVE", "Ingresá una clave", "Enter a key");
            A(M, "IDIOMAS_VAL_CLAVE_FORMATO", "Letras, números, guión o guión bajo", "Letters, digits, hyphen or underscore");
            A(M, "IDIOMAS_VAL_TEXTO", "Ingresá el texto", "Enter the text");
            A(M, "IDIOMAS_MSG_TRAD_GUARDADA", "Traducción guardada.", "Translation saved.");
            A(M, "IDIOMAS_MSG_TRAD_ELIMINADA", "Traducción eliminada.", "Translation deleted.");
            A(M, "IDIOMAS_CONFIRMAR_ELIMINAR", "¿Eliminar la traducción {0}?", "Delete translation {0}?");
        }

        private static void Coberturas()
        {
            const string M = "COBERTURAS";
            A(M, "COBERTURAS_TIT", "Tipos de cobertura", "Coverage types");
            A(M, "COBERTURAS_SUB", "Alcances que puede tener una póliza", "Scopes a policy can have");
            A(M, "COBERTURAS_BTN_NUEVA", "Nueva cobertura", "New coverage");
            A(M, "COBERTURAS_BTN_CREAR", "Crear cobertura", "Create coverage");
            A(M, "COBERTURAS_COL_CATEGORIA", "Categoría", "Category");
            A(M, "COBERTURAS_COL_PCT_PRIMA", "% Prima", "% Premium");
            A(M, "COBERTURAS_COL_SUMA_ASEG", "Suma aseg.", "Sum insured");
            A(M, "COBERTURAS_COL_FRANQ", "Franq", "Deductible");
            A(M, "COBERTURAS_VACIO", "Sin coberturas registradas.", "No coverages registered.");
            A(M, "COBERTURAS_TIT_NUEVA", "Nueva cobertura", "New coverage");
            A(M, "COBERTURAS_TIT_EDITAR", "Editar cobertura #{0}", "Edit coverage #{0}");
            A(M, "COBERTURAS_LBL_PCT_PRIMA", "Porcentaje sobre prima (%)", "Percentage of premium (%)");
            A(M, "COBERTURAS_LBL_FRANQUICIA", "Franquicia", "Deductible");
            A(M, "COBERTURAS_LBL_LIMITE", "Límite de cobertura", "Coverage limit");
            A(M, "COBERTURAS_LBL_SUMA", "Suma asegurada", "Sum insured");
            A(M, "COBERTURAS_LBL_PRIMA_BASE", "Prima base", "Base premium");
            A(M, "COBERTURAS_LBL_RC", "Responsabilidad civil", "Third-party liability");
            A(M, "COBERTURAS_LBL_TERCEROS", "Terceros completos", "Comprehensive third-party");
            A(M, "COBERTURAS_LBL_TODO_RIESGO", "Todo riesgo", "All risks");
            A(M, "COBERTURAS_VAL_NOMBRE", "Nombre requerido", "Name is required");
            A(M, "COBERTURAS_VAL_CATEGORIA", "Categoría requerida", "Category is required");
            A(M, "COBERTURAS_VAL_PCT", "Porcentaje requerido", "Percentage is required");
            A(M, "COBERTURAS_VAL_NUMERO", "Debe ser un número válido", "Must be a valid number");
            A(M, "COBERTURAS_VAL_PCT_RANGO", "Entre 0 y 200", "Between 0 and 200");
            A(M, "COBERTURAS_VAL_RANGO", "Fuera de rango", "Out of range");
            A(M, "COBERTURAS_VAL_FRANQ_SUMA", "Franquicia mayor a la suma", "Deductible exceeds the sum insured");
            A(M, "COBERTURAS_VAL_LIMITE_SUMA", "Límite menor a la suma", "Limit is below the sum insured");
            A(M, "COBERTURAS_VAL_SUMA", "Suma requerida", "Sum insured is required");
            A(M, "COBERTURAS_VAL_SUMA_POSITIVA", "Debe ser mayor a 0", "Must be greater than 0");
            A(M, "COBERTURAS_VAL_PRIMA", "Prima requerida", "Premium is required");
            A(M, "COBERTURAS_VAL_DESC", "Descripción requerida", "Description is required");
            A(M, "COBERTURAS_MSG_GUARDADA", "Cobertura guardada.", "Coverage saved.");
            A(M, "COBERTURAS_MSG_BAJA", "Cobertura dada de baja.", "Coverage deactivated.");
            A(M, "COBERTURAS_PH_BUSCAR", "Nombre o descripción", "Name or description");
        }

        private static void Productos()
        {
            const string M = "PRODUCTOS";
            A(M, "PRODUCTOS_TIT", "Productos", "Products");
            A(M, "PRODUCTOS_SUB", "Planes de seguro que se pueden cotizar", "Insurance plans available for quoting");
            A(M, "PRODUCTOS_BTN_NUEVO", "Nuevo producto", "New product");
            A(M, "PRODUCTOS_BTN_CREAR", "Crear producto", "Create product");
            A(M, "PRODUCTOS_COL_TIPO", "Tipo", "Type");
            A(M, "PRODUCTOS_COL_EDAD", "Edad", "Age");
            A(M, "PRODUCTOS_COL_ANIO_MIN", "Año mín. vehículo", "Min. vehicle year");
            A(M, "PRODUCTOS_VACIO", "Todavía no hay productos.", "There are no products yet.");
            A(M, "PRODUCTOS_TIT_NUEVO", "Nuevo producto", "New product");
            A(M, "PRODUCTOS_TIT_EDITAR", "Editar: {0}", "Edit: {0}");
            A(M, "PRODUCTOS_LBL_TIPO_SEGURO", "Tipo de seguro", "Insurance type");
            A(M, "PRODUCTOS_LBL_PRIMA_BASE", "Prima base", "Base premium");
            A(M, "PRODUCTOS_LBL_EDAD_MIN", "Edad mínima", "Minimum age");
            A(M, "PRODUCTOS_LBL_EDAD_MAX", "Edad máxima", "Maximum age");
            A(M, "PRODUCTOS_LBL_ANIO_MIN", "Año mínimo del vehículo", "Minimum vehicle year");
            A(M, "PRODUCTOS_VAL_NOMBRE", "Ingresá un nombre", "Enter a name");
            A(M, "PRODUCTOS_VAL_TIPO", "Elegí un tipo", "Choose a type");
            A(M, "PRODUCTOS_VAL_PRIMA", "Ingresá la prima", "Enter the premium");
            A(M, "PRODUCTOS_VAL_PRIMA_FORMATO", "Prima inválida", "Invalid premium");
            A(M, "PRODUCTOS_VAL_RANGO", "Fuera de rango", "Out of range");
            A(M, "PRODUCTOS_VAL_REQUERIDA", "Requerida", "Required");
            A(M, "PRODUCTOS_VAL_REQUERIDO", "Requerido", "Required");
            A(M, "PRODUCTOS_VAL_EDAD_MIN_RANGO", "Entre 16 y 100", "Between 16 and 100");
            A(M, "PRODUCTOS_VAL_EDAD_MIN_MAX", "No puede superar la máxima", "Cannot exceed the maximum");
            A(M, "PRODUCTOS_VAL_EDAD_MAX_RANGO", "Entre 16 y 120", "Between 16 and 120");
            A(M, "PRODUCTOS_VAL_ANIO_RANGO", "Entre 1900 y 2100", "Between 1900 and 2100");
            A(M, "PRODUCTOS_VAL_DESC", "Ingresá una descripción", "Enter a description");
            A(M, "PRODUCTOS_MSG_CREADO", "Producto creado.", "Product created.");
            A(M, "PRODUCTOS_MSG_ACTUALIZADO", "Producto actualizado.", "Product updated.");
            A(M, "PRODUCTOS_MSG_BAJA", "Producto dado de baja.", "Product deactivated.");
            A(M, "PRODUCTOS_PH_BUSCAR", "Nombre o descripción", "Name or description");
        }

        private static void Factores()
        {
            const string M = "FACTORES";
            A(M, "FACTORES_TIT", "Factores de riesgo", "Risk factors");
            A(M, "FACTORES_SUB", "Multiplicadores que ajustan la prima", "Multipliers that adjust the premium");
            A(M, "FACTORES_BTN_NUEVO", "Nuevo factor", "New factor");
            A(M, "FACTORES_BTN_CREAR", "Crear factor", "Create factor");
            A(M, "FACTORES_LBL_EDAD", "Edad", "Age");
            A(M, "FACTORES_LBL_ZONA", "Zona", "Zone");
            A(M, "FACTORES_LBL_ANTIGUEDAD", "Antigüedad del vehículo", "Vehicle age");
            A(M, "FACTORES_LBL_TIPO_VEHICULO", "Tipo de vehículo", "Vehicle type");
            A(M, "FACTORES_LBL_ANTECEDENTES", "Antecedentes", "Claims history");
            A(M, "FACTORES_LBL_HISTORIAL", "Historial", "Record");
            A(M, "FACTORES_TIT_GRILLA", "Factores de {0}", "{0} factors");
            A(M, "FACTORES_LBL_TIPO", "Tipo: {0}", "Type: {0}");
            A(M, "FACTORES_AYUDA_EDAD", "Rango en años. Ej. \"18-25\", \"26-35\", \"66+\".", "Age range in years, e.g. \"18-25\", \"26-35\", \"66+\".");
            A(M, "FACTORES_AYUDA_ZONA", "Código de zona. Ej. CABA, GBA, INTERIOR, RURAL.", "Zone code, e.g. CABA, GBA, INTERIOR, RURAL.");
            A(M, "FACTORES_AYUDA_ANTIGUEDAD", "Rango en años del vehículo. Ej. \"0-3\", \"4-7\", \"16+\".", "Vehicle age range in years, e.g. \"0-3\", \"4-7\", \"16+\".");
            A(M, "FACTORES_AYUDA_TIPO_VEHICULO", "Categoría del vehículo en mayúsculas. Ej. SEDAN, SUV, MOTO.", "Vehicle category in uppercase, e.g. SEDAN, SUV, MOTO.");
            A(M, "FACTORES_AYUDA_ANTECEDENTES", "Cantidad de siniestros. Ej. \"0\", \"1\", \"2\", \"4+\".", "Number of claims, e.g. \"0\", \"1\", \"2\", \"4+\".");
            A(M, "FACTORES_AYUDA_HISTORIAL", "Código de historial. \"LIMPIO\" o \"CON_OBS\".", "Record code: \"LIMPIO\" or \"CON_OBS\".");
            A(M, "FACTORES_COL_CLAVE", "Clave", "Key");
            A(M, "FACTORES_COL_MULT", "Mult", "Mult.");
            A(M, "FACTORES_VACIO", "Sin factores registrados para este tipo.", "No factors registered for this type.");
            A(M, "FACTORES_TIT_NUEVO", "Nuevo factor", "New factor");
            A(M, "FACTORES_TIT_EDITAR", "Editar: {0}", "Edit: {0}");
            A(M, "FACTORES_LBL_MULTIPLICADOR", "Multiplicador", "Multiplier");
            A(M, "FACTORES_VAL_CLAVE", "Ingresá una clave", "Enter a key");
            A(M, "FACTORES_VAL_MULT", "Ingresá un multiplicador", "Enter a multiplier");
            A(M, "FACTORES_VAL_NUMERO", "Debe ser un número válido", "Must be a valid number");
            A(M, "FACTORES_VAL_RANGO", "Fuera de rango", "Out of range");
            A(M, "FACTORES_VAL_DECIMALES", "Máximo 4 decimales", "Up to 4 decimal places");
            A(M, "FACTORES_VAL_DESC_LARGO", "Máximo 500 caracteres", "Up to 500 characters");
            A(M, "FACTORES_TIT_MAPA", "Mapa de zonas", "Zone map");
            A(M, "FACTORES_LBL_LEYENDA", "Leyenda", "Legend");
            A(M, "FACTORES_LBL_SIN_FACTOR", "(sin factor)", "(no factor)");
            A(M, "FACTORES_LBL_ZONAS_EN_MAPA", "En el mapa", "On the map");
            A(M, "FACTORES_LBL_MAPA_AMBA", "Detalle: CABA y GBA", "Detail: CABA and GBA");
            A(M, "FACTORES_LBL_ZONAS_SIN_AREA", "Sin área en el mapa", "No area on the map");
            A(M, "FACTORES_AYUDA_ZONAS_SIN_AREA", "Se asignan por tipo de lugar (por ejemplo, rural), no por ubicación: no tienen una región propia que dibujar.", "Assigned by type of place (e.g. rural), not by location: they have no region of their own to draw.");
            A(M, "FACTORES_LBL_MAPA_MULT", "Multiplicador:", "Multiplier:");
            A(M, "FACTORES_LBL_MAPA_CLIENTES", "Clientes en zona:", "Customers in zone:");
            A(M, "FACTORES_MSG_CREADO", "Factor creado.", "Factor created.");
            A(M, "FACTORES_MSG_ACTUALIZADO", "Factor actualizado.", "Factor updated.");
            A(M, "FACTORES_MSG_BAJA", "Factor dado de baja.", "Factor deactivated.");
            A(M, "FACTORES_PH_BUSCAR", "Clave o descripción", "Key or description");
        }

        private static void Descuentos()
        {
            const string M = "DESCUENTOS";
            A(M, "DESCUENTOS_TIT", "Descuentos", "Discounts");
            A(M, "DESCUENTOS_SUB", "Promociones aplicables a una cotización", "Promotions applicable to a quote");
            A(M, "DESCUENTOS_BTN_NUEVO", "Nuevo descuento", "New discount");
            A(M, "DESCUENTOS_BTN_CREAR", "Crear descuento", "Create discount");
            A(M, "DESCUENTOS_COL_TIPO", "Tipo", "Type");
            A(M, "DESCUENTOS_COL_VALOR", "Valor", "Value");
            A(M, "DESCUENTOS_VACIO", "Sin descuentos registrados.", "No discounts registered.");
            A(M, "DESCUENTOS_TIT_NUEVO", "Nuevo descuento", "New discount");
            A(M, "DESCUENTOS_TIT_EDITAR", "Editar descuento #{0}", "Edit discount #{0}");
            A(M, "DESCUENTOS_LBL_PORCENTAJE", "Porcentaje", "Percentage");
            A(M, "DESCUENTOS_LBL_MONTO_FIJO", "Monto fijo", "Fixed amount");
            A(M, "DESCUENTOS_LBL_ESCALONADO", "Escalonado", "Tiered");
            A(M, "DESCUENTOS_LBL_VALOR", "Valor (% o $)", "Value (% or $)");
            A(M, "DESCUENTOS_LBL_VALOR_EXTRA", "Valor extra (escalonado)", "Extra value (tiered)");
            A(M, "DESCUENTOS_LBL_MONTO_MIN", "Monto mínimo (escalonado)", "Minimum amount (tiered)");
            A(M, "DESCUENTOS_LBL_VIGENCIA_DESDE", "Vigencia desde", "Valid from");
            A(M, "DESCUENTOS_LBL_VIGENCIA_HASTA", "Vigencia hasta", "Valid until");
            A(M, "DESCUENTOS_LBL_REQUIERE_APROB", "Requiere aprobación", "Requires approval");
            A(M, "DESCUENTOS_VAL_CODIGO", "Código requerido", "Code is required");
            A(M, "DESCUENTOS_VAL_CODIGO_FORMATO", "Código inválido: de 3 a 20 letras, números o guion bajo", "Invalid code: 3 to 20 letters, numbers or underscores");
            A(M, "DESCUENTOS_VAL_NOMBRE", "Nombre requerido", "Name is required");
            A(M, "DESCUENTOS_VAL_TIPO", "Tipo requerido", "Type is required");
            A(M, "DESCUENTOS_VAL_VALOR", "Valor requerido", "Value is required");
            A(M, "DESCUENTOS_VAL_NUMERO", "Debe ser un número válido", "Must be a valid number");
            A(M, "DESCUENTOS_VAL_VALOR_RANGO", "Valor fuera de rango", "Value out of range");
            A(M, "DESCUENTOS_VAL_VALOR_EXTRA_RANGO", "Valor extra fuera de rango", "Extra value out of range");
            A(M, "DESCUENTOS_VAL_MONTO_MIN_RANGO", "Monto mínimo fuera de rango", "Minimum amount out of range");
            A(M, "DESCUENTOS_VAL_VIGENCIA", "Vigencia inválida", "Invalid validity period");
            A(M, "DESCUENTOS_VAL_DESC_LARGO", "Máximo 500 caracteres", "Up to 500 characters");
            A(M, "DESCUENTOS_MSG_GUARDADO", "Descuento guardado.", "Discount saved.");
            A(M, "DESCUENTOS_MSG_BAJA", "Descuento dado de baja.", "Discount deactivated.");
            A(M, "DESCUENTOS_PH_BUSCAR", "Código, nombre o descripción", "Code, name or description");
        }

        private static void Usuarios()
        {
            const string M = "USUARIOS";
            A(M, "USUARIOS_TIT", "Usuarios", "Users");
            A(M, "CAMBIARCLAVE_TIT", "Cambiar contraseña", "Change password");
            A(M, "CAMBIARCLAVE_SUB", "Cambiá la contraseña con la que entrás al sistema.", "Change the password you use to sign in.");
            A(M, "CAMBIARCLAVE_LBL_ACTUAL", "Contraseña actual", "Current password");
            A(M, "CAMBIARCLAVE_LBL_NUEVA", "Contraseña nueva", "New password");
            A(M, "CAMBIARCLAVE_LBL_REPETIR", "Repetir contraseña nueva", "Repeat new password");
            A(M, "CAMBIARCLAVE_OBLIGATORIO", "Antes de seguir tenés que cambiar tu contraseña: la que tenés la eligió otra persona.", "Before you continue you must change your password: the current one was chosen by someone else.");
            A(M, "CAMBIARCLAVE_BTN_SALTEAR", "Saltear (solo demo)", "Skip (demo only)");
            A(M, "USUARIOS_LBL_AYUDA_CAMBIO_OBLIGATORIO", "Si le ponés o le cambiás la contraseña a otro usuario, la va a tener que cambiar en su próximo ingreso.", "If you set or change another user's password, they will have to change it the next time they sign in.");
            A(M, "CAMBIARCLAVE_VAL_ACTUAL", "Ingresá tu contraseña actual", "Enter your current password");
            A(M, "CAMBIARCLAVE_VAL_REPETIR", "Repetí la contraseña nueva", "Repeat the new password");
            A(M, "CAMBIARCLAVE_VAL_COINCIDEN", "Las contraseñas no coinciden", "The passwords do not match");
            A(M, "CAMBIARCLAVE_BTN_GUARDAR", "Cambiar contraseña", "Change password");
            A(M, "CAMBIARCLAVE_MSG_OK", "Contraseña cambiada. La próxima vez entrá con la nueva.", "Password changed. Use the new one next time you sign in.");
            A(M, "USUARIOS_SUB", "Acceso al sistema y permisos asignados", "System access and assigned permissions");
            A(M, "USUARIOS_BTN_NUEVO", "Nuevo usuario", "New user");
            A(M, "USUARIOS_BTN_CREAR", "Crear usuario", "Create user");
            A(M, "USUARIOS_BTN_DESBLOQUEAR", "Desbloquear", "Unlock");
            A(M, "USUARIOS_COL_USUARIO", "Usuario", "User");
            A(M, "USUARIOS_COL_ASIGNACIONES", "Asignaciones", "Assignments");
            A(M, "USUARIOS_COL_ULTIMO_ACCESO", "Último acceso", "Last sign-in");
            A(M, "USUARIOS_LBL_BLOQUEADO", "Bloqueado", "Locked");
            A(M, "USUARIOS_LBL_SIN_ASIGNAR", "Sin asignar", "Unassigned");
            A(M, "USUARIOS_VACIO", "Todavía no hay usuarios.", "There are no users yet.");
            A(M, "USUARIOS_TIT_NUEVO", "Nuevo usuario", "New user");
            A(M, "USUARIOS_TIT_EDITAR", "Editar: {0}", "Edit: {0}");
            A(M, "USUARIOS_LBL_USUARIO", "Nombre de usuario", "Username");
            A(M, "USUARIOS_LBL_EMAIL", "Email", "Email");
            A(M, "USUARIOS_LBL_CONTRASENA", "Contraseña", "Password");
            A(M, "USUARIOS_LBL_AYUDA_CONTRASENA", "Mínimo 8, con mayúscula, minúscula, número y símbolo.", "At least 8 characters, with uppercase, lowercase, a digit and a symbol.");
            A(M, "USUARIOS_LBL_AYUDA_CONTRASENA_EDITAR", "Dejala vacía para no cambiarla.", "Leave it blank to keep the current password.");
            A(M, "USUARIOS_VAL_USUARIO", "Ingresá un usuario", "Enter a username");
            A(M, "USUARIOS_VAL_USUARIO_FORMATO", "Entre 3 y 50 caracteres, sin espacios", "Between 3 and 50 characters, no spaces");
            A(M, "USUARIOS_VAL_EMAIL", "Ingresá un email", "Enter an email");
            A(M, "USUARIOS_VAL_EMAIL_FORMATO", "Email inválido", "Invalid email");
            A(M, "USUARIOS_VAL_CONTRASENA", "Ingresá una contraseña", "Enter a password");
            A(M, "USUARIOS_VAL_CONTRASENA_POLITICA", "No cumple la política de contraseñas", "Does not meet the password policy");
            A(M, "USUARIOS_MSG_ACTUALIZADO", "Usuario actualizado.", "User updated.");
            A(M, "USUARIOS_MSG_CREADO", "Usuario creado.", "User created.");
            A(M, "USUARIOS_MSG_DESBLOQUEADO", "Usuario desbloqueado.", "User unlocked.");
            A(M, "USUARIOS_MSG_BAJA", "Usuario dado de baja.", "User deactivated.");
            A(M, "USUARIOS_PH_BUSCAR", "Usuario o email", "Username or email");
            A(M, "USUARIOS_LBL_FILTRO_FAMILIA", "Familia asignada", "Assigned family");
        }

        private static void Familias()
        {
            const string M = "FAMILIAS";
            A(M, "FAMILIAS_TIT", "Familias", "Families");
            A(M, "FAMILIAS_SUB", "Agrupan patentes y otras familias", "Group permissions and other families");
            A(M, "FAMILIAS_BTN_NUEVA", "Nueva familia", "New family");
            A(M, "FAMILIAS_BTN_CREAR", "Crear familia", "Create family");
            A(M, "FAMILIAS_COL_FAMILIA", "Familia", "Family");
            A(M, "FAMILIAS_COL_CONTENIDO", "Contenido", "Contents");
            A(M, "FAMILIAS_COL_ORIGEN", "Origen", "Origin");
            A(M, "FAMILIAS_LBL_COMPONENTES", "{0} componentes", "{0} components");
            A(M, "FAMILIAS_LBL_PERMISOS", "{0} permisos", "{0} permissions");
            A(M, "FAMILIAS_LBL_SISTEMA", "Sistema", "System");
            A(M, "FAMILIAS_LBL_PROPIA", "Propia", "Custom");
            A(M, "FAMILIAS_VACIO", "Todavía no hay familias.", "There are no families yet.");
            A(M, "FAMILIAS_TIT_NUEVA", "Nueva familia", "New family");
            A(M, "FAMILIAS_TIT_EDITAR", "Editar: {0}", "Edit: {0}");
            A(M, "FAMILIAS_VAL_NOMBRE", "Ingresá un nombre", "Enter a name");
            A(M, "FAMILIAS_LBL_PATENTES", "Patentes", "Permissions");
            A(M, "FAMILIAS_LBL_SIN_FAMILIAS", "No hay otras familias disponibles.", "There are no other families available.");
            A(M, "FAMILIAS_LBL_PERMISOS_OTORGA", "Permisos que otorga", "Permissions granted");
            A(M, "FAMILIAS_LBL_SIN_PERMISOS", "Todavía no otorga ninguno.", "None granted yet.");
            A(M, "FAMILIAS_MSG_ACTUALIZADA", "Familia actualizada.", "Family updated.");
            A(M, "FAMILIAS_MSG_CREADA", "Familia creada. Editala para asignarle permisos.", "Family created. Edit it to assign permissions.");
            A(M, "FAMILIAS_MSG_BAJA", "Familia dada de baja.", "Family deactivated.");
            A(M, "FAMILIAS_PH_NOMBRE", "Auditor", "Auditor");
            A(M, "FAMILIAS_PH_BUSCAR", "Nombre de familia o código de permiso", "Family name or permission code");
        }

        private static void Bitacora()
        {
            const string M = "BITACORA";
            A(M, "BITACORA_TIT", "Bitácora del sistema", "System audit log");
            A(M, "BITACORA_LBL_FILTROS", "Filtros", "Filters");
            A(M, "BITACORA_LBL_DESDE", "Desde", "From");
            A(M, "BITACORA_LBL_HASTA", "Hasta (exclusivo)", "To (exclusive)");
            A(M, "BITACORA_VAL_RANGO", "Rango de fechas inválido", "Invalid date range");
            A(M, "BITACORA_LBL_SEVERIDAD", "Severidad", "Severity");
            A(M, "BITACORA_LBL_TODAS", "(todas)", "(all)");
            A(M, "BITACORA_LBL_TIPO_EVENTO", "Tipo evento", "Event type");
            A(M, "BITACORA_LBL_TODOS", "(todos)", "(all)");
            A(M, "BITACORA_LBL_MODULO", "Módulo", "Module");
            A(M, "BITACORA_LBL_USUARIO_ID", "Usuario (id)", "User (id)");
            A(M, "BITACORA_VAL_USUARIO_ID", "Id inválido", "Invalid id");
            A(M, "BITACORA_BTN_FILTRAR", "Filtrar", "Filter");
            A(M, "BITACORA_LBL_EVENTOS", "Eventos", "Events");
            A(M, "BITACORA_LBL_TOTAL", "{0} evento(s) - página {1}", "{0} event(s) - page {1}");
            A(M, "BITACORA_COL_TIPO", "Tipo", "Type");
            A(M, "BITACORA_COL_USUARIO", "Usuario", "User");
            A(M, "BITACORA_COL_IP", "IP", "IP");
            A(M, "BITACORA_VACIO", "Sin eventos para los filtros aplicados.", "No events match the applied filters.");
            // Exportacion a PDF (ver BO_Bitacora.ExportarPdfUltimosDias)
            A(M, "BITACORA_LBL_EXPORTAR", "Exportar a PDF", "Export to PDF");
            A(M, "BITACORA_LBL_DIAS", "Últimos días", "Last days");
            A(M, "BITACORA_AYUDA_DIAS", "Descarga todos los eventos de los últimos días indicados, contando hoy (1 = solo hoy, máximo 365).", "Downloads every event from the given number of days, counting today (1 = today only, up to 365).");
            A(M, "BITACORA_BTN_PDF", "Descargar PDF", "Download PDF");
            A(M, "BITACORA_VAL_DIAS", "Ingresá una cantidad de días entre 1 y 365.", "Enter a number of days between 1 and 365.");
            A(M, "BITACORA_PDF_TITULO", "Bitácora del sistema", "System audit log");
            A(M, "BITACORA_PDF_RANGO", "Últimos {0} día(s): del {1} al {2}", "Last {0} day(s): from {1} to {2}");
            A(M, "BITACORA_PDF_TOTAL", "{0} evento(s)", "{0} event(s)");
            A(M, "BITACORA_PDF_GENERADO", "Generado por {0}", "Generated by {0}");
            A(M, "BITACORA_PDF_TRUNCADO", "Se muestran los {0} eventos más recientes. Pedí menos días para ver el resto.", "Showing the {0} most recent events. Request fewer days to see the rest.");
            A(M, "BITACORA_PDF_PIE", "InsurMaster · Bitácora del sistema · Generado el {0}", "InsurMaster · System audit log · Generated on {0}");
            A(M, "BITACORA_PDF_PAGINA", "Página {0} de {1}", "Page {0} of {1}");
        }

        private static void Backup()
        {
            const string M = "BACKUP";
            A(M, "BACKUP_TIT", "Backup y restore", "Backup and restore");
            A(M, "BACKUP_LBL_DIRECTORIO", "Carpeta destino", "Destination folder");
            A(M, "BACKUP_VAL_RUTA", "Ruta requerida", "Path is required");
            A(M, "BACKUP_VAL_RUTA_FORMATO", "Ruta inválida", "Invalid path");
            A(M, "BACKUP_BTN_EJECUTAR", "Ejecutar backup", "Run backup");
            A(M, "BACKUP_CONFIRMAR_BACKUP", "¿Ejecutar un backup ahora?", "Run the backup now?");
            A(M, "BACKUP_LBL_HISTORIAL", "Historial", "History");
            A(M, "BACKUP_BTN_REFRESCAR", "Refrescar", "Refresh");
            A(M, "BACKUP_COL_TIPO", "Tipo", "Type");
            A(M, "BACKUP_COL_TAMANO", "Tamaño", "Size");
            A(M, "BACKUP_COL_ARCHIVO", "Archivo", "File");
            A(M, "BACKUP_COL_USUARIO", "Usuario", "User");
            A(M, "BACKUP_BTN_RESTAURAR", "Restaurar", "Restore");
            A(M, "BACKUP_CONFIRMAR_RESTORE", "Esto reemplaza la base actual con este backup y desconecta a todos los usuarios. Esta acción no se puede deshacer. ¿Continuar?", "This replaces the current database with this backup and disconnects every user. This action cannot be undone. Continue?");
            A(M, "BACKUP_VACIO", "Sin backups.", "No backups.");
            A(M, "BACKUP_MSG_OK", "Backup OK en: {0}", "Backup completed at: {0}");
            A(M, "BACKUP_MSG_ERROR", "Error: {0}", "Error: {0}");
            A(M, "BACKUP_MSG_RESTORE_OK", "Restore OK desde: {0}. Se recomienda cerrar sesión y volver a entrar.", "Restore completed from: {0}. Signing out and back in is recommended.");
            A(M, "BACKUP_MSG_RESTORE_ERROR", "Error en restore: {0}", "Restore error: {0}");
            A(M, "BACKUP_MSG_LISTAR_ERROR", "Error listando backups: {0}", "Error listing backups: {0}");
            A(M, "BACKUP_LBL_ULTIMO", "Último backup: {0} ({1}).", "Last backup: {0} ({1}).");
            A(M, "BACKUP_LBL_SIN_BACKUPS", "Todavía no se hizo ningún backup.", "No backup has been made yet.");
            A(M, "BACKUP_LBL_PROXIMO", "Próximo backup automático: {0} (hay uno como mínimo cada 24 h).", "Next automatic backup: {0} (at least one every 24 h).");
            A(M, "BACKUP_LBL_PROXIMO_YA", "El backup automático se hace en la próxima revisión (dentro de la hora).", "The automatic backup will run at the next check (within the hour).");
            A(M, "BACKUP_HACE_MENOS_MINUTO", "hace menos de un minuto", "less than a minute ago");
            A(M, "BACKUP_HACE_MINUTOS", "hace {0} minuto(s)", "{0} minute(s) ago");
            A(M, "BACKUP_HACE_HORAS", "hace {0} hora(s)", "{0} hour(s) ago");
            A(M, "BACKUP_HACE_DIAS", "hace {0} día(s)", "{0} day(s) ago");
            A(M, "BACKUP_MSG_AUTO_OK", "Backup automático realizado en: {0}. El backup anterior se había hecho {1}.", "Automatic backup completed at: {0}. The previous backup was made {1}.");
            A(M, "BACKUP_MSG_AUTO_PRIMERO", "Backup automático realizado en: {0}. Es el primer backup registrado.", "Automatic backup completed at: {0}. It is the first recorded backup.");
            A(M, "BACKUP_MSG_AUTO_SALTEADO", "No se hizo backup al iniciar sesión: el último es de {0} y se hace como máximo uno cada {1} minutos.", "No backup was made at sign-in: the last one was made {0} and at most one is made every {1} minutes.");
            A(M, "BACKUP_LBL_INTERVALO_LOGIN", "Backup al iniciar sesión: como máximo uno cada", "Sign-in backup: at most one every");
            A(M, "BACKUP_LBL_MINUTOS", "minutos", "minutes");
            A(M, "BACKUP_AYUDA_INTERVALO_LOGIN", "0 = en todos los inicios de sesión. Los backups automáticos rotan sobre 7 archivos, uno por día de la semana (auto_lunes.bak … auto_domingo.bak): cada uno guarda el último backup de ese día. Los backups manuales no se pisan.", "0 = on every sign-in. Automatic backups rotate over 7 files, one per weekday (auto_lunes.bak … auto_domingo.bak): each keeps that day's latest backup. Manual backups are never overwritten.");
            A(M, "BACKUP_BTN_GUARDAR_INTERVALO", "Guardar", "Save");
            A(M, "BACKUP_MSG_INTERVALO_OK", "Intervalo guardado: como máximo un backup de inicio de sesión cada {0} minutos.", "Interval saved: at most one sign-in backup every {0} minutes.");
            A(M, "BACKUP_VAL_INTERVALO", "Ingresá un número de minutos entre 0 y 1440.", "Enter a number of minutes between 0 and 1440.");
            A(M, "BACKUP_MSG_AUTO_OK_USUARIO","Se hizo un backup automático de la base. El anterior se había hecho {0}.", "An automatic database backup was made. The previous one was made {0}.");
            A(M, "BACKUP_MSG_AUTO_PRIMERO_USUARIO", "Se hizo un backup automático de la base (el primero registrado).", "An automatic database backup was made (the first one recorded).");
            A(M, "BACKUP_MSG_AUTO_ERROR_USUARIO", "No se pudo hacer el backup automático de la base. Avisale al webmaster.", "The automatic database backup could not be made. Let the webmaster know.");
            A(M, "BACKUP_MSG_AUTO_ERROR","No se pudo hacer el backup automático: {0}", "The automatic backup could not be completed: {0}");
        }

        private static void Dashboard()
        {
            const string M = "DASHBOARD";
            A(M, "DASHBOARD_TIT", "Dashboard", "Dashboard");
            A(M, "DASHBOARD_LBL_BIENVENIDO", "Bienvenido", "Welcome");
            A(M, "DASHBOARD_LBL_INTEGRIDAD", "Integridad comprometida", "Integrity compromised");
            A(M, "DASHBOARD_COL_DONDE", "Dónde", "Where");
            A(M, "DASHBOARD_COL_QUE_PASO", "Qué pasó", "What happened");
            A(M, "DASHBOARD_LBL_DETALLE", "Detalle técnico", "Technical details");
            A(M, "DASHBOARD_BTN_ACEPTAR", "Aceptar cambios", "Accept changes");
            A(M, "DASHBOARD_CONFIRMAR_ACEPTAR", "¿Aceptar los datos actuales como correctos?", "Accept the current data as correct?");
            A(M, "DASHBOARD_LBL_CLIENTES_DESC", "ABM y consulta de clientes", "Manage and look up customers");
            A(M, "DASHBOARD_LBL_COTIZACIONES_DESC", "Generar cotizaciones (individuales o de flota) y consultar las existentes", "Create quotes (individual or fleet) and review existing ones");
            A(M, "DASHBOARD_BTN_VER_COTIZACIONES", "Ver cotizaciones", "View quotes");
            A(M, "DASHBOARD_GRAF_MES", "Cotizaciones y pólizas emitidas por mes", "Quotes and issued policies per month");
            A(M, "DASHBOARD_GRAF_MES_COT", "Cotizaciones por mes", "Quotes per month");
            A(M, "DASHBOARD_GRAF_MES_POL", "Pólizas emitidas por mes", "Issued policies per month");
            A(M, "DASHBOARD_GRAF_MES_SUB", "Últimos {0} meses", "Last {0} months");
            A(M, "DASHBOARD_GRAF_ZONA", "Clientes por zona", "Customers by zone");
            A(M, "DASHBOARD_GRAF_ZONA_SUB", "Clientes activos", "Active customers");
            A(M, "DASHBOARD_LBL_POLIZAS_EMITIDAS", "Pólizas emitidas", "Issued policies");
            A(M, "DASHBOARD_LBL_SIN_ZONA", "Sin zona", "No zone");
            A(M, "DASHBOARD_VER_DATOS", "Ver datos en tabla", "View data as a table");
            A(M, "DASHBOARD_COL_MES", "Mes", "Month");
            A(M, "DASHBOARD_KPI_CLIENTES","Clientes activos", "Active customers");
            A(M, "DASHBOARD_KPI_COTIZACIONES", "Cotizaciones vigentes", "Open quotes");
            A(M, "DASHBOARD_KPI_POLIZAS", "Pólizas vigentes", "Active policies");
            A(M, "DASHBOARD_KPI_PRIMA", "Prima de pólizas vigentes", "Premium of active policies");
            A(M, "DASHBOARD_KPI_BACKUP", "Último backup", "Last backup");
            A(M, "DASHBOARD_KPI_SOSPECHOSOS", "Actividad sospechosa hoy", "Suspicious activity today");
            A(M, "DASHBOARD_KPI_IPS_BLOQUEADAS", "IP bloqueadas", "Blocked IPs");
            A(M, "DASHBOARD_KPI_USUARIOS_BLOQUEADOS", "Usuarios bloqueados", "Locked users");
            A(M, "DASHBOARD_KPI_INTEGRIDAD", "Integridad de los datos", "Data integrity");
            A(M, "DASHBOARD_KPI_INTEGRIDAD_SANA", "Sana", "Healthy");
            A(M, "DASHBOARD_KPI_INTEGRIDAD_COMPROMETIDA", "Comprometida", "Compromised");
            A(M, "DASHBOARD_LBL_ACCESOS", "Accesos rápidos", "Quick access");
            A(M, "DASHBOARD_LBL_ACTIVIDAD", "Actividad reciente", "Recent activity");
            A(M, "DASHBOARD_BTN_VER_BITACORA", "Ver bitácora completa", "View full audit log");
            A(M, "DASHBOARD_LBL_POLIZAS_DESC", "Emitir, endosar y consultar pólizas", "Issue, endorse and look up policies");
        }

        private static void Error()
        {
            const string M = "ERROR";
            A(M, "ERROR_TIT", "Error - InsurMaster", "Error - InsurMaster");
            A(M, "ERROR_LBL_TITULO", "Ha ocurrido un error", "An error occurred");
            A(M, "ERROR_MSG_DEFAULT", "Por favor, intente nuevamente.", "Please try again.");
            A(M, "ERROR_MSG_CARACTERES", "Alguno de los datos tiene caracteres no permitidos (por ejemplo, < o >). Volvé atrás, corregilo e intentá de nuevo.", "Some of the data contains characters that are not allowed (for example, < or >). Go back, fix it and try again.");
            A(M, "ERROR_MSG_ARCHIVO_GRANDE", "El archivo es demasiado grande: el máximo es 4 MB.", "The file is too large: the maximum is 4 MB.");
            A(M, "ERROR_MSG_DATO_LARGO", "Alguno de los datos es demasiado largo. Acortalo e intentá de nuevo.", "Some of the data is too long. Shorten it and try again.");
            A(M, "ERR_ESCRITURA_INTEGRIDAD", "No se guardó: los datos de la base fueron modificados por fuera del sistema. Avisale al webmaster.", "Not saved: the database was modified outside the system. Tell the webmaster.");
            A(M, "ERROR_MSG_INESPERADO", "Ocurrio un error inesperado. Por favor, intente nuevamente.", "An unexpected error occurred. Please try again.");
            A(M, "ERROR_BTN_INICIO", "Volver al inicio", "Back to home");
            A(M, "NOENCONTRADO_TIT", "Página no encontrada - InsurMaster", "Page not found - InsurMaster");
            A(M, "NOENCONTRADO_LBL_TITULO", "Página no encontrada", "Page not found");
            A(M, "NOENCONTRADO_MSG", "La dirección que ingresaste no existe o fue movida.", "The address you entered does not exist or has been moved.");
        }

        private static void Mantenimiento()
        {
            const string M = "MANTENIMIENTO";
            A(M, "MANTENIMIENTO_TIT", "Sistema en mantenimiento", "System under maintenance");
            A(M, "MANTENIMIENTO_SUB", "El servicio no está disponible en este momento.", "The service is not available right now.");
            A(M, "MANTENIMIENTO_LBL_DETECTADO", "Qué se detectó", "What was detected");
            A(M, "MANTENIMIENTO_COL_DONDE", "Dónde", "Where");
            A(M, "MANTENIMIENTO_COL_QUE_PASO", "Qué pasó", "What happened");
            A(M, "MANTENIMIENTO_LBL_RECALCULAR", "Recalcular dígito verificador", "Recalculate check digits");
            A(M, "MANTENIMIENTO_LBL_RECALCULAR_DESC", "Aceptar los datos actuales como correctos.", "Accept the current data as correct.");
            A(M, "MANTENIMIENTO_BTN_RECALCULAR", "Recalcular", "Recalculate");
            A(M, "MANTENIMIENTO_CONFIRMAR_RECALCULAR", "¿Aceptar los datos actuales como correctos?", "Accept the current data as correct?");
            A(M, "MANTENIMIENTO_LBL_RESTAURAR", "Restaurar desde backup", "Restore from backup");
            A(M, "MANTENIMIENTO_COL_TIPO", "Tipo", "Type");
            A(M, "MANTENIMIENTO_COL_TAMANO", "Tamaño", "Size");
            A(M, "MANTENIMIENTO_COL_ARCHIVO", "Archivo", "File");
            A(M, "MANTENIMIENTO_BTN_RESTAURAR", "Restaurar", "Restore");
            A(M, "MANTENIMIENTO_CONFIRMAR_RESTORE", "Esto reemplaza la base actual con este backup y desconecta a todos los usuarios. Esta acción no se puede deshacer. ¿Continuar?", "This replaces the current database with this backup and disconnects every user. This action cannot be undone. Continue?");
            A(M, "MANTENIMIENTO_VACIO", "Sin backups disponibles.", "No backups available.");
            A(M, "MANTENIMIENTO_BTN_CERRAR_SESION", "Cerrar sesión", "Sign out");
            A(M, "MANTENIMIENTO_MSG_RECALCULO_PENDIENTE", "Se recalculó el baseline pero aún hay inconsistencias.", "The baseline was recalculated but inconsistencies remain.");
            A(M, "MANTENIMIENTO_MSG_RESTORE_PENDIENTE", "Restore ejecutado pero aun hay inconsistencias.", "Restore completed but inconsistencies remain.");
            A(M, "MANTENIMIENTO_MSG_RESTORE_ERROR", "Error en restore: {0}", "Restore error: {0}");
            A(M, "MANTENIMIENTO_MSG_LISTAR_ERROR", "No se pudieron listar los backups: {0}", "Backups could not be listed: {0}");
        }

        private static void Clientes()
        {
            const string M = "CLIENTES";
            A(M, "CLIENTES_TIT", "Clientes", "Customers");
            A(M, "CLIENTES_SUB", "Titulares de pólizas y cotizaciones", "Policy and quote holders");
            A(M, "CLIENTES_BTN_NUEVO", "Nuevo cliente", "New customer");
            A(M, "CLIENTES_BTN_CREAR", "Crear cliente", "Create customer");
            A(M, "CLIENTES_BTN_VEHICULOS", "Vehículos", "Vehicles");
            A(M, "CLIENTES_BTN_RENAPER", "Consultar RENAPER", "Check RENAPER");
            A(M, "CLIENTES_BTN_EXPORTAR", "Exportar XML", "Export XML");
            A(M, "CLIENTES_CONFIRMAR_EXPORTAR_TODOS", "No hay ningún filtro aplicado: vas a exportar todos los clientes. ¿Continuar?", "No filter is applied: you are about to export all customers. Continue?");
            A(M, "CLIENTES_BTN_IMPORTAR", "Importar XML", "Import XML");
            A(M, "CLIENTES_BTN_CONFIRMAR_IMPORTAR", "Importar", "Import");
            A(M, "CLIENTES_TIT_IMPORTAR", "Importar clientes", "Import customers");
            A(M, "CLIENTES_LBL_ARCHIVO_XML", "Archivo XML", "XML file");
            A(M, "CLIENTES_MSG_IMPORTAR_SIN_ARCHIVO", "Seleccioná un archivo XML.", "Select an XML file.");
            A(M, "CLIENTES_MSG_IMPORTADOS", "Se importaron {0} clientes.", "{0} customers imported.");
            A(M, "CLIENTES_COL_DNI", "DNI", "ID number");
            A(M, "CLIENTES_COL_EDAD", "Edad", "Age");
            A(M, "CLIENTES_COL_EMAIL", "Email", "Email");
            A(M, "CLIENTES_COL_ACCIONES", "Acciones", "Actions");
            A(M, "CLIENTES_VACIO", "Sin clientes registrados.", "No customers registered.");
            A(M, "CLIENTES_TIT_NUEVO", "Nuevo cliente", "New customer");
            A(M, "CLIENTES_TIT_EDITAR", "Editar cliente #{0}", "Edit customer #{0}");
            A(M, "CLIENTES_LBL_APELLIDO", "Apellido", "Last name");
            A(M, "CLIENTES_LBL_FECHA_NAC", "Fecha de nacimiento", "Date of birth");
            A(M, "CLIENTES_LBL_TELEFONO", "Teléfono", "Phone");
            A(M, "CLIENTES_LBL_DIRECCION", "Dirección", "Address");
            A(M, "CLIENTES_LBL_ZONA", "Zona", "Zone");
            A(M, "CLIENTES_LBL_SELECCIONE_ZONA", "Seleccione una zona", "Select a zone");
            A(M, "CLIENTES_LBL_SINIESTROS", "Cantidad de siniestros", "Number of claims");
            A(M, "CLIENTES_LBL_ANTECEDENTES", "Antecedentes negativos", "Negative record");
            A(M, "CLIENTES_LBL_APROBACION", "Requiere aprobación especial", "Requires special approval");
            A(M, "CLIENTES_VAL_DNI", "DNI requerido", "ID number is required");
            A(M, "CLIENTES_VAL_DNI_FORMATO", "DNI inválido", "Invalid ID number");
            A(M, "CLIENTES_VAL_NOMBRE", "Nombre requerido", "First name is required");
            A(M, "CLIENTES_VAL_NOMBRE_FORMATO", "Nombre inválido", "Invalid first name");
            A(M, "CLIENTES_VAL_APELLIDO", "Apellido requerido", "Last name is required");
            A(M, "CLIENTES_VAL_APELLIDO_FORMATO", "Apellido inválido", "Invalid last name");
            A(M, "CLIENTES_VAL_FECHA_NAC", "Fecha requerida", "Date is required");
            A(M, "CLIENTES_VAL_EDAD", "Edad entre 18 y 120 años", "Age must be between 18 and 120");
            A(M, "CLIENTES_VAL_EMAIL_FORMATO", "Email inválido", "Invalid email");
            A(M, "CLIENTES_VAL_TELEFONO_FORMATO", "Teléfono inválido", "Invalid phone number");
            A(M, "CLIENTES_MSG_GUARDADO", "Cliente guardado.", "Customer saved.");
            A(M, "CLIENTES_MSG_BAJA", "Cliente dado de baja.", "Customer deactivated.");
            A(M, "CLIENTES_MSG_RENAPER_SIN_DNI", "Ingresá el DNI para consultar.", "Enter the ID number to check.");
            A(M, "CLIENTES_MSG_RENAPER_NO_ENCONTRADO", "El DNI no figura en el padrón.", "The ID number is not in the registry.");
            A(M, "CLIENTES_MSG_RENAPER_FALLECIDO", "El titular figura como fallecido.", "The holder is registered as deceased.");
            A(M, "CLIENTES_MSG_RENAPER_VERIFICADO", "Identidad verificada.", "Identity verified.");
            A(M, "CLIENTES_MSG_RENAPER_NO_DISPONIBLE", "El servicio de consulta no está disponible.", "The lookup service is not available.");
            A(M, "CLIENTES_MSG_RENAPER_CONSULTANDO", "Consultando…", "Checking…");
            A(M, "CLIENTES_MSG_SIN_VALIDAR_NO_ENCONTRADO", "Queda sin validar porque el DNI no figura en el padrón: no se le va a poder cotizar.", "It is not validated because the ID is not in the registry: quoting is not allowed.");
            A(M, "CLIENTES_MSG_SIN_VALIDAR_FALLECIDO", "Queda sin validar porque el titular figura como fallecido: no se le va a poder cotizar.", "It is not validated because the holder is recorded as deceased: quoting is not allowed.");
            A(M, "CLIENTES_MSG_SIN_VALIDAR_SIN_SERVICIO", "Queda sin validar porque el servicio de identidad no respondió. Editalo y guardalo de nuevo para reintentar.", "It is not validated because the identity service did not respond. Edit and save it again to retry.");
            A(M, "CLIENTES_PH_BUSCAR", "Apellido, nombre, DNI o email", "Last name, first name, ID or email");
            A(M, "CLIENTES_LBL_FILTRO_VALIDADO", "Validado RENAPER", "RENAPER validated");
        }

        private static void Vehiculos()
        {
            const string M = "VEHICULOS";
            A(M, "VEHICULOS_TIT", "Vehículos", "Vehicles");
            A(M, "VEHICULOS_SUB", "Unidades aseguradas por cliente", "Insured units per customer");
            A(M, "VEHICULOS_BTN_NUEVO", "Nuevo vehículo", "New vehicle");
            A(M, "VEHICULOS_BTN_CREAR", "Crear vehículo", "Create vehicle");
            A(M, "VEHICULOS_COL_PATENTE", "Patente", "License plate");
            A(M, "VEHICULOS_COL_TIPO", "Tipo", "Type");
            A(M, "VEHICULOS_COL_VALOR", "Valor aseg.", "Insured value");
            A(M, "VEHICULOS_COL_ACCIONES", "Acciones", "Actions");
            A(M, "VEHICULOS_VACIO", "Sin vehículos para este cliente.", "No vehicles for this customer.");
            A(M, "VEHICULOS_TIT_NUEVO", "Nuevo vehículo", "New vehicle");
            A(M, "VEHICULOS_TIT_EDITAR", "Editar vehículo #{0}", "Edit vehicle #{0}");
            A(M, "VEHICULOS_LBL_MARCA", "Marca", "Make");
            A(M, "VEHICULOS_LBL_MODELO", "Modelo", "Model");
            A(M, "VEHICULOS_LBL_ANIO", "Año de fabricación", "Year of manufacture");
            A(M, "VEHICULOS_LBL_MOTOR", "Número de motor", "Engine number");
            A(M, "VEHICULOS_LBL_CHASIS", "Número de chasis", "Chassis number");
            A(M, "VEHICULOS_LBL_SELECCIONE", "Seleccioná…", "Select…");
            A(M, "VEHICULOS_LBL_VALOR_MERCADO", "Valor de mercado", "Market value");
            A(M, "VEHICULOS_VAL_PATENTE", "Patente requerida", "License plate is required");
            A(M, "VEHICULOS_VAL_PATENTE_FORMATO", "Patente inválida", "Invalid license plate");
            A(M, "VEHICULOS_VAL_MARCA", "Marca requerida", "Make is required");
            A(M, "VEHICULOS_VAL_MARCA_FORMATO", "Marca inválida", "Invalid make");
            A(M, "VEHICULOS_VAL_MODELO", "Modelo requerido", "Model is required");
            A(M, "VEHICULOS_VAL_MODELO_FORMATO", "Modelo inválido", "Invalid model");
            A(M, "VEHICULOS_VAL_ANIO", "Año requerido", "Year is required");
            A(M, "VEHICULOS_VAL_ANIO_RANGO", "Año fuera de rango (1950 al próximo)", "Year out of range (1950 to next year)");
            A(M, "VEHICULOS_VAL_MOTOR_FORMATO", "Motor inválido", "Invalid engine number");
            A(M, "VEHICULOS_VAL_CHASIS_FORMATO", "Chasis inválido", "Invalid chassis number");
            A(M, "VEHICULOS_VAL_VALOR", "Valor de mercado requerido", "Market value is required");
            A(M, "VEHICULOS_VAL_VALOR_NUMERO", "Debe ser un número válido", "Must be a valid number");
            A(M, "VEHICULOS_VAL_VALOR_MAYOR", "Debe ser mayor a 0", "Must be greater than 0");
            A(M, "VEHICULOS_MSG_GUARDADO", "Vehículo guardado.", "Vehicle saved.");
            A(M, "VEHICULOS_MSG_BAJA", "Vehículo dado de baja.", "Vehicle deactivated.");
            A(M, "VEHICULOS_PH_BUSCAR", "Patente, marca, modelo, motor o chasis", "Plate, make, model, engine or chassis");
        }

        private static void Cotizaciones()
        {
            const string M = "COTIZACIONES";
            A(M, "COTIZACIONES_TIT", "Cotizaciones", "Quotes");
            A(M, "COTIZACIONES_BTN_NUEVA", "Nueva cotización", "New quote");
            A(M, "COTIZACIONES_COL_NUMERO", "Número", "Number");
            A(M, "COTIZACIONES_COL_CLIENTE", "Cliente", "Customer");
            A(M, "COTIZACIONES_COL_PRODUCTO", "Producto", "Product");
            A(M, "COTIZACIONES_COL_VIGENTE", "Vigente hasta", "Valid until");
            A(M, "COTIZACIONES_COL_PRIMA", "Prima", "Premium");
            A(M, "COTIZACIONES_BTN_EMITIR", "Emitir", "Issue");
            A(M, "COTIZACIONES_VACIO", "Sin cotizaciones.", "No quotes.");
            A(M, "COTIZACIONES_EST_ACTIVA", "Activa", "Active");
            A(M, "COTIZACIONES_EST_CONVERTIDA", "Convertida", "Converted");
            A(M, "COTIZACIONES_EST_VENCIDA", "Vencida", "Expired");
            A(M, "COTIZACIONES_EST_CANCELADA", "Cancelada", "Cancelled");
            A(M, "COTIZACIONES_PH_BUSCAR", "Número, cliente o producto", "Number, customer or product");
        }

        private static void Polizas()
        {
            const string M = "POLIZAS";
            A(M, "POLIZAS_TIT", "Pólizas", "Policies");
            A(M, "POLIZAS_TIT_EMITIR", "Emitir póliza", "Issue policy");
            A(M, "POLIZAS_LBL_COTIZACION", "Cotización", "Quote");
            A(M, "POLIZAS_LBL_FORMA_PAGO", "Forma de pago", "Payment method");
            A(M, "POLIZAS_VAL_FORMA_PAGO", "Seleccioná una forma de pago", "Select a payment method");
            A(M, "POLIZAS_LBL_LISTADO", "Listado", "List");
            A(M, "POLIZAS_COL_NUMERO", "Número", "Number");
            A(M, "POLIZAS_COL_CLIENTE", "Cliente", "Customer");
            A(M, "POLIZAS_COL_PRODUCTO", "Producto", "Product");
            A(M, "POLIZAS_COL_PRIMA", "Prima", "Premium");
            A(M, "POLIZAS_COL_INICIO", "Inicio", "Start");
            A(M, "POLIZAS_COL_FIN", "Fin", "End");
            A(M, "POLIZAS_COL_ACCIONES", "Acciones", "Actions");
            A(M, "POLIZAS_BTN_DETALLE", "Detalle", "Details");
            A(M, "POLIZAS_VACIO", "Sin pólizas emitidas.", "No policies issued.");
            A(M, "POLIZAS_MSG_COT_NO_ENCONTRADA", "Cotización no encontrada", "Quote not found");
            A(M, "POLIZAS_MSG_EMITIDA", "Póliza {0} emitida.", "Policy {0} issued.");
            A(M, "POLIZAS_PH_BUSCAR", "Número, cliente o producto", "Number, customer or product");
            A(M, "POLIZAS_LBL_FILTRO_VIGENTE_AL", "Vigente al", "In force on");
        }

        private static void PolizaDetalle()
        {
            const string M = "POLIZADETALLE";
            A(M, "POLIZADETALLE_TIT", "Detalle de póliza", "Policy details");
            A(M, "POLIZADETALLE_LBL_POLIZA", "Póliza", "Policy");
            A(M, "POLIZADETALLE_LBL_INFORMACION", "Información", "Information");
            A(M, "POLIZADETALLE_COL_COBERTURA", "Cobertura", "Coverage");
            A(M, "POLIZADETALLE_COL_VIGENCIA", "Vigencia", "Term");
            A(M, "POLIZADETALLE_COL_VEHICULO", "Vehículo", "Vehicle");
            A(M, "POLIZADETALLE_LBL_VEH_ACTIVO", "Activo", "ACTIVE");
            A(M, "POLIZADETALLE_LBL_VEH_BAJA", "Baja {0}", "REMOVED {0}");
            A(M, "POLIZADETALLE_BTN_BAJA_VEH", "Dar de baja", "Remove");
            A(M, "POLIZADETALLE_CONFIRMAR_BAJA_VEH", "¿Dar de baja este vehículo de la flota?", "Remove this vehicle from the fleet?");
            A(M, "POLIZADETALLE_LBL_DOCUMENTO", "Documento", "Document");
            A(M, "POLIZADETALLE_BTN_PDF", "Descargar PDF", "Download PDF");
            A(M, "POLIZADETALLE_END_SUSPENDER", "Suspender / Reactivar", "Suspend / Reactivate");
            A(M, "POLIZADETALLE_LBL_MOTIVO_SUSP", "Motivo (suspensión)", "Reason (suspension)");
            A(M, "POLIZADETALLE_VAL_MOTIVO", "Indicá el motivo", "Enter the reason");
            A(M, "POLIZADETALLE_BTN_SUSPENDER", "Suspender", "Suspend");
            A(M, "POLIZADETALLE_BTN_REACTIVAR", "Reactivar", "Reactivate");
            A(M, "POLIZADETALLE_BTN_CAMBIAR_COB", "Cambiar cobertura", "Change coverage");
            A(M, "POLIZADETALLE_VAL_COBERTURA", "Seleccioná una cobertura", "Select a coverage");
            A(M, "POLIZADETALLE_LBL_NUEVA_COBERTURA", "Nueva cobertura", "New coverage");
            A(M, "POLIZADETALLE_LBL_VEHICULO_ALTA", "Vehículo a agregar", "Vehicle to add");
            A(M, "POLIZADETALLE_BTN_RENOVAR", "Renovar", "Renew");
            A(M, "POLIZADETALLE_LBL_MESES", "Meses adicionales", "Additional months");
            A(M, "POLIZADETALLE_VAL_MESES", "Ingresá los meses", "Enter the months");
            A(M, "POLIZADETALLE_VAL_MESES_RANGO", "Entre 1 y 24 meses", "Between 1 and 24 months");
            A(M, "POLIZADETALLE_LBL_PRIMA_ANUAL", "Prima anual", "Annual premium");
            A(M, "POLIZADETALLE_LBL_TOTAL_PERIODO", "Total del período ({0} meses)", "Total for the term ({0} months)");
            A(M, "POLIZADETALLE_LBL_PRIMA_AUTO", "La prima del vehículo la calcula el sistema con el producto, la cobertura y los factores de la póliza.", "The vehicle premium is calculated by the system using the policy's product, coverage and factors.");
            A(M, "POLIZADETALLE_END_ALTA_VEH", "Alta de vehículo en flota", "Add vehicle to fleet");
            A(M, "POLIZADETALLE_VAL_VEHICULO", "Seleccioná un vehículo", "Select a vehicle");
            A(M, "POLIZADETALLE_BTN_AGREGAR_VEH", "Agregar vehículo", "Add vehicle");
            A(M, "POLIZADETALLE_BTN_CANCELAR_POL", "Cancelar póliza", "Cancel policy");
            A(M, "POLIZADETALLE_LBL_MOTIVO_CANC", "Motivo (obligatorio)", "Reason (required)");
            A(M, "POLIZADETALLE_CONFIRMAR_CANCELAR", "¿Confirmás cancelar definitivamente esta póliza?", "Permanently cancel this policy?");
            A(M, "POLIZADETALLE_LBL_VERSIONES", "Historial de versiones", "Version history");
            A(M, "POLIZADETALLE_COL_REV", "Rev", "Rev");
            A(M, "POLIZADETALLE_COL_ENDOSO", "Endoso", "Endorsement");
            A(M, "POLIZADETALLE_COL_AJUSTE", "Ajuste", "Adjustment");
            A(M, "POLIZADETALLE_COL_MOTIVO", "Motivo", "Reason");
            A(M, "POLIZADETALLE_VERSIONES_VACIO", "Sin versiones.", "No versions.");
            A(M, "POLIZADETALLE_LBL_ENDOSOS", "Historial de endosos", "Endorsement history");
            A(M, "POLIZADETALLE_COL_ANTES", "Antes", "Before");
            A(M, "POLIZADETALLE_COL_DESPUES", "Después", "After");
            A(M, "POLIZADETALLE_COL_REVERTIDO", "Revertido", "Reverted");
            A(M, "POLIZADETALLE_ENDOSOS_VACIO", "Sin endosos registrados.", "No endorsements recorded.");
            A(M, "POLIZADETALLE_MSG_VEH_BAJA", "Vehículo dado de baja en la póliza.", "Vehicle removed from the policy.");
            A(M, "POLIZADETALLE_MSG_SUSPENDIDA", "Póliza suspendida.", "Policy suspended.");
            A(M, "POLIZADETALLE_MSG_REACTIVADA", "Póliza reactivada.", "Policy reactivated.");
            A(M, "POLIZADETALLE_MSG_CANCELADA", "Póliza cancelada.", "Policy cancelled.");
            A(M, "POLIZADETALLE_MSG_RENOVADA", "Póliza renovada por {0} meses.", "Policy renewed for {0} months.");
            A(M, "POLIZADETALLE_MSG_COB_CAMBIADA", "Cobertura cambiada y prima recalculada.", "Coverage changed and premium recalculated.");
            A(M, "POLIZADETALLE_MSG_VEH_AGREGADO", "Vehículo agregado a la póliza.", "Vehicle added to the policy.");
            A(M, "POLIZADETALLE_MOTIVO_BAJA_VEH", "Baja por endoso", "Removed by endorsement");
            A(M, "POLIZADETALLE_MSG_SIN_PERMISO", "No tiene permiso para realizar endosos.", "You do not have permission to make endorsements.");
        }

        private static void Cotizar()
        {
            const string M = "COTIZAR";
            A(M, "COTIZAR_LBL_DATOS", "Datos", "Details");
            A(M, "COTIZAR_LBL_SELECCIONE", "-- Seleccione --", "-- Select --");
            A(M, "COTIZAR_VAL_CLIENTE", "Seleccione un cliente", "Select a customer");
            A(M, "COTIZAR_VAL_PRODUCTO", "Seleccione un producto", "Select a product");
            A(M, "COTIZAR_LBL_COBERTURA", "Tipo de cobertura", "Coverage type");
            A(M, "COTIZAR_VAL_COBERTURA", "Seleccione una cobertura", "Select a coverage");
            A(M, "COTIZAR_LBL_VIGENCIA", "Vigencia (meses)", "Term (months)");
            A(M, "COTIZAR_LBL_MESES", "{0} meses", "{0} months");
            A(M, "COTIZAR_LBL_VEHICULOS", "Vehículos a asegurar (flota)", "Vehicles to insure (fleet)");
            A(M, "COTIZAR_LBL_SIN_VEHICULOS", "Este cliente no tiene vehículos cargados.", "This customer has no vehicles registered.");
            A(M, "COTIZAR_MSG_CARGANDO_VEHICULOS", "Cargando…", "Loading…");
            A(M, "COTIZAR_BTN_VER_VEHICULOS", "Ver vehículos del cliente", "Show customer vehicles");
            A(M, "COTIZAR_MSG_VEHICULOS_CARGADOS", "Vehículos del cliente: {0}.", "Customer vehicles: {0}.");
            A(M, "COTIZAR_BTN_CARGAR_VEHICULOS", "Cargar vehículos", "Add vehicles");
            A(M, "COTIZAR_VAL_VEHICULOS", "Seleccione al menos un vehículo", "Select at least one vehicle");
            A(M, "COTIZAR_LBL_DESCUENTOS", "Descuentos a aplicar (opcional)", "Discounts to apply (optional)");
            A(M, "COTIZAR_LBL_ESCALONADO", "escalonado {0}%/{1}%", "tiered {0}%/{1}%");
            A(M, "COTIZAR_BTN_CALCULAR", "Calcular cotización", "Calculate quote");
            A(M, "COTIZAR_LBL_DETALLE_VEH", "Detalle por vehículo", "Breakdown by vehicle");
            A(M, "COTIZAR_COL_F_ANTIG", "F.Antig", "Age f.");
            A(M, "COTIZAR_COL_F_TIPO", "F.Tipo", "Type f.");
            A(M, "COTIZAR_COL_F_ZONA", "F.Zona", "Zone f.");
            A(M, "COTIZAR_LBL_FACTOR_CLIENTE", "Factor cliente", "Customer factor");
            A(M, "COTIZAR_LBL_ANTECEDENTES", "Antecedentes", "Record");
            A(M, "COTIZAR_LBL_HISTORIAL", "Historial", "History");
            A(M, "COTIZAR_LBL_TOTAL", "Total", "Total");
            A(M, "COTIZAR_LBL_DESC_APLICADOS", "Descuentos aplicados", "Applied discounts");
            A(M, "COTIZAR_COL_MONTO", "Monto", "Amount");
            A(M, "COTIZAR_DESC_VACIO", "Sin descuentos aplicados.", "No discounts applied.");
            A(M, "COTIZAR_LBL_PRIMA_BASE", "Prima base", "Base premium");
            A(M, "COTIZAR_LBL_TOTAL_DESC", "Total descuentos", "Total discounts");
            A(M, "COTIZAR_LBL_PRIMA_FINAL", "Prima final (anual)", "Final premium (annual)");
            A(M, "COTIZAR_LBL_TOTAL_PERIODO", "Total por {0} meses de vigencia: {1}", "Total for a {0}-month term: {1}");
            A(M, "COTIZAR_BTN_EMITIR", "Emitir póliza desde esta cotización", "Issue policy from this quote");
        }

        // Mensajes de negocio que la BO lanza (ExcepcionNegocio y afines) y que
        // las pantallas muestran tal cual. Se traducen al lanzarlos (Textos.T).
        // El espanol es el texto que tenian antes de traducirse.
        private static void ErroresNegocio()
        {
            const string M = "ERRORES";
            // Clientes
            A(M, "ERR_CLIENTE_DNI_DUPLICADO", "DNI ya registrado", "ID number already registered");
            A(M, "ERR_CLIENTE_DNI_REQUERIDO", "DNI requerido", "ID number is required");
            A(M, "ERR_CLIENTE_NOMBRE_REQUERIDO", "Nombre requerido", "First name is required");
            A(M, "ERR_CLIENTE_APELLIDO_REQUERIDO", "Apellido requerido", "Last name is required");
            A(M, "ERR_CLIENTE_XML_INVALIDO", "El archivo no es un XML de clientes válido", "The file is not a valid customer XML");
            A(M, "ERR_CLIENTE_XML_VACIO", "El archivo no contiene clientes", "The file contains no customers");
            A(M, "ERR_CLIENTE_XML_NINGUNO", "No se importo ningún cliente. {0}", "No customers were imported. {0}");
            A(M, "ERR_CLIENTE_XML_FILA", "Cliente {0}: {1}", "Customer {0}: {1}");
            A(M, "ERR_CLIENTE_XML_DNI_REPETIDO", "DNI {0} repetido en el archivo", "ID number {0} appears more than once in the file");
            A(M, "ERR_CLIENTE_XML_DNI_REGISTRADO", "DNI {0} ya registrado en un cliente activo", "ID number {0} is already registered to an active customer");
            A(M, "ERR_CLIENTE_XML_FALTA_CAMPO", "falta el campo {0}", "field {0} is missing");
            A(M, "ERR_CLIENTE_XML_CAMPO_VACIO", "{0} vacío", "{0} is empty");
            A(M, "ERR_CLIENTE_XML_BOOLEANO", "{0} debe ser true o false", "{0} must be true or false");
            A(M, "ERR_CLIENTE_XML_DNI", "Dni inválido", "invalid ID number");
            A(M, "ERR_CLIENTE_XML_NOMBRE", "Nombre inválido", "invalid first name");
            A(M, "ERR_CLIENTE_XML_APELLIDO", "Apellido inválido", "invalid last name");
            A(M, "ERR_CLIENTE_XML_EMAIL", "Email inválido", "invalid email");
            A(M, "ERR_CLIENTE_XML_TELEFONO", "Teléfono inválido", "invalid phone number");
            A(M, "ERR_CLIENTE_XML_ZONA", "zona {0} inexistente", "zone {0} does not exist");
            A(M, "ERR_CLIENTE_XML_FECHA", "FechaNacimiento debe tener formato {0}", "FechaNacimiento must use the {0} format");
            A(M, "ERR_CLIENTE_XML_EDAD", "edad fuera de rango (18 a 120)", "age out of range (18 to 120)");

            // Vehiculos
            A(M, "ERR_CATALOGO_DUPLICADO", "Ya existe un registro con ese nombre o código: {0}.", "A record with that name or code already exists: {0}.");
            A(M, "ERR_VEHICULO_TIPO_ASEGURADO", "No se puede cambiar el tipo entre moto y auto: el vehículo está asegurado en la póliza {0}.", "The type cannot be changed between motorcycle and car: the vehicle is insured under policy {0}.");
            A(M, "ERR_VEHICULO_PATENTE_DUPLICADA", "Patente ya registrada", "License plate already registered");
            A(M, "ERR_VEHICULO_PATENTE", "Patente requerida", "License plate is required");
            A(M, "ERR_VEHICULO_MARCA", "Marca requerida", "Make is required");
            A(M, "ERR_VEHICULO_MODELO", "Modelo requerido", "Model is required");
            A(M, "ERR_VEHICULO_ANIO", "Año de fabricación inválido", "Invalid year of manufacture");
            A(M, "ERR_VEHICULO_CLIENTE", "Cliente requerido", "Customer is required");
            A(M, "ERR_VEHICULO_VALOR", "Valor de mercado requerido y mayor a 0", "Market value is required and must be greater than 0");
            A(M, "ERR_VEHICULO_SIN_PATENTE", "Vehículo sin patente", "Vehicle without a license plate");
            A(M, "ERR_VEHICULO_SIN_CLIENTE", "Vehículo sin cliente", "Vehicle without a customer");
            A(M, "ERR_VEHICULO_YA_ASEGURADO", "El vehículo ya está asegurado en la póliza {0}.", "The vehicle is already insured under policy {0}.");

            // Catalogos
            A(M, "ERR_COBERTURA_NOMBRE", "Nombre requerido", "Name is required");
            A(M, "ERR_COBERTURA_PRIMA", "Prima base inválida", "Invalid base premium");
            A(M, "ERR_COBERTURA_PORCENTAJE", "Porcentaje de prima debe estar entre 0 y 200", "The premium percentage must be between 0 and 200");
            A(M, "ERR_PRODUCTO_NOMBRE", "Nombre requerido", "Name is required");
            A(M, "ERR_PRODUCTO_TIPO", "Tipo de seguro requerido", "Insurance type is required");
            A(M, "ERR_PRODUCTO_PRIMA", "Prima base debe ser mayor a 0", "The base premium must be greater than 0");
            A(M, "ERR_PRODUCTO_EDADES", "Rangos de edad invalidos", "Invalid age range");
            A(M, "ERR_PRODUCTO_ANIO", "Año mínimo del vehículo inválido", "Invalid minimum vehicle year");
            A(M, "ERR_FACTOR_CLAVE", "Clave requerida", "Key is required");
            A(M, "ERR_FACTOR_MULTIPLICADOR", "Multiplicador debe ser mayor a 0", "The multiplier must be greater than 0");
            A(M, "ERR_DESCUENTO_CODIGO", "Código requerido", "Code is required");
            A(M, "ERR_DESCUENTO_NOMBRE", "Nombre requerido", "Name is required");
            A(M, "ERR_DESCUENTO_VALOR", "Valor inválido", "Invalid value");
            A(M, "ERR_DESCUENTO_PORCENTAJE", "Porcentaje no puede superar 100%", "The percentage cannot exceed 100%");

            // Cotizaciones
            A(M, "ERR_COTIZACION_SIN_VEHICULOS", "Debe seleccionar al menos un vehículo.", "Select at least one vehicle.");
            A(M, "ERR_COTIZACION_MAX_VEHICULOS", "Máximo 20 vehículos por cotización.", "A quote can include up to 20 vehicles.");
            A(M, "ERR_COTIZACION_VIGENCIA", "Vigencia debe estar entre 1 y 24 meses.", "The term must be between 1 and 24 months.");
            A(M, "ERR_COTIZACION_CLIENTE", "Cliente no encontrado o inactivo.", "Customer not found or inactive.");
            A(M, "ERR_COTIZACION_CLIENTE_NO_VALIDADO", "Cliente no validado.", "The customer has not been validated.");
            A(M, "ERR_COTIZACION_PRODUCTO", "Producto no encontrado o inactivo.", "Product not found or inactive.");
            A(M, "ERR_COTIZACION_EDAD", "Edad del cliente ({0}) fuera del rango del producto [{1}-{2}].", "Customer age ({0}) is outside the product range [{1}-{2}].");
            A(M, "ERR_COTIZACION_COBERTURA", "Tipo de cobertura no encontrado o inactivo.", "Coverage type not found or inactive.");
            A(M, "ERR_COTIZACION_VEHICULO", "Vehículo #{0} no encontrado o inactivo.", "Vehicle #{0} not found or inactive.");
            A(M, "ERR_COTIZACION_VEHICULO_AJENO", "Vehículo {0} no pertenece al cliente.", "Vehicle {0} does not belong to the customer.");
            A(M, "ERR_COTIZACION_VEHICULO_ANIO", "Vehículo {0} ({1}) anterior al año mínimo del producto ({2}).", "Vehicle {0} ({1}) is older than the product's minimum year ({2}).");
            A(M, "ERR_COTIZACION_VEHICULO_ASEGURADO", "El vehículo {0} ya está asegurado en la póliza {1}.", "Vehicle {0} is already insured under policy {1}.");

            // Polizas y endosos
            A(M, "ERR_POLIZA_COTIZACION_NO_EXISTE", "Cotización no existe", "The quote does not exist");
            A(M, "ERR_POLIZA_COTIZACION_INACTIVA", "La cotización no está activa.", "The quote is not active");
            A(M, "ERR_POLIZA_COTIZACION_VENCIDA", "Cotización vencida", "The quote has expired");
            A(M, "ERR_POLIZA_NO_EXISTE", "Póliza no existe", "The policy does not exist");
            A(M, "ERR_ENDOSO_INVOKER", "Invoker requerido para deshacer.", "An invoker is required to undo.");
            A(M, "ERR_ENDOSO_ACTIVAR_CANCELADA", "No se puede activar una póliza cancelada o anulada.", "A cancelled or voided policy cannot be activated.");
            A(M, "ERR_ENDOSO_POLIZA_CANCELADA", "No se puede modificar una póliza cancelada.", "A cancelled policy cannot be modified.");
            A(M, "ERR_ENDOSO_POLIZA_CANCELADA_ANULADA", "No se puede modificar una póliza cancelada o anulada.", "A cancelled or voided policy cannot be modified.");
            A(M, "ERR_ENDOSO_VEHICULO", "Vehículo no encontrado o inactivo.", "Vehicle not found or inactive.");
            A(M, "ERR_ENDOSO_VEHICULO_AJENO", "El vehículo no pertenece al cliente de la póliza.", "The vehicle does not belong to the policyholder.");
            A(M, "ERR_ENDOSO_VEHICULO_EN_FLOTA", "El vehículo ya está en la flota de la póliza.", "The vehicle is already in the policy fleet.");
            A(M, "ERR_ENDOSO_VEHICULO_NO_EN_POLIZA", "El vehículo no está en esta póliza.", "The vehicle was not found in this policy.");
            A(M, "ERR_ENDOSO_VEHICULO_YA_BAJA", "El vehículo ya está dado de baja.", "The vehicle has already been removed.");
            A(M, "ERR_ENDOSO_UNICO_VEHICULO", "No se puede dar de baja el único vehículo activo de la póliza. Si corresponde, cancelá la póliza.", "The only active vehicle on the policy cannot be removed. Cancel the policy instead if appropriate.");
            A(M, "ERR_ENDOSO_COBERTURA_INVALIDA", "Cobertura inválida.", "Invalid coverage.");
            A(M, "ERR_ENDOSO_MISMA_COBERTURA", "La nueva cobertura es la misma que la actual.", "The new coverage is the same as the current one.");
            A(M, "ERR_ENDOSO_COBERTURA_NO_ENCONTRADA", "Cobertura no encontrada.", "Coverage not found.");
            A(M, "ERR_ENDOSO_CANCELAR_MOTIVO", "La cancelación requiere un motivo.", "A reason is required to cancel.");
            A(M, "ERR_ENDOSO_YA_CANCELADA", "La póliza ya está cancelada.", "The policy is already cancelled.");
            A(M, "ERR_ENDOSO_RENOVAR_MESES", "Meses de renovación fuera de rango (1-24).", "Renewal months out of range (1-24).");
            A(M, "ERR_ENDOSO_RENOVAR_TOPE", "La póliza no puede quedar con más de {0} meses de cobertura por delante (hoy vence el {1}).", "The policy cannot have more than {0} months of coverage ahead (it currently ends on {1}).");
            A(M, "ERR_ENDOSO_ACTIVAR_NO_SUSPENDIDA", "Solo se puede reactivar una póliza suspendida.", "Only a suspended policy can be reactivated.");
            A(M, "ERR_ENDOSO_POLIZA_SUSPENDIDA", "La póliza está suspendida: reactivala antes de hacer este endoso.", "The policy is suspended: reactivate it before this endorsement.");
            A(M, "ERR_ENDOSO_POLIZA_VENCIDA", "La póliza venció el {0}: solo se puede renovar o cancelar.", "The policy expired on {0}: it can only be renewed or cancelled.");
            A(M, "ERR_COTIZACION_REQUIERE_APROBACION", "Este cliente requiere aprobación especial: la cotización la tiene que hacer un supervisor.", "This customer requires special approval: the quote must be made by a supervisor.");
            A(M, "ERR_COTIZACION_DESCUENTO_APROBACION", "El descuento \"{0}\" requiere aprobación: solo lo puede aplicar un supervisor.", "The discount \"{0}\" requires approval: only a supervisor can apply it.");
            A(M, "ERR_COTIZACION_PRODUCTO_SOLO_MOTO", "El vehículo {0} no es una moto y el producto {1} solo cubre motos.", "Vehicle {0} is not a motorcycle and product {1} only covers motorcycles.");
            A(M, "ERR_COTIZACION_PRODUCTO_SIN_MOTO", "El vehículo {0} es una moto y el producto {1} no cubre motos.", "Vehicle {0} is a motorcycle and product {1} does not cover motorcycles.");
            A(M, "ERR_CLIENTE_BAJA_CON_POLIZA", "No se puede dar de baja: el cliente tiene la póliza {0} en curso. Cancelala primero.", "Cannot remove: the customer has policy {0} in force. Cancel it first.");
            A(M, "ERR_POLIZA_MODIFICADA", "La póliza cambió desde que abriste la pantalla: la modificó otro usuario o el pedido se envió dos veces. La operación no se aplicó; revisá los datos actuales.", "The policy changed since you opened this page: another user modified it or the request was sent twice. The operation was not applied; check the current data.");
            A(M, "ERR_REGISTRO_MODIFICADO", "Otro usuario modificó este registro mientras lo editabas. Cerrá el formulario, volvé a abrirlo y repetí los cambios.", "Another user changed this record while you were editing it. Close the form, open it again and redo your changes.");
            A(M, "ERR_CLIENTE_INACTIVO", "El cliente está dado de baja. Recargá la lista.", "The customer has been removed. Reload the list.");
            A(M, "ERR_CLIENTE_RIESGO_SIN_PERMISO", "Solo un supervisor o administrador puede quitar la aprobación especial o los antecedentes negativos de un cliente.", "Only a supervisor or administrator can remove a customer's special approval or negative history flags.");
            A(M, "ERR_PRODUCTO_BAJA_CON_POLIZA", "No se puede dar de baja: la póliza {0} en curso usa este producto.", "Cannot remove: policy {0} in force uses this product.");
            A(M, "ERR_COBERTURA_BAJA_CON_POLIZA", "No se puede dar de baja: la póliza {0} en curso usa esta cobertura.", "Cannot remove: policy {0} in force uses this coverage.");
            A(M, "ERR_VEHICULO_BAJA_ASEGURADO", "No se puede dar de baja: el vehículo {0} está asegurado en la póliza {1}. Sacalo de la póliza o cancelala primero.", "Cannot remove: vehicle {0} is insured under policy {1}. Remove it from the policy or cancel the policy first.");
            A(M, "ERR_VEHICULO_PATENTE_FORMATO", "Patente inválida. Formatos: AB123CD o ABC123 (autos), A123BCD o 123ABC (motos).", "Invalid plate. Formats: AB123CD or ABC123 (cars), A123BCD or 123ABC (motorcycles).");
            A(M, "ERR_USUARIO_CONTRASENA_ACTUAL", "La contraseña actual no es correcta.", "The current password is not correct.");
            A(M, "ERR_USUARIO_SALTEAR_CAMBIO", "El cambio de contraseña no se puede saltear: solo los usuarios de demo, en la versión de desarrollo.", "The password change cannot be skipped: only demo users can, in the development build.");
            A(M, "ERR_USUARIO_CONTRASENA_IGUAL", "La contraseña nueva tiene que ser distinta de la actual.", "The new password must be different from the current one.");
            A(M, "ERR_BACKUP_RUTA_LARGA", "La ruta es demasiado larga (máximo 259 caracteres con el nombre del archivo).", "The path is too long (259 characters maximum including the file name).");
            A(M, "ERR_BACKUP_FALLO", "No se pudo hacer el backup: {0}", "The backup could not be completed: {0}");
            A(M, "ERR_BACKUP_CARPETA", "la carpeta no existe o la cuenta de SQL Server no puede escribir en ella.", "the folder does not exist or the SQL Server account cannot write to it.");
            A(M, "ERR_BACKUP_MOTOR", "el motor de base de datos devolvió el error {0}.", "the database engine returned error {0}.");
            A(M, "ERR_ENDOSO_RENOVAR_CANCELADA", "No se puede renovar una póliza cancelada.", "A cancelled policy cannot be renewed.");
            A(M, "ERR_ENDOSO_SUSPENDER_NO_VIGENTE", "Solo se puede suspender una póliza vigente.", "Only an active policy can be suspended.");

            // Backup y restore
            A(M, "ERR_BACKUP_DIRECTORIO", "Directorio destino requerido.", "A destination folder is required.");
            A(M, "ERR_BITACORA_DIAS", "La cantidad de días tiene que estar entre 1 y {0}.", "The number of days must be between 1 and {0}.");
            A(M, "ERR_BACKUP_SOLO_LOCAL", "El backup solo se puede guardar en una carpeta local del servidor.", "The backup can only be saved to a local folder on the server.");
            A(M, "ERR_BACKUP_INTERVALO", "El intervalo tiene que estar entre 0 y {0} minutos.", "The interval must be between 0 and {0} minutes.");
            A(M, "ERR_DESCUENTO_ESCALONADO_EXTRA", "El descuento escalonado requiere un valor extra mayor a 0.", "A tiered discount requires an extra value greater than 0.");
            A(M, "ERR_DESCUENTO_ESCALONADO_MINIMO", "El descuento escalonado requiere un monto mínimo mayor a 0.", "A tiered discount requires a minimum amount greater than 0.");
            A(M, "ERR_DESCUENTO_ESCALONADO_TOPE", "El porcentaje base más el extra no puede superar el 100%.", "Base plus extra percentage cannot exceed 100%.");
            A(M, "ERR_LOGIN_FALLIDO", "Usuario o contraseña incorrectos. Después de {0} intentos fallidos la cuenta se bloquea: si no podés ingresar, pedile ayuda a un administrador.", "Incorrect username or password. After {0} failed attempts the account is locked: if you cannot sign in, ask an administrator for help.");
            A(M, "ERR_SOLO_WEBMASTER", "Solo un webmaster puede realizar esta operación.", "Only a webmaster can perform this operation.");
            A(M, "ERR_BACKUP_INTERVALO_GUARDAR", "No se pudo guardar el intervalo del backup. Intentá de nuevo o avisale al administrador de la base.", "The backup interval could not be saved. Try again or contact the database administrator.");
            A(M, "BACKUP_MSG_AUTO_EN_CURSO", "No se hizo backup al iniciar sesión: otro backup automático está en curso.", "No backup was made at sign-in: another automatic backup is in progress.");
            A(M, "MANTENIMIENTO_LBL_RECALCULAR_BLOQUEADO", "Las diferencias afectan a usuarios o permisos: no se pueden aceptar como correctas. Restaurá un backup.", "The differences affect users or permissions: they cannot be accepted as correct. Restore a backup.");
            A(M, "MANTENIMIENTO_MSG_RECALCULO_ERROR", "No se recalculó: no se pudieron leer algunas tablas. Probá de nuevo en unos minutos.", "Not recalculated: some tables could not be read. Try again in a few minutes.");
            A(M, "MANTENIMIENTO_MSG_RECALCULO_SEGURIDAD", "No se recalculó: hay diferencias en usuarios o permisos. Restaurá un backup.", "Not recalculated: there are differences in users or permissions. Restore a backup.");
            A(M, "POLIZADETALLE_BTN_DESHACER","Deshacer último endoso", "Undo last endorsement");
            A(M, "POLIZADETALLE_CONFIRMAR_DESHACER", "¿Deshacer el último endoso de esta póliza? Queda registrado como una nueva versión.", "Undo this policy's last endorsement? It is recorded as a new version.");
            A(M, "POLIZADETALLE_MSG_ENDOSO_DESHECHO", "Se deshizo el endoso: {0}.", "Endorsement undone: {0}.");
            A(M, "POLIZADETALLE_LBL_REVERTIDO_EL", "Revertido {0}", "Reverted {0}");
            A(M, "ERR_ENDOSO_NADA_PARA_DESHACER", "No hay endosos para deshacer en esta sesión.", "There are no endorsements to undo in this session.");
            A(M, "ERR_ENDOSO_DESHACER_NO_ULTIMO", "Solo se puede deshacer el último endoso vigente de la póliza: ya fue revertido o hubo otro endoso después.", "Only the policy's latest non-reverted endorsement can be undone: it was already reverted or another endorsement was made afterwards.");
            A(M, "ERR_ENDOSO_DESHACER_CLIENTE_INACTIVO", "No se puede deshacer la cancelación: el cliente de la póliza está dado de baja.", "The cancellation cannot be undone: the policyholder has been deactivated.");
            A(M, "ERR_DESCUENTO_VIGENCIA", "La fecha de inicio de vigencia no puede ser posterior a la de fin.", "The validity start date cannot be after the end date.");
            A(M, "ERR_CLIENTE_FECHA_NAC_REQUERIDA", "Fecha de nacimiento requerida", "Date of birth is required");
            A(M, "ERR_CLIENTE_ZONA_REQUERIDA", "Seleccione una zona", "Select a zone");
            A(M, "ERR_FACTOR_CLAVE_RANGO", "Clave \"{0}\" inválida: usá un rango como \"18-25\", un mínimo como \"66+\" o un valor como \"3\".", "Invalid key \"{0}\": use a range such as \"18-25\", a minimum such as \"66+\" or a single value such as \"3\".");
            A(M, "ERR_FACTOR_RANGO_SUPERPUESTO", "El rango \"{0}\" se superpone con el rango existente \"{1}\".", "Range \"{0}\" overlaps the existing range \"{1}\".");
            A(M, "ERR_FACTOR_CLAVE_ANTECEDENTES", "Clave \"{0}\" inválida: usá una cantidad de siniestros de 0 a {1} o \"{2}+\".", "Invalid key \"{0}\": use a number of claims from 0 to {1} or \"{2}+\".");
            A(M, "ERR_FACTOR_CLAVE_HISTORIAL", "Clave \"{0}\" inválida: el historial solo admite \"LIMPIO\" o \"CON_OBS\".", "Invalid key \"{0}\": history only accepts \"LIMPIO\" or \"CON_OBS\".");
            A(M, "ERR_RESTORE_RUTA", "Ruta de backup requerida.", "A backup path is required.");
            A(M, "ERR_RESTORE_BACKUP_DESCONOCIDO", "El archivo no corresponde a un backup Full conocido de esta base.", "The file is not a known full backup of this database.");

            // Login y usuarios
            A(M, "ERR_LOGIN_REQUERIDOS", "Usuario y contraseña requeridos", "Username and password are required");
            A(M, "ERR_TEXTO_NOMBRE", "{0} no es válido: entre {1} y {2} caracteres, con letras y sin símbolos especiales.", "{0} is not valid: {1} to {2} characters, with letters and no special symbols.");
            A(M, "ERR_TEXTO_LIBRE", "{0} no es válido: hasta {1} caracteres y sin caracteres especiales.", "{0} is not valid: up to {1} characters and no special characters.");
            A(M, "CAMPO_NOMBRE", "El nombre", "The name");
            A(M, "CAMPO_DESCRIPCION", "La descripción", "The description");
            A(M, "CAMPO_MOTIVO", "El motivo", "The reason");
            A(M, "CAMPO_MARCA", "La marca", "The make");
            A(M, "CAMPO_MODELO", "El modelo", "The model");
            A(M, "CAMPO_TEXTO", "El texto", "The text");
            A(M, "ERR_DATOS_PANTALLA", "Los datos de la pantalla no son válidos. Recargá la página.", "The data on the page is not valid. Reload the page.");
            A(M, "ERR_FACTOR_TIPO", "Tipo de factor inválido.", "Invalid factor type.");
            A(M, "ERR_FACTOR_CLAVE_FORMATO", "La clave solo admite letras, números y guion bajo (de 2 a 50).", "The key only allows letters, numbers and underscores (2 to 50).");
            A(M, "ERR_TRADUCCION_MARCADORES", "El texto usa marcadores de posición que esta clave no admite.", "The text uses placeholders that this key does not support.");
            A(M, "ERR_CLIENTE_DIRECCION", "dirección inválida (hasta 200 caracteres, con letras o números)", "invalid address (up to 200 characters, with letters or numbers)");
            A(M, "ERR_USUARIO_FORMATO", "El usuario debe tener de 3 a 50 letras, números, punto, guion o guion bajo.", "The username must have 3 to 50 letters, numbers, dots, hyphens or underscores.");
            A(M, "ERR_USUARIO_EMAIL", "Email inválido (hasta 150 caracteres).", "Invalid email (up to 150 characters).");
            A(M, "ERR_USUARIO_CONTRASENA_MAX", "La contraseña puede tener hasta 128 caracteres y no admite caracteres de control ni emojis.", "The password can have up to 128 characters and cannot contain control characters or emojis.");
            A(M, "ERR_BACKUP_RUTA_RELATIVA", "La carpeta no puede contener \"..\".", "The folder cannot contain \"..\".");
            A(M, "ERROR_MSG_DATOS_GRANDES", "Los datos enviados son demasiado grandes: el máximo es 4 MB.", "The data sent is too large: the maximum is 4 MB.");
            A(M, "ERR_DESCUENTO_CODIGO_FORMATO", "Código inválido: de 3 a 20 letras, números o guion bajo.", "Invalid code: 3 to 20 letters, numbers or underscores.");
            A(M, "ERR_DESCUENTO_FECHA_RANGO", "Las fechas de vigencia tienen que ser de 1900 en adelante.", "Validity dates must be from 1900 onwards.");
            A(M, "ERR_TRADUCCION_MODULO_FORMATO", "El módulo solo admite letras, números y guion bajo.", "The module only allows letters, numbers and underscores.");
            A(M, "ERR_SIN_PERMISO", "No tiene permiso para realizar esta operación.", "You do not have permission to perform this operation.");
            A(M, "ERR_VEHICULO_INACTIVO", "El vehículo está dado de baja. Recargá la lista.", "The vehicle has been removed. Reload the list.");
            A(M, "ERR_ENDOSO_MAX_VEHICULOS", "La póliza ya tiene {0} vehículos, el máximo permitido.", "The policy already has {0} vehicles, the maximum allowed.");
            A(M, "ERR_CLIENTE_XML_MAXIMO", "El archivo tiene {0} clientes; el máximo por importación es {1}.", "The file has {0} customers; the maximum per import is {1}.");
            A(M, "ERR_LOGIN_NO_DISPONIBLE", "El sistema no está disponible en este momento. Intentá más tarde.", "The system is not available right now. Please try again later.");
            A(M, "ERR_USUARIO_REQUERIDO", "Usuario requerido", "Username is required");
            A(M, "ERR_USUARIO_EXISTE", "Usuario ya existe", "The username already exists");
            A(M, "ERR_USUARIO_NO_EXISTE", "Usuario no existe", "The user does not exist");
            A(M, "ERR_USUARIO_BAJA_PROPIA", "No podés darte de baja a vos mismo.", "You cannot deactivate your own user.");
            A(M, "ERR_USUARIO_SIN_COMPONENTES", "Asignale al menos una familia o patente.", "Assign at least one family or permission.");
            A(M, "ERR_USUARIO_ULTIMO_WEBMASTER", "Es el único webmaster: asignale la familia Webmaster a otro usuario antes.", "This is the only webmaster: assign the Webmaster family to another user first.");
            A(M, "ERR_USUARIO_ULTIMO_ADMIN", "Es el único usuario que puede administrar usuarios: asignale la patente a otro antes.", "This is the only user who can manage users: assign the permission to someone else first.");
            A(M, "ERR_USUARIO_SOLO_WEBMASTER_MODIFICA", "Solo un webmaster puede modificar a otro webmaster.", "Only a webmaster can modify another webmaster.");
            A(M, "ERR_USUARIO_SOLO_WEBMASTER_ASIGNA", "Solo un webmaster puede asignar la familia o la patente Webmaster.", "Only a webmaster can assign the Webmaster family or permission.");
            A(M, "ERR_USUARIO_CONTRASENA_LARGO", "La contraseña debe tener al menos 8 caracteres.", "The password must be at least 8 characters long.");
            A(M, "ERR_USUARIO_CONTRASENA_POLITICA", "La contraseña debe incluir mayúscula, minúscula, número y carácter especial.", "The password must include an uppercase letter, a lowercase letter, a digit and a special character.");

            // Patentes y familias
            A(M, "ERR_PATENTE_NO_EXISTE", "La patente no existe.", "The permission does not exist.");
            A(M, "ERR_PATENTE_NOMBRE_REQUERIDO", "El nombre es requerido.", "The name is required.");
            A(M, "ERR_PATENTE_NOMBRE_LARGO", "El nombre debe tener entre 3 y 100 caracteres.", "The name must be 3 to 100 characters long.");
            A(M, "ERR_FAMILIA_NOMBRE_EXISTE", "Ya existe una familia llamada {0}.", "A family named {0} already exists.");
            A(M, "ERR_FAMILIA_NOMBRE_OTRA", "Ya existe otra familia llamada {0}.", "Another family named {0} already exists.");
            A(M, "ERR_FAMILIA_NO_EXISTE", "La familia no existe.", "The family does not exist.");
            A(M, "ERR_FAMILIA_SOLO_WEBMASTER", "Solo un webmaster puede modificar familias que incluyen la patente Webmaster.", "Only a webmaster can modify families that include the Webmaster permission.");
            A(M, "ERR_FAMILIA_SISTEMA", "Las familias del sistema no se pueden renombrar ni quitarles componentes.", "System families cannot be renamed and their components cannot be removed.");
            A(M, "ERR_FAMILIA_SE_CONTIENE", "Una familia no puede contenerse a sí misma.", "A family cannot contain itself.");
            A(M, "ERR_FAMILIA_CICLO", "No se puede agregar {0} a {1}: {0} ya contiene a {1}.", "{0} cannot be added to {1}: {0} already contains {1}.");
            A(M, "ERR_COMPONENTE_NO_DISPONIBLE", "Alguno de los componentes seleccionados ya no está disponible.", "Some of the selected components are no longer available.");
            A(M, "ERR_COMPONENTE_NO_EXISTE", "El componente no existe.", "The component does not exist.");
            A(M, "ERR_COMPONENTE_SISTEMA_BAJA", "Los componentes del sistema no se pueden dar de baja.", "System components cannot be deactivated.");
            A(M, "ERR_COMPONENTE_EN_FAMILIAS", "Antes de dar de baja hay que quitarlo de estas familias: {0}.", "Before deactivating it, remove it from these families: {0}.");
            A(M, "ERR_COMPONENTE_EN_USUARIOS", "Lo tienen asignado estos usuarios: {0}.", "It is assigned to these users: {0}.");
            A(M, "ERR_COMPONENTE_DADO_DE_BAJA", "{0} está dado de baja y no se puede asignar.", "{0} is deactivated and cannot be assigned.");

            // Idiomas y traducciones
            A(M, "ERR_IDIOMA_CODIGO_EXISTE", "Ya existe un idioma con el código {0}.", "A language with code {0} already exists.");
            A(M, "ERR_IDIOMA_CODIGO_OTRO", "Ya existe otro idioma con el código {0}.", "Another language with code {0} already exists.");
            A(M, "ERR_IDIOMA_NO_EXISTE", "El idioma no existe.", "The language does not exist.");
            A(M, "ERR_IDIOMA_QUITAR_DEFECTO", "Para quitar el idioma por defecto, marcá otro como idioma por defecto.", "To remove the default, mark another language as the default.");
            A(M, "ERR_IDIOMA_DEFECTO_DESACTIVAR", "El idioma por defecto no se puede desactivar.", "The default language cannot be deactivated.");
            A(M, "ERR_IDIOMA_DEFECTO_BAJA", "El idioma por defecto no se puede dar de baja.", "The default language cannot be deactivated.");
            A(M, "ERR_IDIOMA_INACTIVO_DEFECTO", "Un idioma inactivo no puede ser el defecto.", "An inactive language cannot be the default.");
            A(M, "ERR_IDIOMA_CODIGO_FORMATO", "El código debe tener entre 2 y 5 letras (se admite guion), por ejemplo es, en o pt-br.", "The code must have 2 to 5 letters (a hyphen is allowed), for example es, en or pt-br.");
            A(M, "ERR_IDIOMA_NOMBRE_LARGO", "El nombre debe tener entre 2 y 50 caracteres.", "The name must be 2 to 50 characters long.");
            A(M, "ERR_TRADUCCION_NO_EXISTE", "La traducción no existe.", "The translation does not exist.");
            A(M, "ERR_TRADUCCION_CLAVE_EXISTE", "Ya existe la clave {0} en este idioma.", "Key {0} already exists in this language.");
            A(M, "ERR_TRADUCCION_CLAVE_FORMATO", "La clave debe tener entre 2 y 100 caracteres: letras, números, guion o guion bajo.", "The key must be 2 to 100 characters long: letters, digits, hyphens or underscores.");
            A(M, "ERR_TRADUCCION_TEXTO_LARGO", "El texto debe tener entre 1 y 500 caracteres.", "The text must be 1 to 500 characters long.");
            A(M, "ERR_TRADUCCION_TEXTO_MENOR", "El texto no puede contener el carácter <.", "The text cannot contain the < character.");
            A(M, "ERR_TRADUCCION_MODULO_LARGO", "El módulo no puede superar los 50 caracteres.", "The module cannot exceed 50 characters.");
        }

        // Motivos y descripciones de endoso que genera el sistema. Se guardan en
        // la base ya traducidos al idioma de quien hace el endoso.
        private static void Endosos()
        {
            const string M = "ENDOSOS";
            A(M, "ENDOSO_MOTIVO_EMISION", "Emisión", "Issuance");
            A(M, "ENDOSO_MOTIVO_REVERSION", "Reversión de {0}", "Reversal of: {0}");
            A(M, "ENDOSO_MOTIVO_REVERSION_ALTA", "Reversión de endoso de alta", "Reversal of vehicle addition endorsement");
            A(M, "ENDOSO_DESC_ACTIVAR", "Activar póliza", "Activate policy");
            A(M, "ENDOSO_DESC_SUSPENDER", "Suspender póliza", "Suspend policy");
            A(M, "ENDOSO_DESC_SUSPENDER_MOTIVO", "Suspender póliza: {0}", "Suspend policy: {0}");
            A(M, "ENDOSO_DESC_CANCELAR", "Cancelar póliza", "Cancel policy");
            A(M, "ENDOSO_DESC_CANCELAR_MOTIVO", "Cancelar póliza: {0}", "Cancel policy: {0}");
            A(M, "ENDOSO_DESC_RENOVAR", "Renovar póliza por {0} meses", "Renew policy for {0} months");
            A(M, "ENDOSO_DESC_CAMBIAR_COBERTURA", "Cambiar cobertura a #{0}", "Change coverage to #{0}");
            A(M, "ENDOSO_DESC_ALTA_VEHICULO", "Alta de vehículo #{0} en flota", "Add vehicle #{0} to fleet");
            A(M, "ENDOSO_DESC_BAJA_VEHICULO", "Baja de vehículo #{0} en flota", "Remove vehicle #{0} from fleet");
        }

        // Valores de enum y codigos de catalogo que se muestran en pantalla.
        // Clave = TIPO_VALOR en mayusculas (ver SujetoIdioma.TraducirEnum y
        // TraducirCodigo). CategoriaCobertura y TipoDescuento reutilizan las
        // claves COBERTURAS_LBL_* y DESCUENTOS_LBL_* de sus pantallas.
        private static void Catalogos()
        {
            const string M = "CATALOGOS";
            A(M, "ESTADOPOLIZA_VIGENTE", "Vigente", "Active");
            A(M, "ESTADOPOLIZA_ANULADA", "Anulada", "Voided");
            A(M, "ESTADOPOLIZA_VENCIDA", "Vencida", "Expired");
            A(M, "ESTADOPOLIZA_SUSPENDIDA", "Suspendida", "Suspended");
            A(M, "ESTADOPOLIZA_CANCELADA", "Cancelada", "Cancelled");
            A(M, "ESTADOPOLIZA_RENOVADA", "Renovada", "Renewed");

            A(M, "TIPOENDOSO_ACTIVAR", "Activación", "Activation");
            A(M, "TIPOENDOSO_SUSPENDER", "Suspensión", "Suspension");
            A(M, "TIPOENDOSO_CANCELAR", "Cancelación", "Cancellation");
            A(M, "TIPOENDOSO_RENOVAR", "Renovación", "Renewal");
            A(M, "TIPOENDOSO_CAMBIARCOBERTURA", "Cambio de cobertura", "Coverage change");
            A(M, "TIPOENDOSO_ALTAVEHICULO", "Alta de vehículo", "Vehicle added");
            A(M, "TIPOENDOSO_BAJAVEHICULO", "Baja de vehículo", "Vehicle removed");

            A(M, "TIPOEVENTOBITACORA_LOGINOK", "Inicio de sesión", "Sign-in");
            A(M, "TIPOEVENTOBITACORA_LOGINFAIL", "Inicio de sesión fallido", "Failed sign-in");
            A(M, "TIPOEVENTOBITACORA_LOGOUT", "Cierre de sesión", "Sign-out");
            A(M, "TIPOEVENTOBITACORA_ALTA", "Alta", "Creation");
            A(M, "TIPOEVENTOBITACORA_MODIFICACION", "Modificación", "Update");
            A(M, "TIPOEVENTOBITACORA_BAJA", "Baja", "Deactivation");
            A(M, "TIPOEVENTOBITACORA_EMISION", "Emisión", "Issuance");
            A(M, "TIPOEVENTOBITACORA_ENDOSO", "Endoso", "Endorsement");
            A(M, "TIPOEVENTOBITACORA_CAMBIOPERMISO", "Cambio de permisos", "Permission change");
            A(M, "TIPOEVENTOBITACORA_SISTEMA", "Sistema", "System");
            A(M, "TIPOEVENTOBITACORA_ACTIVIDADSOSPECHOSA", "Actividad sospechosa", "Suspicious activity");

            A(M, "SEVERIDADBITACORA_INFO", "Información", "Info");
            A(M, "SEVERIDADBITACORA_WARNING", "Advertencia", "Warning");
            A(M, "SEVERIDADBITACORA_ERROR", "Error", "Error");
            A(M, "SEVERIDADBITACORA_CRITICAL", "Crítico", "Critical");

            A(M, "FORMAPAGO_CONTADO", "Contado", "Single payment");
            A(M, "FORMAPAGO_MENSUAL", "Mensual", "Monthly");
            A(M, "FORMAPAGO_TRIMESTRAL", "Trimestral", "Quarterly");
            A(M, "FORMAPAGO_SEMESTRAL", "Semestral", "Semiannual");
            A(M, "FORMAPAGO_ANUAL", "Anual", "Annual");

            A(M, "TIPOVEHICULO_SEDAN", "Sedán", "Sedan");
            A(M, "TIPOVEHICULO_FAMILIAR", "Familiar", "Family car");
            A(M, "TIPOVEHICULO_SUV", "SUV", "SUV");
            A(M, "TIPOVEHICULO_CAMIONETA", "Camioneta", "Pickup truck");
            A(M, "TIPOVEHICULO_COMERCIAL", "Comercial", "Commercial");
            A(M, "TIPOVEHICULO_DEPORTIVO", "Deportivo", "Sports car");
            A(M, "TIPOVEHICULO_COUPE", "Coupé", "Coupe");
            A(M, "TIPOVEHICULO_PREMIUM", "Premium", "Premium");
            A(M, "TIPOVEHICULO_LUJO", "Lujo", "Luxury");
            A(M, "TIPOVEHICULO_MOTO", "Moto", "Motorcycle");

            A(M, "TIPOSEGURO_AUTO_PARTICULAR", "Auto particular", "Private car");
            A(M, "TIPOSEGURO_AUTO_COMERCIAL", "Auto comercial", "Commercial vehicle");
            A(M, "TIPOSEGURO_MOTO", "Moto", "Motorcycle");

            A(M, "BACKUP_TIPO_D", "Full", "Full");
            A(M, "BACKUP_TIPO_I", "Diferencial", "Differential");
            A(M, "BACKUP_TIPO_L", "Log", "Log");
        }

        private static void Pdf()
        {
            const string M = "PDF";
            A(M, "PDF_TITULO_DOC", "Póliza {0}", "Policy {0}");
            A(M, "PDF_TITULO", "PÓLIZA DE SEGURO", "INSURANCE POLICY");
            A(M, "PDF_ENCABEZADO", "InsurMaster — Sistema de gestión digital de productos de seguros", "InsurMaster — Digital insurance product management system");
            A(M, "PDF_LBL_NUMERO", "Número de póliza:", "Policy number:");
            A(M, "PDF_LBL_ESTADO", "Estado:", "Status:");
            A(M, "PDF_LBL_FECHA_EMISION", "Fecha emisión:", "Issue date:");
            A(M, "PDF_LBL_VIGENCIA", "Vigencia:", "Term:");
            A(M, "PDF_LBL_FORMA_PAGO", "Forma de pago:", "Payment method:");
            A(M, "PDF_SEC_ASEGURADO", "ASEGURADO", "POLICYHOLDER");
            A(M, "PDF_LBL_NOMBRE", "Nombre:", "Name:");
            A(M, "PDF_LBL_DNI", "DNI:", "ID number:");
            A(M, "PDF_LBL_EMAIL", "Email:", "Email:");
            A(M, "PDF_LBL_TELEFONO", "Teléfono:", "Phone:");
            A(M, "PDF_LBL_DIRECCION", "Dirección:", "Address:");
            A(M, "PDF_SEC_PRODUCTO", "PRODUCTO Y COBERTURA", "PRODUCT AND COVERAGE");
            A(M, "PDF_LBL_PRODUCTO", "Producto:", "Product:");
            A(M, "PDF_LBL_TIPO", "Tipo:", "Type:");
            A(M, "PDF_LBL_COBERTURA", "Cobertura:", "Coverage:");
            A(M, "PDF_LBL_CATEGORIA", "Categoría:", "Category:");
            A(M, "PDF_LBL_SUMA", "Suma asegurada:", "Sum insured:");
            A(M, "PDF_LBL_FRANQUICIA", "Franquicia:", "Deductible:");
            A(M, "PDF_SEC_VEHICULOS_FLOTA", "VEHÍCULOS ASEGURADOS (FLOTA)", "INSURED VEHICLES (FLEET)");
            A(M, "PDF_SEC_VEHICULO", "VEHÍCULO ASEGURADO", "INSURED VEHICLE");
            A(M, "PDF_COL_PATENTE", "Patente", "Plate");
            A(M, "PDF_COL_MARCA_MODELO", "Marca / Modelo", "Make / Model");
            A(M, "PDF_COL_ANIO", "Año", "Year");
            A(M, "PDF_COL_TIPO", "Tipo", "Type");
            A(M, "PDF_COL_PRIMA", "Prima", "Premium");
            A(M, "PDF_LBL_BAJA", "(BAJA)", "(REMOVED)");
            A(M, "PDF_SEC_TOTAL", "TOTAL", "TOTAL");
            A(M, "PDF_LBL_PRIMA_TOTAL", "Prima total:", "Total premium:");
            A(M, "PDF_PIE", "Documento generado el {0} - Póliza {1}", "Document generated on {0} - Policy {1}");
        }

        private static void Integridad()
        {
            const string M = "INTEGRIDAD";
            A(M, "INTEGRIDAD_TODA_LA_TABLA", "{0} (toda la tabla)", "{0} (entire table)");
            A(M, "INTEGRIDAD_DVH_FALTANTE", "Falta el dígito verificador de la fila (posible manipulación)", "The row check digit is missing (possible tampering)");
            A(M, "INTEGRIDAD_DVH_DISTINTO", "Fila modificada por fuera de la aplicación", "Row modified outside the application");
            A(M, "INTEGRIDAD_DVV_FALTANTE", "Falta el control de verificación de la tabla (posible borrado)", "The table check value is missing (possible deletion)");
            A(M, "INTEGRIDAD_DVV_DISTINTO", "El control de verificación de la tabla no coincide", "The table check value does not match");
            A(M, "INTEGRIDAD_INCONSISTENCIA", "Inconsistencia de integridad", "Integrity inconsistency");
            A(M, "INTEGRIDAD_NO_VERIFICADA", "No se pudo verificar la tabla (error al leerla)", "The table could not be verified (read error)");
        }
    }
}
