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
    public static class TraduccionesSemilla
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
        }

        private static void Comun()
        {
            const string M = "COMUN";
            A(M, "BTN_NUEVO", "Nuevo", "New");
            A(M, "BTN_EDITAR", "Editar", "Edit");
            A(M, "BTN_BAJA", "Baja", "Deactivate");
            A(M, "BTN_ELIMINAR", "Eliminar", "Delete");
            A(M, "BTN_GUARDAR", "Guardar", "Save");
            A(M, "BTN_GUARDAR_CAMBIOS", "Guardar cambios", "Save changes");
            A(M, "BTN_CANCELAR", "Cancelar", "Cancel");
            A(M, "BTN_BUSCAR", "Buscar", "Search");
            A(M, "BTN_LIMPIAR", "Limpiar", "Clear");
            A(M, "BTN_VOLVER", "Volver", "Back");
            A(M, "BTN_CERRAR", "Cerrar", "Close");
            A(M, "BTN_ADMINISTRAR", "Administrar", "Manage");
            A(M, "BTN_VER", "Ver", "View");
            A(M, "COL_NOMBRE", "Nombre", "Name");
            A(M, "COL_CODIGO", "Código", "Code");
            A(M, "COL_DESCRIPCION", "Descripción", "Description");
            A(M, "COL_ESTADO", "Estado", "Status");
            A(M, "COL_FECHA", "Fecha", "Date");
            A(M, "COL_ACTIVO", "Activo", "Active");
            A(M, "LBL_SELECCIONAR", "Seleccionar...", "Select...");
            A(M, "LBL_TODOS", "Todos", "All");
            A(M, "LBL_SI", "Sí", "Yes");
            A(M, "LBL_NO", "No", "No");
            A(M, "LBL_ACTIVO", "Activo", "Active");
            A(M, "LBL_INACTIVO", "Inactivo", "Inactive");
            A(M, "MSG_GUARDADO", "Los cambios se guardaron.", "Changes saved.");
            A(M, "MSG_BAJA_OK", "El registro se dio de baja.", "The record was deactivated.");
            A(M, "CONFIRMAR_BAJA", "¿Dar de baja este registro?", "Deactivate this record?");
            A(M, "CONFIRMAR_BAJA_DE", "¿Dar de baja {0}?", "Deactivate {0}?");
            A(M, "VAL_REQUERIDO", "Campo requerido", "Required field");
            A(M, "LBL_RESULTADOS", "{0} resultado(s)", "{0} result(s)");
            A(M, "LBL_BUSCAR", "Buscar", "Search");
        }

        private static void Menu()
        {
            const string M = "MENU";
            A(M, "MENU_DASHBOARD", "Dashboard", "Dashboard");
            A(M, "MENU_CLIENTES", "Clientes", "Customers");
            A(M, "MENU_COTIZAR", "Cotizar", "Quote");
            A(M, "MENU_COTIZACIONES", "Cotizaciones", "Quotes");
            A(M, "MENU_POLIZAS", "Pólizas", "Policies");
            A(M, "MENU_CATALOGOS", "Catálogos", "Catalogs");
            A(M, "MENU_PRODUCTOS", "Productos", "Products");
            A(M, "MENU_COBERTURAS", "Tipos de Cobertura", "Coverage Types");
            A(M, "MENU_FACTORES", "Factores de Riesgo", "Risk Factors");
            A(M, "MENU_DESCUENTOS", "Descuentos", "Discounts");
            A(M, "MENU_SEGURIDAD", "Seguridad", "Security");
            A(M, "MENU_USUARIOS", "Usuarios", "Users");
            A(M, "MENU_FAMILIAS", "Familias", "Families");
            A(M, "MENU_PATENTES", "Patentes", "Permissions");
            A(M, "MENU_BITACORA", "Bitácora", "Audit Log");
            A(M, "MENU_BACKUP", "Backup", "Backup");
            A(M, "MENU_IDIOMAS", "Idiomas", "Languages");
            A(M, "MENU_IDIOMA", "Idioma", "Language");
            A(M, "MENU_USUARIO", "Usuario", "User");
            A(M, "MENU_SALIR", "Salir", "Sign out");
            A(M, "MENU_FOOTER", "© 2026 InsurMaster. Todos los derechos reservados.", "© 2026 InsurMaster. All rights reserved.");
        }

        private static void Login()
        {
            const string M = "LOGIN";
            A(M, "LOGIN_TITULO", "Iniciar sesión", "Sign in");
            A(M, "LOGIN_USUARIO", "Usuario", "Username");
            A(M, "LOGIN_CONTRASENA", "Contraseña", "Password");
            A(M, "LOGIN_INGRESAR", "Ingresar", "Sign in");
            A(M, "LOGIN_VAL_USUARIO", "Usuario requerido", "Username is required");
            A(M, "LOGIN_VAL_USUARIO_FORMATO", "Usuario inválido", "Invalid username");
            A(M, "LOGIN_VAL_CONTRASENA", "Contraseña requerida", "Password is required");
            A(M, "LOGIN_VAL_CONTRASENA_MIN", "Mínimo 6 caracteres", "At least 6 characters");
        }

        private static void Patentes()
        {
            const string M = "PATENTES";
            A(M, "PATENTES_TIT", "Patentes", "Permissions");
            A(M, "PATENTES_SUB", "Permisos que se asignan a familias y usuarios", "Permissions assigned to families and users");
            A(M, "PATENTES_BTN_NUEVA", "Nueva patente", "New permission");
            A(M, "PATENTES_BTN_CREAR", "Crear patente", "Create permission");
            A(M, "PATENTES_COL_ORIGEN", "Origen", "Origin");
            A(M, "PATENTES_LBL_SISTEMA", "Sistema", "System");
            A(M, "PATENTES_LBL_PROPIA", "Propia", "Custom");
            A(M, "PATENTES_VACIO", "Todavía no hay patentes.", "There are no permissions yet.");
            A(M, "PATENTES_TIT_NUEVA", "Nueva patente", "New permission");
            A(M, "PATENTES_TIT_EDITAR", "Editar patente", "Edit permission");
            A(M, "PATENTES_LBL_CODIGO_FIJO", "El código de una patente del sistema no se puede cambiar.", "The code of a system permission cannot be changed.");
            A(M, "PATENTES_VAL_CODIGO", "Ingresá un código", "Enter a code");
            A(M, "PATENTES_VAL_CODIGO_FORMATO", "Empieza con letra. Sólo mayúsculas, números y guión bajo.", "Starts with a letter. Uppercase letters, digits and underscore only.");
            A(M, "PATENTES_VAL_NOMBRE", "Ingresá un nombre", "Enter a name");
            A(M, "PATENTES_MSG_CREADA", "Patente creada.", "Permission created.");
            A(M, "PATENTES_MSG_ACTUALIZADA", "Patente actualizada.", "Permission updated.");
            A(M, "PATENTES_MSG_BAJA", "Patente dada de baja.", "Permission deactivated.");
            A(M, "PATENTES_PH_BUSCAR", "Código o nombre", "Code or name");
        }

        private static void PantallaIdiomas()
        {
            const string M = "IDIOMAS";
            A(M, "IDIOMAS_TIT", "Idiomas", "Languages");
            A(M, "IDIOMAS_SUB", "Idiomas disponibles y textos de cada pantalla", "Available languages and the texts of every screen");
            A(M, "IDIOMAS_BTN_NUEVO", "Nuevo idioma", "New language");
            A(M, "IDIOMAS_BTN_CREAR", "Crear idioma", "Create language");
            A(M, "IDIOMAS_BTN_TRADUCCIONES", "Traducciones", "Translations");
            A(M, "IDIOMAS_BTN_DEFECTO", "Hacer defecto", "Set as default");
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
            A(M, "IDIOMAS_VAL_CODIGO_FORMATO", "Entre 2 y 5 letras, por ejemplo en o pt-br", "Between 2 and 5 letters, for example en or pt-br");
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
            A(M, "COBERTURAS_SUB", "Alcances que puede tener una poliza", "Scopes a policy can have");
            A(M, "COBERTURAS_BTN_NUEVA", "Nueva cobertura", "New coverage");
            A(M, "COBERTURAS_BTN_CREAR", "Crear cobertura", "Create coverage");
            A(M, "COBERTURAS_COL_CATEGORIA", "Categoria", "Category");
            A(M, "COBERTURAS_COL_PCT_PRIMA", "% Prima", "% Premium");
            A(M, "COBERTURAS_COL_SUMA_ASEG", "Suma Aseg", "Sum insured");
            A(M, "COBERTURAS_COL_FRANQ", "Franq", "Deductible");
            A(M, "COBERTURAS_VACIO", "Sin coberturas registradas.", "No coverages registered.");
            A(M, "COBERTURAS_TIT_NUEVA", "Nueva cobertura", "New coverage");
            A(M, "COBERTURAS_TIT_EDITAR", "Editar cobertura #{0}", "Edit coverage #{0}");
            A(M, "COBERTURAS_LBL_PCT_PRIMA", "Porcentaje sobre prima (%)", "Percentage of premium (%)");
            A(M, "COBERTURAS_LBL_FRANQUICIA", "Franquicia", "Deductible");
            A(M, "COBERTURAS_LBL_LIMITE", "Limite de cobertura", "Coverage limit");
            A(M, "COBERTURAS_LBL_SUMA", "Suma asegurada", "Sum insured");
            A(M, "COBERTURAS_LBL_PRIMA_BASE", "Prima base", "Base premium");
            A(M, "COBERTURAS_LBL_RC", "Responsabilidad Civil", "Third-Party Liability");
            A(M, "COBERTURAS_LBL_TERCEROS", "Terceros Completos", "Comprehensive Third-Party");
            A(M, "COBERTURAS_LBL_TODO_RIESGO", "Todo Riesgo", "All Risks");
            A(M, "COBERTURAS_VAL_NOMBRE", "Nombre requerido", "Name is required");
            A(M, "COBERTURAS_VAL_CATEGORIA", "Categoria requerida", "Category is required");
            A(M, "COBERTURAS_VAL_PCT", "Porcentaje requerido", "Percentage is required");
            A(M, "COBERTURAS_VAL_NUMERO", "Debe ser un numero valido", "Must be a valid number");
            A(M, "COBERTURAS_VAL_PCT_RANGO", "Entre 0 y 200", "Between 0 and 200");
            A(M, "COBERTURAS_VAL_RANGO", "Fuera de rango", "Out of range");
            A(M, "COBERTURAS_VAL_FRANQ_SUMA", "Franquicia mayor a la suma", "Deductible exceeds the sum insured");
            A(M, "COBERTURAS_VAL_LIMITE_SUMA", "Limite menor a la suma", "Limit is below the sum insured");
            A(M, "COBERTURAS_VAL_SUMA", "Suma requerida", "Sum insured is required");
            A(M, "COBERTURAS_VAL_SUMA_POSITIVA", "Debe ser mayor a 0", "Must be greater than 0");
            A(M, "COBERTURAS_VAL_PRIMA", "Prima requerida", "Premium is required");
            A(M, "COBERTURAS_VAL_DESC", "Descripcion requerida", "Description is required");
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
            A(M, "FACTORES_LBL_ANTIGUEDAD", "Antiguedad Vehiculo", "Vehicle Age");
            A(M, "FACTORES_LBL_TIPO_VEHICULO", "Tipo Vehiculo", "Vehicle Type");
            A(M, "FACTORES_LBL_ANTECEDENTES", "Antecedentes", "Claims History");
            A(M, "FACTORES_LBL_HISTORIAL", "Historial", "Record");
            A(M, "FACTORES_TIT_GRILLA", "Factores de {0}", "{0} factors");
            A(M, "FACTORES_LBL_TIPO", "Tipo: {0}", "Type: {0}");
            A(M, "FACTORES_AYUDA_EDAD", "Rango en anos. Ej. \"18-25\", \"26-35\", \"66+\".", "Age range in years, e.g. \"18-25\", \"26-35\", \"66+\".");
            A(M, "FACTORES_AYUDA_ZONA", "Codigo de zona. Ej. CABA, GBA, INTERIOR, RURAL.", "Zone code, e.g. CABA, GBA, INTERIOR, RURAL.");
            A(M, "FACTORES_AYUDA_ANTIGUEDAD", "Rango en anos del vehiculo. Ej. \"0-3\", \"4-7\", \"16+\".", "Vehicle age range in years, e.g. \"0-3\", \"4-7\", \"16+\".");
            A(M, "FACTORES_AYUDA_TIPO_VEHICULO", "Categoria del vehiculo en mayusculas. Ej. SEDAN, SUV, MOTO.", "Vehicle category in uppercase, e.g. SEDAN, SUV, MOTO.");
            A(M, "FACTORES_AYUDA_ANTECEDENTES", "Cantidad de siniestros. Ej. \"0\", \"1\", \"2\", \"4+\".", "Number of claims, e.g. \"0\", \"1\", \"2\", \"4+\".");
            A(M, "FACTORES_AYUDA_HISTORIAL", "Codigo de historial. \"LIMPIO\" o \"CON_OBS\".", "Record code: \"LIMPIO\" or \"CON_OBS\".");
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
            A(M, "FACTORES_TIT_MAPA", "Mapa de Zonas", "Zone Map");
            A(M, "FACTORES_LBL_LEYENDA", "Leyenda", "Legend");
            A(M, "FACTORES_LBL_SIN_FACTOR", "(sin factor)", "(no factor)");
            A(M, "FACTORES_LBL_SIN_POLIGONO", "(sin poligono)", "(no polygon)");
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
            A(M, "DESCUENTOS_SUB", "Promociones aplicables a una cotizacion", "Promotions applicable to a quote");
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
            A(M, "DESCUENTOS_LBL_MONTO_MIN", "Monto minimo (escalonado)", "Minimum amount (tiered)");
            A(M, "DESCUENTOS_LBL_VIGENCIA_DESDE", "Vigencia desde", "Valid from");
            A(M, "DESCUENTOS_LBL_VIGENCIA_HASTA", "Vigencia hasta", "Valid until");
            A(M, "DESCUENTOS_LBL_REQUIERE_APROB", "Requiere aprobación", "Requires approval");
            A(M, "DESCUENTOS_VAL_CODIGO", "Codigo requerido", "Code is required");
            A(M, "DESCUENTOS_VAL_CODIGO_FORMATO", "Codigo inválido", "Invalid code");
            A(M, "DESCUENTOS_VAL_NOMBRE", "Nombre requerido", "Name is required");
            A(M, "DESCUENTOS_VAL_TIPO", "Tipo requerido", "Type is required");
            A(M, "DESCUENTOS_VAL_VALOR", "Valor requerido", "Value is required");
            A(M, "DESCUENTOS_VAL_NUMERO", "Debe ser un numero valido", "Must be a valid number");
            A(M, "DESCUENTOS_VAL_VALOR_RANGO", "Valor fuera de rango", "Value out of range");
            A(M, "DESCUENTOS_VAL_VALOR_EXTRA_RANGO", "Valor extra fuera de rango", "Extra value out of range");
            A(M, "DESCUENTOS_VAL_MONTO_MIN_RANGO", "Monto minimo fuera de rango", "Minimum amount out of range");
            A(M, "DESCUENTOS_VAL_VIGENCIA", "Vigencia inválida", "Invalid validity period");
            A(M, "DESCUENTOS_VAL_DESC_LARGO", "Maximo 500 caracteres", "Up to 500 characters");
            A(M, "DESCUENTOS_MSG_GUARDADO", "Descuento guardado.", "Discount saved.");
            A(M, "DESCUENTOS_MSG_BAJA", "Descuento dado de baja.", "Discount deactivated.");
            A(M, "DESCUENTOS_PH_BUSCAR", "Código, nombre o descripción", "Code, name or description");
        }

        private static void Usuarios()
        {
            const string M = "USUARIOS";
            A(M, "USUARIOS_TIT", "Usuarios", "Users");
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
            A(M, "USUARIOS_LBL_PATENTES_SUELTAS", "Patentes sueltas", "Individual permissions");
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
            A(M, "FAMILIAS_PH_BUSCAR", "Nombre de familia o código de permiso", "Family name or permission code");
        }

        private static void Bitacora()
        {
            const string M = "BITACORA";
            A(M, "BITACORA_TIT", "Bitacora del sistema", "System audit log");
            A(M, "BITACORA_LBL_FILTROS", "Filtros", "Filters");
            A(M, "BITACORA_LBL_DESDE", "Desde", "From");
            A(M, "BITACORA_LBL_HASTA", "Hasta (exclusivo)", "To (exclusive)");
            A(M, "BITACORA_VAL_RANGO", "Rango de fechas inválido", "Invalid date range");
            A(M, "BITACORA_LBL_SEVERIDAD", "Severidad", "Severity");
            A(M, "BITACORA_LBL_TODAS", "(todas)", "(all)");
            A(M, "BITACORA_LBL_TIPO_EVENTO", "Tipo evento", "Event type");
            A(M, "BITACORA_LBL_TODOS", "(todos)", "(all)");
            A(M, "BITACORA_LBL_MODULO", "Modulo", "Module");
            A(M, "BITACORA_LBL_USUARIO_ID", "Usuario (id)", "User (id)");
            A(M, "BITACORA_VAL_USUARIO_ID", "Id inválido", "Invalid id");
            A(M, "BITACORA_BTN_FILTRAR", "Filtrar", "Filter");
            A(M, "BITACORA_LBL_EVENTOS", "Eventos", "Events");
            A(M, "BITACORA_LBL_TOTAL", "{0} evento(s) - pagina {1}", "{0} event(s) - page {1}");
            A(M, "BITACORA_COL_TIPO", "Tipo", "Type");
            A(M, "BITACORA_COL_USUARIO", "Usuario", "User");
            A(M, "BITACORA_COL_IP", "IP", "IP");
            A(M, "BITACORA_VACIO", "Sin eventos para los filtros aplicados.", "No events match the applied filters.");
        }

        private static void Backup()
        {
            const string M = "BACKUP";
            A(M, "BACKUP_TIT", "Backup y restore", "Backup and restore");
            A(M, "BACKUP_LBL_DIRECTORIO", "Carpeta destino", "Destination folder");
            A(M, "BACKUP_VAL_RUTA", "Ruta requerida", "Path is required");
            A(M, "BACKUP_VAL_RUTA_FORMATO", "Ruta inválida", "Invalid path");
            A(M, "BACKUP_BTN_EJECUTAR", "Ejecutar backup", "Run backup");
            A(M, "BACKUP_CONFIRMAR_BACKUP", "Ejecutar backup ahora?", "Run the backup now?");
            A(M, "BACKUP_LBL_HISTORIAL", "Historial", "History");
            A(M, "BACKUP_BTN_REFRESCAR", "Refrescar", "Refresh");
            A(M, "BACKUP_COL_TIPO", "Tipo", "Type");
            A(M, "BACKUP_COL_TAMANO", "Tamano", "Size");
            A(M, "BACKUP_COL_ARCHIVO", "Archivo", "File");
            A(M, "BACKUP_COL_USUARIO", "Usuario", "User");
            A(M, "BACKUP_BTN_RESTAURAR", "Restaurar", "Restore");
            A(M, "BACKUP_CONFIRMAR_RESTORE", "Esto REEMPLAZA la base actual con este backup y desconecta a todos los usuarios. Esta accion no se puede deshacer. Continuar?", "This REPLACES the current database with this backup and disconnects every user. This action cannot be undone. Continue?");
            A(M, "BACKUP_VACIO", "Sin backups.", "No backups.");
            A(M, "BACKUP_MSG_OK", "Backup OK en: {0}", "Backup completed at: {0}");
            A(M, "BACKUP_MSG_ERROR", "Error: {0}", "Error: {0}");
            A(M, "BACKUP_MSG_RESTORE_OK", "Restore OK desde: {0}. Se recomienda cerrar sesion y volver a entrar.", "Restore completed from: {0}. Signing out and back in is recommended.");
            A(M, "BACKUP_MSG_RESTORE_ERROR", "Error en restore: {0}", "Restore error: {0}");
            A(M, "BACKUP_MSG_LISTAR_ERROR", "Error listando backups: {0}", "Error listing backups: {0}");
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
            A(M, "DASHBOARD_CONFIRMAR_ACEPTAR", "Aceptar los datos actuales como correctos?", "Accept the current data as correct?");
            A(M, "DASHBOARD_LBL_CLIENTES_DESC", "ABM y consulta de clientes", "Manage and look up customers");
            A(M, "DASHBOARD_LBL_COTIZAR_DESC", "Generar nueva cotización (individual o flota)", "Create a new quote (individual or fleet)");
            A(M, "DASHBOARD_LBL_POLIZAS_DESC", "Emitir, endosar y consultar pólizas", "Issue, endorse and look up policies");
        }

        private static void Error()
        {
            const string M = "ERROR";
            A(M, "ERROR_TIT", "Error - InsurMaster", "Error - InsurMaster");
            A(M, "ERROR_LBL_TITULO", "Ha ocurrido un error", "An error occurred");
            A(M, "ERROR_MSG_DEFAULT", "Por favor, intente nuevamente.", "Please try again.");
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
            A(M, "MANTENIMIENTO_CONFIRMAR_RECALCULAR", "Aceptar los datos actuales como correctos?", "Accept the current data as correct?");
            A(M, "MANTENIMIENTO_LBL_RESTAURAR", "Restaurar desde backup", "Restore from backup");
            A(M, "MANTENIMIENTO_COL_TIPO", "Tipo", "Type");
            A(M, "MANTENIMIENTO_COL_TAMANO", "Tamano", "Size");
            A(M, "MANTENIMIENTO_COL_ARCHIVO", "Archivo", "File");
            A(M, "MANTENIMIENTO_BTN_RESTAURAR", "Restaurar", "Restore");
            A(M, "MANTENIMIENTO_CONFIRMAR_RESTORE", "Esto REEMPLAZA la base actual con este backup y desconecta a todos los usuarios. Esta accion no se puede deshacer. Continuar?", "This REPLACES the current database with this backup and disconnects every user. This action cannot be undone. Continue?");
            A(M, "MANTENIMIENTO_VACIO", "Sin backups disponibles.", "No backups available.");
            A(M, "MANTENIMIENTO_BTN_CERRAR_SESION", "Cerrar sesión", "Sign out");
            A(M, "MANTENIMIENTO_MSG_RECALCULO_PENDIENTE", "Se recalculo el baseline pero aun hay inconsistencias.", "The baseline was recalculated but inconsistencies remain.");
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
            A(M, "CLIENTES_BTN_VEHICULOS", "Vehiculos", "Vehicles");
            A(M, "CLIENTES_BTN_RENAPER", "Consultar RENAPER", "Check RENAPER");
            A(M, "CLIENTES_BTN_EXPORTAR", "Exportar XML", "Export XML");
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
            A(M, "CLIENTES_LBL_TELEFONO", "Telefono", "Phone");
            A(M, "CLIENTES_LBL_DIRECCION", "Direccion", "Address");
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
            A(M, "CLIENTES_VAL_SINIESTROS", "Entre 0 y 100", "Between 0 and 100");
            A(M, "CLIENTES_MSG_GUARDADO", "Cliente guardado.", "Customer saved.");
            A(M, "CLIENTES_MSG_BAJA", "Cliente dado de baja.", "Customer deactivated.");
            A(M, "CLIENTES_MSG_RENAPER_SIN_DNI", "Ingresá el DNI para consultar.", "Enter the ID number to check.");
            A(M, "CLIENTES_MSG_RENAPER_NO_ENCONTRADO", "El DNI no figura en el padrón.", "The ID number is not in the registry.");
            A(M, "CLIENTES_MSG_RENAPER_FALLECIDO", "El titular figura como fallecido.", "The holder is registered as deceased.");
            A(M, "CLIENTES_MSG_RENAPER_VERIFICADO", "Identidad verificada.", "Identity verified.");
            A(M, "CLIENTES_MSG_RENAPER_NO_DISPONIBLE", "El servicio de consulta no está disponible.", "The lookup service is not available.");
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
            A(M, "VEHICULOS_VACIO", "Sin vehiculos para este cliente.", "No vehicles for this customer.");
            A(M, "VEHICULOS_TIT_NUEVO", "Nuevo vehículo", "New vehicle");
            A(M, "VEHICULOS_TIT_EDITAR", "Editar vehiculo #{0}", "Edit vehicle #{0}");
            A(M, "VEHICULOS_LBL_MARCA", "Marca", "Make");
            A(M, "VEHICULOS_LBL_MODELO", "Modelo", "Model");
            A(M, "VEHICULOS_LBL_ANIO", "Anio de fabricacion", "Year of manufacture");
            A(M, "VEHICULOS_LBL_MOTOR", "Numero de motor", "Engine number");
            A(M, "VEHICULOS_LBL_CHASIS", "Numero de chasis", "Chassis number");
            A(M, "VEHICULOS_LBL_VALOR_MERCADO", "Valor de mercado", "Market value");
            A(M, "VEHICULOS_VAL_PATENTE", "Patente requerida", "License plate is required");
            A(M, "VEHICULOS_VAL_PATENTE_FORMATO", "Patente inválida", "Invalid license plate");
            A(M, "VEHICULOS_VAL_MARCA", "Marca requerida", "Make is required");
            A(M, "VEHICULOS_VAL_MARCA_FORMATO", "Marca inválida", "Invalid make");
            A(M, "VEHICULOS_VAL_MODELO", "Modelo requerido", "Model is required");
            A(M, "VEHICULOS_VAL_MODELO_FORMATO", "Modelo inválido", "Invalid model");
            A(M, "VEHICULOS_VAL_ANIO", "Anio requerido", "Year is required");
            A(M, "VEHICULOS_VAL_ANIO_RANGO", "Anio fuera de rango (1950 al proximo)", "Year out of range (1950 to next year)");
            A(M, "VEHICULOS_VAL_MOTOR_FORMATO", "Motor inválido", "Invalid engine number");
            A(M, "VEHICULOS_VAL_CHASIS_FORMATO", "Chasis inválido", "Invalid chassis number");
            A(M, "VEHICULOS_VAL_VALOR", "Valor de mercado requerido", "Market value is required");
            A(M, "VEHICULOS_VAL_VALOR_NUMERO", "Debe ser un numero valido", "Must be a valid number");
            A(M, "VEHICULOS_VAL_VALOR_MAYOR", "Debe ser mayor a 0", "Must be greater than 0");
            A(M, "VEHICULOS_MSG_GUARDADO", "Vehiculo guardado.", "Vehicle saved.");
            A(M, "VEHICULOS_MSG_BAJA", "Vehiculo dado de baja.", "Vehicle deactivated.");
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
            A(M, "POLIZAS_COL_NUMERO", "Numero", "Number");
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
            A(M, "POLIZADETALLE_TIT", "Detalle de Póliza", "Policy details");
            A(M, "POLIZADETALLE_LBL_POLIZA", "Póliza", "Policy");
            A(M, "POLIZADETALLE_LBL_INFORMACION", "Información", "Information");
            A(M, "POLIZADETALLE_COL_COBERTURA", "Cobertura", "Coverage");
            A(M, "POLIZADETALLE_COL_VIGENCIA", "Vigencia", "Term");
            A(M, "POLIZADETALLE_COL_VEHICULO", "Vehiculo", "Vehicle");
            A(M, "POLIZADETALLE_LBL_VEH_ACTIVO", "ACTIVO", "ACTIVE");
            A(M, "POLIZADETALLE_LBL_VEH_BAJA", "BAJA {0}", "REMOVED {0}");
            A(M, "POLIZADETALLE_BTN_BAJA_VEH", "Dar de baja", "Remove");
            A(M, "POLIZADETALLE_CONFIRMAR_BAJA_VEH", "Dar de baja este vehiculo de la flota?", "Remove this vehicle from the fleet?");
            A(M, "POLIZADETALLE_LBL_DOCUMENTO", "Documento", "Document");
            A(M, "POLIZADETALLE_BTN_PDF", "Descargar PDF", "Download PDF");
            A(M, "POLIZADETALLE_END_SUSPENDER", "Suspender / Reactivar", "Suspend / Reactivate");
            A(M, "POLIZADETALLE_LBL_MOTIVO_SUSP", "Motivo (suspensión)", "Reason (suspension)");
            A(M, "POLIZADETALLE_VAL_MOTIVO", "Indicá el motivo", "Enter the reason");
            A(M, "POLIZADETALLE_BTN_SUSPENDER", "Suspender", "Suspend");
            A(M, "POLIZADETALLE_BTN_REACTIVAR", "Reactivar", "Reactivate");
            A(M, "POLIZADETALLE_BTN_CAMBIAR_COB", "Cambiar cobertura", "Change coverage");
            A(M, "POLIZADETALLE_VAL_COBERTURA", "Seleccioná una cobertura", "Select a coverage");
            A(M, "POLIZADETALLE_BTN_RENOVAR", "Renovar", "Renew");
            A(M, "POLIZADETALLE_LBL_MESES", "Meses adicionales", "Additional months");
            A(M, "POLIZADETALLE_VAL_MESES", "Ingresá los meses", "Enter the months");
            A(M, "POLIZADETALLE_VAL_MESES_RANGO", "Entre 1 y 60 meses", "Between 1 and 60 months");
            A(M, "POLIZADETALLE_END_ALTA_VEH", "Alta de vehículo en flota", "Add vehicle to fleet");
            A(M, "POLIZADETALLE_VAL_VEHICULO", "Seleccioná un vehículo", "Select a vehicle");
            A(M, "POLIZADETALLE_LBL_PRIMA_VEH", "Prima del vehículo", "Vehicle premium");
            A(M, "POLIZADETALLE_VAL_PRIMA", "Ingresá la prima", "Enter the premium");
            A(M, "POLIZADETALLE_VAL_PRIMA_NUMERO", "Debe ser un número válido", "Must be a valid number");
            A(M, "POLIZADETALLE_BTN_AGREGAR_VEH", "Agregar vehículo", "Add vehicle");
            A(M, "POLIZADETALLE_BTN_CANCELAR_POL", "Cancelar póliza", "Cancel policy");
            A(M, "POLIZADETALLE_LBL_MOTIVO_CANC", "Motivo (obligatorio)", "Reason (required)");
            A(M, "POLIZADETALLE_CONFIRMAR_CANCELAR", "Confirma cancelar definitivamente esta poliza?", "Permanently cancel this policy?");
            A(M, "POLIZADETALLE_LBL_VERSIONES", "Historial de versiones", "Version history");
            A(M, "POLIZADETALLE_COL_REV", "Rev", "Rev");
            A(M, "POLIZADETALLE_COL_ENDOSO", "Endoso", "Endorsement");
            A(M, "POLIZADETALLE_COL_AJUSTE", "Ajuste", "Adjustment");
            A(M, "POLIZADETALLE_COL_MOTIVO", "Motivo", "Reason");
            A(M, "POLIZADETALLE_VERSIONES_VACIO", "Sin versiones.", "No versions.");
            A(M, "POLIZADETALLE_LBL_ENDOSOS", "Historial de endosos", "Endorsement history");
            A(M, "POLIZADETALLE_COL_ANTES", "Antes", "Before");
            A(M, "POLIZADETALLE_COL_DESPUES", "Despues", "After");
            A(M, "POLIZADETALLE_COL_REVERTIDO", "Revertido", "Reverted");
            A(M, "POLIZADETALLE_ENDOSOS_VACIO", "Sin endosos registrados.", "No endorsements recorded.");
            A(M, "POLIZADETALLE_MSG_VEH_BAJA", "Vehiculo dado de baja en la poliza.", "Vehicle removed from the policy.");
            A(M, "POLIZADETALLE_MSG_SUSPENDIDA", "Poliza suspendida.", "Policy suspended.");
            A(M, "POLIZADETALLE_MSG_REACTIVADA", "Poliza reactivada.", "Policy reactivated.");
            A(M, "POLIZADETALLE_MSG_CANCELADA", "Poliza cancelada.", "Policy cancelled.");
            A(M, "POLIZADETALLE_MSG_RENOVADA", "Poliza renovada por {0} meses.", "Policy renewed for {0} months.");
            A(M, "POLIZADETALLE_MSG_COB_CAMBIADA", "Cobertura cambiada y prima recalculada.", "Coverage changed and premium recalculated.");
            A(M, "POLIZADETALLE_MSG_VEH_AGREGADO", "Vehiculo agregado a la poliza.", "Vehicle added to the policy.");
            A(M, "POLIZADETALLE_MSG_SIN_PERMISO", "No tiene permiso para realizar endosos.", "You do not have permission to make endorsements.");
        }

        private static void Cotizar()
        {
            const string M = "COTIZAR";
            A(M, "COTIZAR_TIT", "Cotizar", "Quote");
            A(M, "COTIZAR_LBL_DATOS", "Datos", "Details");
            A(M, "COTIZAR_LBL_SELECCIONE", "-- Seleccione --", "-- Select --");
            A(M, "COTIZAR_VAL_CLIENTE", "Seleccione un cliente", "Select a customer");
            A(M, "COTIZAR_VAL_PRODUCTO", "Seleccione un producto", "Select a product");
            A(M, "COTIZAR_LBL_COBERTURA", "Tipo de cobertura", "Coverage type");
            A(M, "COTIZAR_VAL_COBERTURA", "Seleccione una cobertura", "Select a coverage");
            A(M, "COTIZAR_LBL_VIGENCIA", "Vigencia (meses)", "Term (months)");
            A(M, "COTIZAR_LBL_MESES", "{0} meses", "{0} months");
            A(M, "COTIZAR_LBL_VEHICULOS", "Vehiculos a asegurar (flota)", "Vehicles to insure (fleet)");
            A(M, "COTIZAR_LBL_SIN_VEHICULOS", "Este cliente no tiene vehiculos cargados.", "This customer has no vehicles registered.");
            A(M, "COTIZAR_BTN_CARGAR_VEHICULOS", "Cargar vehiculos", "Add vehicles");
            A(M, "COTIZAR_VAL_VEHICULOS", "Seleccione al menos un vehículo", "Select at least one vehicle");
            A(M, "COTIZAR_LBL_DESCUENTOS", "Descuentos a aplicar (opcional)", "Discounts to apply (optional)");
            A(M, "COTIZAR_LBL_ESCALONADO", "escalonado {0}%/{1}%", "tiered {0}%/{1}%");
            A(M, "COTIZAR_BTN_CALCULAR", "Calcular cotización", "Calculate quote");
            A(M, "COTIZAR_LBL_DETALLE_VEH", "Detalle por vehiculo", "Breakdown by vehicle");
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
            A(M, "COTIZAR_LBL_PRIMA_FINAL", "Prima final", "Final premium");
            A(M, "COTIZAR_BTN_EMITIR", "Emitir póliza desde esta cotización", "Issue policy from this quote");
        }
    }
}
