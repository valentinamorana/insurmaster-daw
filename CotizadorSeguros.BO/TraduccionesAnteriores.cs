using System.Collections.Generic;

namespace CotizadorSeguros.BO
{
    // Textos de fabrica que cambiaron despues de sembrarse (tildes, mayusculas,
    // parametros nuevos). La semilla solo inserta claves que faltan, asi que una base
    // existente se quedaba con el texto viejo. Al arrancar, DatosSemilla reemplaza por
    // el texto actual las filas que TODAVIA tienen exactamente el texto anterior, por
    // la DAL (DVH y DVV sellados en la misma transaccion). Un texto editado desde el
    // ABM de idiomas no coincide y no se toca.
    public static partial class TraduccionesSemilla
    {
        public sealed class TextoAnterior
        {
            public string Clave { get; }
            public string CodigoIdioma { get; }
            public string Texto { get; }

            public TextoAnterior(string clave, string codigoIdioma, string texto)
            {
                Clave = clave;
                CodigoIdioma = codigoIdioma;
                Texto = texto;
            }
        }

        private static readonly List<TextoAnterior> _anteriores = new List<TextoAnterior>();
        public static IReadOnlyList<TextoAnterior> TextosAnteriores => _anteriores;

        private static void Antes(string clave, string es, string en)
        {
            if (es != null) _anteriores.Add(new TextoAnterior(clave, CodigoEspanol, es));
            if (en != null) _anteriores.Add(new TextoAnterior(clave, CodigoIngles, en));
        }

        private static void TextosAnterioresDeFabrica()
        {
            // RF-09: los intentos antes del bloqueo pasaron a ser configurables.
            Antes("ERR_LOGIN_FALLIDO",
                "Usuario o contraseña incorrectos. Después de 3 intentos fallidos la cuenta se bloquea: si no podés ingresar, pedile ayuda a un administrador.",
                "Incorrect username or password. After 3 failed attempts the account is locked: if you cannot sign in, ask an administrator for help.");

            // D-03: tildes, eñes, signos de pregunta y mayúsculas solo al inicio de la frase.
            Antes("CHATBOT_R_ENDOSO", "En Pólizas abrí el Detalle de la póliza. Ahí están los endosos: Cambiar cobertura, Agregar vehículo, Dar de baja un vehículo, Suspender, Reactivar, Renovar y Cancelar póliza. Cada uno pide confirmación y queda en la historia de la póliza. El último endoso se puede deshacer.", "Under Policies open the policy Details. The endorsements are there: Change coverage, Add vehicle, Remove a vehicle, Suspend, Reactivate, Renew and Cancel policy. Each one asks for confirmation and is kept in the policy history. The last endorsement can be undone.");
            Antes("CHATBOT_R_CANCELAR_POLIZA", "En Pólizas abrí el Detalle de la póliza y tocá Cancelar póliza. Indicá el motivo y confirmá. La cancelación es un endoso: queda en la historia y, si fue el último, se puede deshacer.", "Under Policies open the policy Details and click Cancel policy. Enter the reason and confirm. The cancellation is an endorsement: it stays in the history and, if it was the last one, it can be undone.");
            Antes("CHATBOT_R_RENOVAR", "En Pólizas abrí el Detalle de la póliza vigente y tocá Renovar. Se extiende la vigencia y se recalcula la prima. Queda como endoso en la historia de la póliza.", "Under Policies open the active policy Details and click Renew. The term is extended and the premium recalculated. It is recorded as an endorsement in the policy history.");
            Antes("CHATBOT_R_SUSPENDER", "En Pólizas abrí el Detalle de la póliza y tocá Suspender. Mientras está suspendida no cubre. Para volver a activarla, tocá Reactivar en el mismo lugar.", "Under Policies open the policy Details and click Suspend. While suspended it provides no coverage. To activate it again, click Reactivate in the same place.");
            Antes("CHATBOT_R_PDF_POLIZA", "En Pólizas abrí el Detalle de la póliza y tocá Descargar PDF. El documento tiene los datos del cliente, los vehículos, la cobertura y la prima vigente.", "Under Policies open the policy Details and click Download PDF. The document has the customer data, vehicles, coverage and current premium.");
            Antes("CHATBOT_R_BITACORA", null, "Under Audit Log you can filter events by user, module, type, severity and dates, and download them as PDF.");
            Antes("PATENTE_ABM_CLIENTE", "Administracion de Clientes", null);
            Antes("PATENTE_ABM_VEHICULO", "Administracion de Vehiculos", null);
            Antes("PATENTE_COTIZAR", "Realizar Cotizaciones", null);
            Antes("PATENTE_EMITIR_POLIZA", "Emitir Polizas", null);
            Antes("PATENTE_ENDOSAR_POLIZA", "Realizar Endosos", null);
            Antes("PATENTE_ABM_COBERTURA", "Administracion de Tipos de Cobertura", null);
            Antes("PATENTE_ABM_FACTOR", "Administracion de Factores de Riesgo", null);
            Antes("PATENTE_ABM_PRODUCTO", "Administracion de Productos", null);
            Antes("PATENTE_ABM_DESCUENTO", "Administracion de Descuentos", null);
            Antes("PATENTE_ABM_USUARIO", "Administracion de Usuarios", null);
            Antes("PATENTE_ABM_FAMILIA", "Administracion de Familias", null);
            Antes("PATENTE_ABM_PATENTE", "Administracion de Patentes", null);
            Antes("PATENTE_ABM_IDIOMA", "Administracion de Idiomas", null);
            Antes("PATENTE_VER_BITACORA", "Ver Bitacora del sistema", null);
            Antes("MENU_COBERTURAS", "Tipos de Cobertura", "Coverage Types");
            Antes("MENU_FACTORES", "Factores de Riesgo", "Risk Factors");
            Antes("MENU_BITACORA", null, "Audit Log");
            Antes("COBERTURAS_SUB", "Alcances que puede tener una poliza", null);
            Antes("COBERTURAS_COL_CATEGORIA", "Categoria", null);
            Antes("COBERTURAS_COL_SUMA_ASEG", "Suma Aseg", null);
            Antes("COBERTURAS_LBL_LIMITE", "Limite de cobertura", null);
            Antes("COBERTURAS_LBL_RC", "Responsabilidad Civil", "Third-Party Liability");
            Antes("COBERTURAS_LBL_TERCEROS", "Terceros Completos", "Comprehensive Third-Party");
            Antes("COBERTURAS_LBL_TODO_RIESGO", "Todo Riesgo", "All Risks");
            Antes("COBERTURAS_VAL_CATEGORIA", "Categoria requerida", null);
            Antes("COBERTURAS_VAL_NUMERO", "Debe ser un numero valido", null);
            Antes("COBERTURAS_VAL_LIMITE_SUMA", "Limite menor a la suma", null);
            Antes("COBERTURAS_VAL_DESC", "Descripcion requerida", null);
            Antes("FACTORES_LBL_ANTIGUEDAD", "Antiguedad Vehiculo", "Vehicle Age");
            Antes("FACTORES_LBL_TIPO_VEHICULO", "Tipo Vehiculo", "Vehicle Type");
            Antes("FACTORES_LBL_ANTECEDENTES", null, "Claims History");
            Antes("FACTORES_AYUDA_EDAD", "Rango en anos. Ej. \"18-25\", \"26-35\", \"66+\".", null);
            Antes("FACTORES_AYUDA_ZONA", "Codigo de zona. Ej. CABA, GBA, INTERIOR, RURAL.", null);
            Antes("FACTORES_AYUDA_ANTIGUEDAD", "Rango en anos del vehiculo. Ej. \"0-3\", \"4-7\", \"16+\".", null);
            Antes("FACTORES_AYUDA_TIPO_VEHICULO", "Categoria del vehiculo en mayusculas. Ej. SEDAN, SUV, MOTO.", null);
            Antes("FACTORES_AYUDA_HISTORIAL", "Codigo de historial. \"LIMPIO\" o \"CON_OBS\".", null);
            Antes("FACTORES_TIT_MAPA", "Mapa de Zonas", "Zone Map");
            Antes("DESCUENTOS_SUB", "Promociones aplicables a una cotizacion", null);
            Antes("DESCUENTOS_LBL_MONTO_MIN", "Monto minimo (escalonado)", null);
            Antes("DESCUENTOS_VAL_CODIGO", "Codigo requerido", null);
            Antes("DESCUENTOS_VAL_NUMERO", "Debe ser un numero valido", null);
            Antes("DESCUENTOS_VAL_MONTO_MIN_RANGO", "Monto minimo fuera de rango", null);
            Antes("DESCUENTOS_VAL_DESC_LARGO", "Maximo 500 caracteres", null);
            Antes("BITACORA_TIT", "Bitacora del sistema", null);
            Antes("BITACORA_LBL_MODULO", "Modulo", null);
            Antes("BITACORA_LBL_TOTAL", "{0} evento(s) - pagina {1}", null);
            Antes("BACKUP_CONFIRMAR_BACKUP", "Ejecutar backup ahora?", null);
            Antes("BACKUP_COL_TAMANO", "Tamano", null);
            Antes("BACKUP_CONFIRMAR_RESTORE", "Esto REEMPLAZA la base actual con este backup y desconecta a todos los usuarios. Esta accion no se puede deshacer. Continuar?", "This REPLACES the current database with this backup and disconnects every user. This action cannot be undone. Continue?");
            Antes("BACKUP_MSG_RESTORE_OK", "Restore OK desde: {0}. Se recomienda cerrar sesion y volver a entrar.", null);
            Antes("DASHBOARD_CONFIRMAR_ACEPTAR", "Aceptar los datos actuales como correctos?", null);
            Antes("MANTENIMIENTO_CONFIRMAR_RECALCULAR", "Aceptar los datos actuales como correctos?", null);
            Antes("MANTENIMIENTO_COL_TAMANO", "Tamano", null);
            Antes("MANTENIMIENTO_CONFIRMAR_RESTORE", "Esto REEMPLAZA la base actual con este backup y desconecta a todos los usuarios. Esta accion no se puede deshacer. Continuar?", "This REPLACES the current database with this backup and disconnects every user. This action cannot be undone. Continue?");
            Antes("MANTENIMIENTO_MSG_RECALCULO_PENDIENTE", "Se recalculo el baseline pero aun hay inconsistencias.", null);
            Antes("CLIENTES_BTN_VEHICULOS", "Vehiculos", null);
            Antes("CLIENTES_CONFIRMAR_EXPORTAR_TODOS", "No hay ningún filtro aplicado: vas a exportar TODOS los clientes. ¿Continuar?", "No filter is applied: you are about to export ALL customers. Continue?");
            Antes("CLIENTES_LBL_TELEFONO", "Telefono", null);
            Antes("CLIENTES_LBL_DIRECCION", "Direccion", null);
            Antes("CLIENTES_MSG_SIN_VALIDAR_NO_ENCONTRADO", "Queda SIN VALIDAR porque el DNI no figura en el padrón: no se le va a poder cotizar.", "It is NOT VALIDATED because the ID is not in the registry: quoting is not allowed.");
            Antes("CLIENTES_MSG_SIN_VALIDAR_FALLECIDO", "Queda SIN VALIDAR porque el titular figura como fallecido: no se le va a poder cotizar.", "It is NOT VALIDATED because the holder is recorded as deceased: quoting is not allowed.");
            Antes("CLIENTES_MSG_SIN_VALIDAR_SIN_SERVICIO", "Queda SIN VALIDAR porque el servicio de identidad no respondió. Editalo y guardalo de nuevo para reintentar.", "It is NOT VALIDATED because the identity service did not respond. Edit and save it again to retry.");
            Antes("VEHICULOS_VACIO", "Sin vehiculos para este cliente.", null);
            Antes("VEHICULOS_TIT_EDITAR", "Editar vehiculo #{0}", null);
            Antes("VEHICULOS_VAL_ANIO", "Anio requerido", null);
            Antes("VEHICULOS_VAL_ANIO_RANGO", "Anio fuera de rango (1950 al proximo)", null);
            Antes("VEHICULOS_VAL_VALOR_NUMERO", "Debe ser un numero valido", null);
            Antes("VEHICULOS_MSG_GUARDADO", "Vehiculo guardado.", null);
            Antes("VEHICULOS_MSG_BAJA", "Vehiculo dado de baja.", null);
            Antes("POLIZAS_COL_NUMERO", "Numero", null);
            Antes("POLIZADETALLE_TIT", "Detalle de Póliza", null);
            Antes("POLIZADETALLE_COL_VEHICULO", "Vehiculo", null);
            Antes("POLIZADETALLE_LBL_VEH_ACTIVO", "ACTIVO", null);
            Antes("POLIZADETALLE_LBL_VEH_BAJA", "BAJA {0}", null);
            Antes("POLIZADETALLE_CONFIRMAR_BAJA_VEH", "Dar de baja este vehiculo de la flota?", null);
            Antes("POLIZADETALLE_CONFIRMAR_CANCELAR", "Confirma cancelar definitivamente esta poliza?", null);
            Antes("POLIZADETALLE_COL_DESPUES", "Despues", null);
            Antes("POLIZADETALLE_MSG_VEH_BAJA", "Vehiculo dado de baja en la poliza.", null);
            Antes("POLIZADETALLE_MSG_SUSPENDIDA", "Poliza suspendida.", null);
            Antes("POLIZADETALLE_MSG_REACTIVADA", "Poliza reactivada.", null);
            Antes("POLIZADETALLE_MSG_CANCELADA", "Poliza cancelada.", null);
            Antes("POLIZADETALLE_MSG_RENOVADA", "Poliza renovada por {0} meses.", null);
            Antes("POLIZADETALLE_MSG_VEH_AGREGADO", "Vehiculo agregado a la poliza.", null);
            Antes("COTIZAR_LBL_VEHICULOS", "Vehiculos a asegurar (flota)", null);
            Antes("COTIZAR_LBL_SIN_VEHICULOS", "Este cliente no tiene vehiculos cargados.", null);
            Antes("COTIZAR_BTN_CARGAR_VEHICULOS", "Cargar vehiculos", null);
            Antes("COTIZAR_LBL_DETALLE_VEH", "Detalle por vehiculo", null);
            Antes("ERR_CLIENTE_RIESGO_SIN_PERMISO", "Solo un supervisor o administrador puede quitar la aprobación especial o los antecedentes negativos, o bajar los siniestros de un cliente.", "Only a supervisor or administrator can remove the special approval or negative history flags, or lower a customer's claim count.");
            Antes("ERR_CLIENTE_XML_INVALIDO", "El archivo no es un XML de clientes valido", null);
            Antes("ERR_CLIENTE_XML_NINGUNO", "No se importo ningun cliente. {0}", null);
            Antes("ERR_CLIENTE_XML_CAMPO_VACIO", "{0} vacio", null);
            Antes("ERR_CLIENTE_XML_DNI", "Dni invalido", null);
            Antes("ERR_CLIENTE_XML_NOMBRE", "Nombre invalido", null);
            Antes("ERR_CLIENTE_XML_APELLIDO", "Apellido invalido", null);
            Antes("ERR_CLIENTE_XML_EMAIL", "Email invalido", null);
            Antes("ERR_CLIENTE_XML_TELEFONO", "Telefono invalido", null);
            Antes("ERR_VEHICULO_ANIO", "Anio de fabricacion invalido", null);
            Antes("ERR_VEHICULO_SIN_PATENTE", "Vehiculo sin patente", null);
            Antes("ERR_VEHICULO_SIN_CLIENTE", "Vehiculo sin cliente", null);
            Antes("ERR_VEHICULO_YA_ASEGURADO", "El vehiculo ya esta asegurado en la poliza {0}.", null);
            Antes("ERR_COBERTURA_PRIMA", "Prima base invalida", null);
            Antes("ERR_PRODUCTO_ANIO", "Anio minimo del vehiculo invalido", null);
            Antes("ERR_DESCUENTO_CODIGO", "Codigo requerido", null);
            Antes("ERR_DESCUENTO_VALOR", "Valor invalido", null);
            Antes("ERR_COTIZACION_SIN_VEHICULOS", "Debe seleccionar al menos un vehiculo.", null);
            Antes("ERR_COTIZACION_MAX_VEHICULOS", "Maximo 20 vehiculos por cotizacion.", null);
            Antes("ERR_COTIZACION_VEHICULO", "Vehiculo #{0} no encontrado o inactivo.", null);
            Antes("ERR_COTIZACION_VEHICULO_AJENO", "Vehiculo {0} no pertenece al cliente.", null);
            Antes("ERR_COTIZACION_VEHICULO_ANIO", "Vehiculo {0} ({1}) anterior al anio minimo del producto ({2}).", null);
            Antes("ERR_COTIZACION_VEHICULO_ASEGURADO", "El vehiculo {0} ya esta asegurado en la poliza {1}.", null);
            Antes("ERR_POLIZA_COTIZACION_NO_EXISTE", "Cotizacion no existe", null);
            Antes("ERR_POLIZA_COTIZACION_INACTIVA", "Cotizacion no esta activa", null);
            Antes("ERR_POLIZA_COTIZACION_VENCIDA", "Cotizacion vencida", null);
            Antes("ERR_POLIZA_NO_EXISTE", "Poliza no existe", null);
            Antes("ERR_ENDOSO_ACTIVAR_CANCELADA", "No se puede activar una poliza cancelada o anulada.", null);
            Antes("ERR_ENDOSO_POLIZA_CANCELADA", "No se puede modificar una poliza cancelada.", null);
            Antes("ERR_ENDOSO_POLIZA_CANCELADA_ANULADA", "No se puede modificar una poliza cancelada o anulada.", null);
            Antes("ERR_ENDOSO_VEHICULO", "Vehiculo no encontrado o inactivo.", null);
            Antes("ERR_ENDOSO_VEHICULO_AJENO", "El vehiculo no pertenece al cliente de la poliza.", null);
            Antes("ERR_ENDOSO_VEHICULO_EN_FLOTA", "El vehiculo ya esta en la flota de la poliza.", null);
            Antes("ERR_ENDOSO_VEHICULO_NO_EN_POLIZA", "PolizaVehiculo no encontrado en esta poliza.", null);
            Antes("ERR_ENDOSO_VEHICULO_YA_BAJA", "El vehiculo ya esta dado de baja.", null);
            Antes("ERR_ENDOSO_UNICO_VEHICULO", "No se puede dar de baja al unico vehiculo activo de la poliza. Cancele la poliza si corresponde.", null);
            Antes("ERR_ENDOSO_COBERTURA_INVALIDA", "Cobertura invalida.", null);
            Antes("ERR_ENDOSO_CANCELAR_MOTIVO", "La cancelacion requiere un motivo.", null);
            Antes("ERR_ENDOSO_YA_CANCELADA", "La poliza ya esta cancelada.", null);
            Antes("ERR_ENDOSO_RENOVAR_MESES", "Meses de renovacion fuera de rango (1-24).", null);
            Antes("ERR_ENDOSO_RENOVAR_CANCELADA", "No se puede renovar una poliza cancelada.", null);
            Antes("ERR_ENDOSO_SUSPENDER_NO_VIGENTE", "Solo se puede suspender una poliza vigente.", null);
            Antes("ERR_LOGIN_REQUERIDOS", "Usuario y contrasena requeridos", null);
            Antes("ERR_USUARIO_BAJA_PROPIA", "No podes darte de baja a vos mismo.", null);
            Antes("ERR_USUARIO_ULTIMO_WEBMASTER", "Es el unico webmaster: asignale la familia Webmaster a otro usuario antes.", null);
            Antes("ERR_USUARIO_ULTIMO_ADMIN", "Es el unico usuario que puede administrar usuarios: asignale la patente a otro antes.", null);
            Antes("ERR_USUARIO_CONTRASENA_LARGO", "La contrasena debe tener al menos 8 caracteres.", null);
            Antes("ERR_USUARIO_CONTRASENA_POLITICA", "La contrasena debe incluir mayuscula, minuscula, numero y caracter especial.", null);
            Antes("ERR_FAMILIA_SE_CONTIENE", "Una familia no puede contenerse a si misma.", null);
            Antes("ERR_COMPONENTE_NO_DISPONIBLE", "Alguno de los componentes seleccionados ya no esta disponible.", null);
            Antes("ERR_COMPONENTE_DADO_DE_BAJA", "{0} esta dado de baja y no se puede asignar.", null);
            Antes("ERR_IDIOMA_CODIGO_EXISTE", "Ya existe un idioma con el codigo {0}.", null);
            Antes("ERR_IDIOMA_CODIGO_OTRO", "Ya existe otro idioma con el codigo {0}.", null);
            Antes("ERR_IDIOMA_QUITAR_DEFECTO", "Para quitar el defecto, marca otro idioma como defecto.", null);
            Antes("ERR_IDIOMA_CODIGO_FORMATO", "El codigo debe tener entre 2 y 5 letras (se admite guion), por ejemplo es, en o pt-br.", null);
            Antes("ERR_TRADUCCION_NO_EXISTE", "La traduccion no existe.", null);
            Antes("ERR_TRADUCCION_CLAVE_FORMATO", "La clave debe tener entre 2 y 100 caracteres: letras, numeros, guion o guion bajo.", null);
            Antes("ERR_TRADUCCION_TEXTO_MENOR", "El texto no puede contener el caracter <.", null);
            Antes("ERR_TRADUCCION_MODULO_LARGO", "El modulo no puede superar los 50 caracteres.", null);
            Antes("ENDOSO_MOTIVO_EMISION", "Emision", null);
            Antes("ENDOSO_MOTIVO_REVERSION", "Reversion de {0}", null);
            Antes("ENDOSO_MOTIVO_REVERSION_ALTA", "Reversion de endoso de alta", null);
            Antes("ENDOSO_DESC_ACTIVAR", "Activar poliza", null);
            Antes("ENDOSO_DESC_SUSPENDER", "Suspender poliza", null);
            Antes("ENDOSO_DESC_SUSPENDER_MOTIVO", "Suspender poliza: {0}", null);
            Antes("ENDOSO_DESC_CANCELAR", "Cancelar poliza", null);
            Antes("ENDOSO_DESC_CANCELAR_MOTIVO", "Cancelar poliza: {0}", null);
            Antes("ENDOSO_DESC_RENOVAR", "Renovar poliza por {0} meses", null);
            Antes("ENDOSO_DESC_ALTA_VEHICULO", "Alta de vehiculo #{0} en flota", null);
            Antes("ENDOSO_DESC_BAJA_VEHICULO", "Baja de vehiculo #{0} en flota", null);
            Antes("PDF_TITULO_DOC", "Poliza {0}", null);
            Antes("PDF_ENCABEZADO", "InsurMaster — Sistema de Gestión Digital de Productos de Seguros", "InsurMaster — Digital Insurance Product Management System");
            Antes("PDF_LBL_NUMERO", "Numero de poliza:", null);
            Antes("PDF_LBL_FECHA_EMISION", "Fecha emision:", null);
            Antes("PDF_LBL_TELEFONO", "Telefono:", null);
            Antes("PDF_LBL_DIRECCION", "Direccion:", null);
            Antes("PDF_LBL_CATEGORIA", "Categoria:", null);
            Antes("PDF_SEC_VEHICULOS_FLOTA", "VEHICULOS ASEGURADOS (FLOTA)", null);
            Antes("PDF_SEC_VEHICULO", "VEHICULO ASEGURADO", null);
            Antes("PDF_COL_ANIO", "Anio", null);
            Antes("PDF_PIE", "Documento generado el {0} - Poliza {1}", null);
            Antes("INTEGRIDAD_DVH_FALTANTE", "Falta el digito verificador de la fila (posible manipulacion)", null);
            Antes("INTEGRIDAD_DVH_DISTINTO", "Fila modificada por fuera de la aplicacion", null);
            Antes("INTEGRIDAD_DVV_FALTANTE", "Falta el control de verificacion de la tabla (posible borrado)", null);
            Antes("INTEGRIDAD_DVV_DISTINTO", "El control de verificacion de la tabla no coincide", null);
            // M-04
            Antes("ERR_RESTORE_ESQUEMA", "No se puede restaurar: el backup es anterior al script 014 (siniestros) y esta versión del sistema no funciona con esa base. Elegí un backup posterior.", "Cannot restore: the backup predates script 014 (claims) and this version of the system does not work with that database. Choose a later backup.");
            Antes("REPORTES_SUB", "Conversión, primas emitidas, pólizas por vencer y seguridad, con exportación a Excel y PDF",
                "Conversion, written premiums, policies about to expire and security, with Excel and PDF export");
            Antes("REPORTES_AYUDA_PERIODO", "El período se aplica a conversión, primas y seguridad. Las pólizas por vencer se cuentan desde hoy.",
                "The period applies to conversion, premiums and security. Policies about to expire are counted from today.");
        }
    }
}
