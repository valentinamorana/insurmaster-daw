  
**UNIVERSIDAD ABIERTA INTERAMERICANA**

Facultad de Tecnología Informática

**TRABAJO PRÁCTICO FINAL**

**InsurMaster**

*Sistema de Gestión Digital de Productos de Seguros*

| Materia | Metodologías y Desarrollos Web |
| :---: | :---: |
| **Docente** | Ing. Claudio Milio |
| **Sede** | Centro | Comisión: 4A | Turno: Noche |

| Alumnos | Agustín Tamae Nakazato Ignacio Garcia Gimenez Valentina Morana |
| :---: | :---: |
| **Año** | 2026 |
| **Fecha de entrega** | 01 de Junio de 2026 |

**ÍNDICE DE CONTENIDOS**

[1\. PRIMERA ENTREGA](#heading=)

[1.1 Descripción del Negocio](#heading=)

[1.1.1 Propósito del Sistema](#heading=)

[1.1.2 Objetivos](#heading=)

[1.1.3 Impacto Esperado](#heading=)

[1.1.4 Gestiones Organizacionales](#heading=)

[1.1.5 Roles del Sistema](#heading=)

[1.2 Diseño de Pantallas](#heading=)

[1.2.1 Principios MDI Aplicados en la Arquitectura Web](#heading=)

[1.2.2 Estructura General de la Interfaz](#heading=)

[1.2.3 Tabla de Módulos y Pantallas por Rol](#heading=)

[1.2.4 Descripción Funcional de Pantallas Principales](#heading=)

[1.3 Políticas de Programación](#heading=)

[1.3.1 Nomenclatura y Convenciones](#heading=)

[1.3.2 Equivalencia de Nomenclatura de Capas](#heading=)

[1.3.3 Separación por Capas](#heading=)

[1.3.4 Principios SOLID Aplicados](#heading=)

[1.3.5 Normalización de Base de Datos — Tercera Forma Normal (3FN)](#heading=)

[1.4 Estrategia para Evitar Intrusos](#heading=)

[1.4.1 Autenticación](#heading=)

[1.4.2 Autorización](#heading=)

[1.4.3 Seguridad de Red](#heading=)

[1.4.4 Seguridad en Base de Datos](#heading=)

[1.4.5 Auditoría y Bitácora](#heading=)

[1.4.6 Seguridad Física y Lógica](#heading=)

[1.5 Nivel de Seguridad de Contraseñas](#heading=)

[1.5.1 Requisitos de Contraseñas](#heading=)

[1.5.2 PBKDF2 vs SHA-256 simple — Decisión de Diseño](#heading=)

[1.5.3 Funcionamiento de PBKDF2 con Sal — Flujo Paso a Paso](#heading=)

[1.6 Capas del Sistema y Patrones de Diseño](#heading=)

[1.6.1 Arquitectura N-Capas](#heading=)

[1.6.2 GUI — Capa de Presentación (CotizadorSeguros.GUI)](#heading=)

[1.6.3 BO — Capa de Negocio (CotizadorSeguros.BO)](#heading=)

[1.6.4 DAL — Capa de Acceso a Datos (CotizadorSeguros.DAL)](#heading=)

[1.6.5 Entity — Capa de Entidades (CotizadorSeguros.Entity)](#heading=)

[1.6.6 DB — Base de Datos (SQL Server)](#heading=)

[1.6.7 Patrones de Diseño Utilizados](#heading=)

[1.7 Encriptación](#heading=)

[1.7.1 Contraseñas: Hash PBKDF2](#heading=)

[1.7.2 Datos Sensibles: Cifrado en el Motor de Base de Datos](#heading=)

[1.7.3 Descifrado desde SQL](#heading=)

[1.7.4 Búsqueda y Unicidad del DNI](#heading=)

[1.8 Diagrama de Clases](#heading=)

[1.8.1 Clases Principales y Relaciones](#heading=)

[1.9 Diagrama Entidad-Relación (DER)](#heading=)

[1.9.1 Tablas del Sistema](#heading=)

[1.9.2 Relaciones y Cardinalidades](#heading=)

[1.10 Política de Backup y Restore](#heading=)

[1.10.1 Implementación](#heading=)

[1.10.2 Estrategia de Respaldo](#heading=)

[1.10.3 RTO y RPO](#heading=)

[1.10.4 Procedimiento de Restauración](#heading=)

[1.10.5 Scripts de Automatización](#heading=)

[1.11 Funcionamiento Conectado / Desconectado](#heading=)

[1.11.1 Modo Conectado (Online)](#heading=)

[1.11.2 Gestión de Transacciones](#heading=)

[1.11.3 Requisitos de Red](#heading=)

[1.11.4 Modo Offline](#heading=)

[1.12 Diagramas de Casos de Uso](#heading=)

[1.12.1 Actores del Sistema](#heading=)

[1.12.2 Caso de Uso: Login (CU-01)](#heading=)

[1.12.3 Caso de Uso: Emisión de Póliza (CU-05)](#heading=)

[1.12.4 Caso de Uso: Cotizar Seguro (CU-03)](#heading=)

[1.12.5 Caso de Uso: Reporte de Siniestro (CU-08)](#heading=)

[1.13 Dígitos Verificadores](#heading=)

[1.13.1 Propósito y Cobertura](#heading=)

[1.13.2 Implementación](#heading=)

[1.13.3 Verificación y Modo Mantenimiento](#heading=)

[2\. DOCUMENTACIÓN DEL SISTEMA](#heading=)

[2.1 Pantallas del Sistema](#heading=)

[Login.aspx — Autenticación](#heading=)

[Default.aspx — Dashboard / Inicio](#heading=)

[Clientes.aspx — Gestión de Clientes](#heading=)

[Vehiculos.aspx — Gestión de Vehículos](#heading=)

[Cotizar.aspx — Cotización de Seguros](#heading=)

[Polizas.aspx — Listado de Pólizas](#heading=)

[PolizaDetalle.aspx — Detalle y Gestión de Póliza](#heading=)

[Usuarios.aspx — Gestión de Usuarios](#heading=)

[Bitacora.aspx — Bitácora del Sistema](#heading=)

[Cotizaciones.aspx — Listado de Cotizaciones](#heading=)

[Familias.aspx — Gestión de Familias](#heading=)

[Patentes.aspx — Gestión de Patentes](#heading=)

[Idiomas.aspx — Idiomas y Traducciones](#heading=)

[BackupRestore.aspx — Backup y Restore](#heading=)

[Mantenimiento.aspx — Modo Mantenimiento](#heading=)

[Logout.aspx — Cierre de Sesión](#heading=)

[ErrorPage.aspx — Página de Error](#heading=)

[2.2 Login y Autenticación — Análisis Técnico](#heading=)

[2.2.1 Flujo Técnico de Autenticación](#heading=)

[2.2.2 Protección de Sesión](#heading=)

[2.2.3 Logout Seguro](#heading=)

[2.3 Bitácora del Sistema](#heading=)

[2.3.1 Eventos Registrados](#heading=)

[2.3.2 Estructura de la Tabla EventoBitacora](#heading=)

[2.3.3 Trazabilidad y Auditoría](#heading=)

[2.4 Base de Datos](#heading=)

[2.4.1 Motor y Configuración](#heading=)

[2.4.2 Catálogo Inicial (DatosSemilla)](#heading=)

[2.4.3 Integridad Referencial](#heading=)

[2.4.4 Índices de Rendimiento](#heading=)

[2.4.5 Mantenimiento](#heading=)

[2.5 Multiidioma — Patrón Observer](#heading=)

[2.6 Filtros y Paginación](#heading=)

[2.7 Servicio Web — Consulta de Identidad (RENAPER Simulado)](#heading=)

[2.8 Importación y Exportación XML](#heading=)

[2.9 Integración y Despliegue Continuo (CI/CD)](#heading=)

# **1\. PRIMERA ENTREGA**

## **1.1 Descripción del Negocio**

### **1.1.1 Propósito del Sistema**

InsurMaster es un sistema de información orientado a la gestión integral de seguros automotores. Su propósito fundamental es centralizar en una única plataforma web las operaciones de cotización, emisión, administración y seguimiento de pólizas de seguros para vehículos particulares, comerciales y motocicletas. El sistema está diseñado para ser utilizado por operadores, supervisores y personal de administración, permitiendo una gestión eficiente, trazable y segura de todos los procesos del negocio asegurador.

### **1.1.2 Objetivos**

Los objetivos del sistema InsurMaster son:

* Automatizar el proceso de cotización de seguros aplicando factores de riesgo paramétricos según edad del cliente, zona geográfica, tipo y antigüedad del vehículo.

* Gestionar el ciclo de vida completo de las pólizas: emisión, activación, suspensión, renovación, cambio de cobertura y cancelación mediante un sistema de endosos.

* Administrar carteras de clientes con sus vehículos, incluyendo validaciones de antecedentes y cálculo de perfiles de riesgo.

* Controlar el acceso al sistema mediante autenticación robusta con hashing PBKDF2 (HMAC-SHA256), control de intentos fallidos y bloqueo automático.

* Proteger los datos sensibles cifrándolos en la base de datos y detectar cualquier modificación hecha por fuera de la aplicación mediante dígitos verificadores.

* Registrar de forma auditada toda operación del sistema a través de una bitácora de eventos persistente.

* Gestionar permisos granulares sobre funcionalidades mediante el patrón Composite de permisos y familias.

### 

### **1.1.3 Impacto Esperado**

La implementación de InsurMaster reduce significativamente los tiempos de emisión de pólizas. La trazabilidad total a través de la bitácora y el sistema de endosos permite responder a auditorías internas y externas. La parametrización de factores de riesgo y descuentos permite ajustar la estrategia comercial sin modificar el código fuente.

### **1.1.4 Gestiones Organizacionales**

| Proceso | Descripción | Módulo |
| ----- | ----- | ----- |
| Gestión de Clientes | Alta, modificación y consulta de asegurados con validación de DNI único | Clientes.aspx |
| Gestión de Vehículos | Registro de vehículos por patente con datos técnicos y valor asegurado | Vehiculos.aspx |
| Cotización | Cálculo automático de prima con factores de riesgo y descuentos parametrizables | Cotizar.aspx |
| Emisión de Pólizas | Conversión de cotización a póliza con generación de PDF | Polizas.aspx |
| Endosos | Modificaciones al estado de pólizas: activar, suspender, cancelar, renovar | PolizaDetalle.aspx |
| Gestión de Usuarios | ABM de usuarios con asignación de familias y patentes | Usuarios.aspx |
| Seguridad | ABM de familias (con familias anidadas) y de patentes | Familias.aspx / Patentes.aspx |
| Bitácora | Consulta de eventos auditados del sistema | Bitacora.aspx |
| Catálogos | Gestión de productos, coberturas, factores de riesgo y descuentos | Productos / Coberturas / FactoresRiesgo / Descuentos |
| Multiidioma | ABM de idiomas y traducciones | Idiomas.aspx |
| Respaldo e integridad | Backup y restore de la base; modo mantenimiento ante inconsistencias | BackupRestore.aspx / Mantenimiento.aspx |

### 

### **1.1.5 Roles del Sistema**

Los roles son familias de sistema sembradas por DatosSemilla.cs al primer arranque:

| Rol (familia) | Patentes asignadas | Descripción |
| ----- | ----- | ----- |
| Administrador | Todas las patentes salvo WEBMASTER, BLOQUEAR\_USUARIO y GESTIONAR\_INCIDENCIAS (19) | Acceso total a la operación y a la administración: usuarios, familias, patentes, catálogos, idiomas, asistente de ayuda, reportes, siniestros, pagos y bitácora. |
| Supervisor | ABM\_CLIENTE, ABM\_VEHICULO, COTIZAR, EMITIR\_POLIZA, ENDOSAR\_POLIZA, DENUNCIAR\_SINIESTRO, RESOLVER\_SINIESTRO, REGISTRAR\_PAGO, VER\_REPORTES (9) | Operaciones completas de negocio incluyendo endosos, resolución de siniestros y reportes. No gestiona usuarios ni catálogos. |
| Operador | ABM\_CLIENTE, ABM\_VEHICULO, COTIZAR, EMITIR\_POLIZA, DENUNCIAR\_SINIESTRO, REGISTRAR\_PAGO (6) | Gestión de clientes, vehículos, cotización, emisión, denuncia de siniestros y cobro de cuotas. Sin acceso a endosos ni administración. |
| Webmaster | WEBMASTER, VER\_BITACORA, BLOQUEAR\_USUARIO, GESTIONAR\_INCIDENCIAS (4) | Backup y restore de la base, consulta de bitácora, bloqueo de usuarios e IP, sesiones activas, incidencias, configuración y acceso de emergencia cuando la integridad está comprometida (modo mantenimiento). |

Las 22 patentes definidas en el sistema son:

| ABM\_CLIENTE | Administración de clientes (alta, modificación, baja) |
| :---- | :---- |
| **ABM\_VEHICULO** | Administración de vehículos |
| **COTIZAR** | Realizar cotizaciones de seguros |
| **EMITIR\_POLIZA** | Emitir pólizas desde cotizaciones |
| **ENDOSAR\_POLIZA** | Realizar endosos sobre pólizas vigentes |
| **ABM\_COBERTURA** | Administración de tipos de cobertura |
| **ABM\_FACTOR** | Administración de factores de riesgo |
| **ABM\_PRODUCTO** | Administración de productos de seguro |
| **ABM\_DESCUENTO** | Administración de descuentos |
| **ABM\_USUARIO** | Administración de usuarios del sistema |
| **ABM\_FAMILIA** | Administración de familias |
| **ABM\_PATENTE** | Administración de patentes |
| **ABM\_IDIOMA** | Administración de idiomas y traducciones |
| **VER\_BITACORA** | Consulta de la bitácora del sistema |
| **WEBMASTER** | Acceso de emergencia con bypass de la verificación de dígitos verificadores; backup y restore |
| **BLOQUEAR\_USUARIO** | Bloqueo y desbloqueo de usuarios e IP, intentos de login y sesiones activas |
| **ABM\_CHATBOT** | Administración de las respuestas del asistente de ayuda |
| **GESTIONAR\_INCIDENCIAS** | Gestión de incidencias |
| **VER\_REPORTES** | Reportes de gestión |
| **DENUNCIAR\_SINIESTRO** | Denuncia de siniestros |
| **RESOLVER\_SINIESTRO** | Evaluación, aprobación, rechazo y pago de siniestros |
| **REGISTRAR\_PAGO** | Registro de pagos de cuotas |

## 

## **1.2 Diseño de Pantallas**

### **1.2.1 Principios MDI Aplicados en la Arquitectura Web**

InsurMaster es una aplicación web ASP.NET WebForms que aplica los conceptos del paradigma MDI (Multiple Document Interface) adaptados al contexto web mediante una Master Page (Site.Master) como 'ventana madre'. Esta actúa como contenedor unificado que provee la barra de navegación, el menú lateral con accesos a módulos según permisos, el encabezado con datos del usuario logueado y el pie de página. Cada página .aspx representa una 'ventana hija' que se renderiza dentro del ContentPlaceHolder de la Master Page.

### **1.2.2 Estructura General de la Interfaz**

La interfaz cuenta con tres zonas principales:

* Encabezado: logo, usuario activo y botón de logout.

* Navegación: menú filtrado por patentes mediante UsuarioTienePatente(), selector de idioma.

* Contenido central: formulario de cada módulo.

### 

### **1.2.3 Tabla de Módulos y Pantallas por Rol**

El acceso se controla del lado del servidor: cada página hereda de PaginaSegura y declara las patentes que la habilitan (alcanza con tener una). Conocer la URL no da acceso.

| Pantalla | Archivo | Patente requerida | Administrador | Supervisor | Operador | Webmaster |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| Login | Login.aspx | — | ✓ | ✓ | ✓ | ✓ |
| Dashboard | Default.aspx | — (sesión activa) | ✓ | ✓ | ✓ | ✓ |
| Clientes | Clientes.aspx | ABM\_CLIENTE | ✓ | ✓ | ✓ | ✗ |
| Vehículos | Vehiculos.aspx | ABM\_VEHICULO | ✓ | ✓ | ✓ | ✗ |
| Cotización | Cotizar.aspx | COTIZAR | ✓ | ✓ | ✓ | ✗ |
| Cotizaciones (listado) | Cotizaciones.aspx | COTIZAR | ✓ | ✓ | ✓ | ✗ |
| Pólizas (listado) | Polizas.aspx | EMITIR\_POLIZA o ENDOSAR\_POLIZA | ✓ | ✓ | ✓ | ✗ |
| Detalle de Póliza | PolizaDetalle.aspx | EMITIR\_POLIZA o ENDOSAR\_POLIZA | ✓ | ✓ | Solo lectura | ✗ |
| Endosos | PolizaDetalle.aspx | ENDOSAR\_POLIZA | ✓ | ✓ | ✗ | ✗ |
| Usuarios | Usuarios.aspx | ABM\_USUARIO | ✓ | ✗ | ✗ | ✗ |
| Familias | Familias.aspx | ABM\_FAMILIA | ✓ | ✗ | ✗ | ✗ |
| Patentes | Patentes.aspx | ABM\_PATENTE | ✓ | ✗ | ✗ | ✗ |
| Productos | Productos.aspx | ABM\_PRODUCTO | ✓ | ✗ | ✗ | ✗ |
| Coberturas | Coberturas.aspx | ABM\_COBERTURA | ✓ | ✗ | ✗ | ✗ |
| Factores de Riesgo | FactoresRiesgo.aspx | ABM\_FACTOR | ✓ | ✗ | ✗ | ✗ |
| Descuentos | Descuentos.aspx | ABM\_DESCUENTO | ✓ | ✗ | ✗ | ✗ |
| Idiomas | Idiomas.aspx | ABM\_IDIOMA | ✓ | ✗ | ✗ | ✗ |
| Bitácora | Bitacora.aspx | VER\_BITACORA | ✓ | ✗ | ✗ | ✓ |
| Backup y Restore | BackupRestore.aspx | WEBMASTER | ✗ | ✗ | ✗ | ✓ |
| Mantenimiento | Mantenimiento.aspx | Webmaster, solo con la integridad comprometida | ✗ | ✗ | ✗ | ✓ |
| Logout | Logout.aspx | — | ✓ | ✓ | ✓ | ✓ |
| Error | ErrorPage.aspx | — | ✓ | ✓ | ✓ | ✓ |

### 

### **1.2.4 Descripción Funcional de Pantallas Principales**

* Default.aspx: Inicio post-login con resumen de pólizas vigentes y accesos rápidos.

* Clientes.aspx: ABM de clientes. Búsqueda por apellido/nombre/DNI/email y filtro por validado, con paginación. Consulta de identidad al servicio RENAPER. Exportación e importación XML. Baja lógica (Activo=false).

* Cotizar.aspx: Wizard multi-paso. Selección de cliente, vehículos (hasta 20), producto, cobertura y descuentos. Muestra prima calculada antes de confirmar.

* Polizas.aspx: Grilla con filtros por estado. Botón emitir desde cotización. Descarga PDF de póliza.

* PolizaDetalle.aspx: Vista completa con historial de endosos. Botones contextuales según estado: Activar, Suspender, Cancelar, Renovar, Cambiar Cobertura.

* Todas las pantallas de listado tienen una barra de filtros (texto libre y combos por estado/tipo) y paginación de GridView (ver sección 2.6).

## **1.3 Políticas de Programación**

### **1.3.1 Nomenclatura y Convenciones**

| Elemento | Convención | Ejemplo |
| ----- | ----- | ----- |
| Clases | PascalCase | BO\_Cotizacion, DAL\_Cliente, PolizaFactory |
| Interfaces | I \+ PascalCase | ICalculadorDescuento, IPolizaCommand, IAuditable |
| Métodos públicos | PascalCase | Login(), Emitir(), CambiarPassword() |
| Variables locales | camelCase | primaBase, factorTotal, cotizacion |
| Campos privados | \_camelCase | \_dal, \_dalCliente, \_transaccion |
| Constantes | PascalCase | DescuentoMaximoPorcentaje, PrimaMinimaPorVehiculo |
| Enumeraciones | PascalCase | EstadoPoliza, TipoFactor, TipoEndoso |
| Parámetros SQL | @NombreParam | @Id, @NombreUsuario, @Estado |
| Namespaces | Empresa.Capa | CotizadorSeguros.BO, CotizadorSeguros.DAL |

### 

### **1.3.2 Equivalencia de Nomenclatura de Capas**

| Nombre en consigna | Nombre en proyecto | Proyecto Visual Studio |
| ----- | ----- | ----- |
| GUI (Graphic User Interface) | GUI | CotizadorSeguros.GUI |
| BLL (Business Logic Layer) | BO (Business Objects) | CotizadorSeguros.BO |
| DAL (Data Access Layer) | DAL | CotizadorSeguros.DAL |
| BE (Business Entities) | Entity | CotizadorSeguros.Entity |
| DB (Database) | SQL Server | Base de datos CotizadorSeguros |

### 

### **1.3.3 Separación por Capas**

El sistema implementa arquitectura N-Capas con separación estricta. Cada capa se compila como proyecto independiente. La GUI referencia a BO; BO referencia a DAL y Entity; DAL referencia a Entity. Ninguna capa inferior conoce a las superiores.

### 

### **1.3.4 Principios SOLID Aplicados**

* SRP: Cada clase tiene una única responsabilidad. BO\_Cotizacion solo gestiona cotizaciones; BO\_Bitacora solo registra eventos; BaseDAL solo maneja infraestructura de acceso a datos.

* OCP: El sistema de descuentos está abierto para extensión (nuevas implementaciones de ICalculadorDescuento) sin modificar el motor de cotización.

* LSP: Patente y Familia derivan de Componente y son intercambiables donde se requiere un Componente, manteniendo el contrato de TienePatente().

* ISP: IAuditable define solo campos de auditoría. ICalculadorDescuento define solo el contrato de cálculo. IPolizaCommand define solo ejecución/reversión de endosos.

* DIP: BO\_Cotizacion depende de ICalculadorDescuento; BO\_Poliza depende de IPolizaCommand. Los comportamientos variables se resuelven contra abstracciones, no implementaciones concretas.

### 

### **1.3.5 Normalización de Base de Datos — Tercera Forma Normal (3FN)**

* 1FN: Todas las tablas tienen PK definida. No hay grupos repetitivos. Los vehículos de una póliza están en PolizaVehiculo, no como columnas repetidas en Poliza.

* 2FN: Todos los atributos no clave dependen de la clave completa. En CotizacionVehiculo, los factores dependen del par (CotizacionId, VehiculoId).

* 3FN: Sin dependencias transitivas. Los datos del Cliente no se repiten en Cotizacion: se referencia por ClienteId. Los datos del Producto no se repiten en Poliza.

## 

## **1.4 Estrategia para Evitar Intrusos**

### **1.4.1 Autenticación**

BO\_Usuario.IniciarSesion() valida credenciales comparando la contraseña ingresada contra el hash PBKDF2 almacenado con Hashing.Verificar(), que compara en tiempo constante. Tras 3 intentos incorrectos, la cuenta queda bloqueada (Bloqueado \= true). Solo un usuario con la patente ABM\_USUARIO puede desbloquearla mediante BO\_Usuario.Desbloquear(). Antes de validar la contraseña, el login verifica la integridad de la base (sección 1.13): si está comprometida, solo entra el Webmaster y el resto recibe el mensaje genérico "El sistema no está disponible en este momento", que no revela la causa.

### 

### **1.4.2 Autorización**

Después del login, el sistema verifica permisos mediante el patrón Composite. Cada página hereda de PaginaSegura, que en OnInit exige al menos una de las patentes que la página declara (PatentesRequeridas); el menú de la Master Page usa UsuarioTienePatente(string codigo). Los componentes del usuario se guardan en la sesión (SesionSeguridad) para no consultar la BD en cada request; un contador de versión (VersionSeguridad) hace que la sesión se recargue sola cuando cambia el árbol de seguridad, así un cambio de permisos impacta sin volver a loguearse.

### 

### **1.4.3 Seguridad de Red**

El sistema publicado opera sobre HTTPS. La cadena de conexión a SQL Server está encapsulada en la capa de acceso a datos (BaseDAL), no en Web.config, según lo pedido por la cátedra.

### 

### **1.4.4 Seguridad en Base de Datos**

Las contraseñas se almacenan exclusivamente como hashes PBKDF2 con sal por usuario. Los datos sensibles se guardan cifrados por el propio motor con una clave AES-256 (sección 1.7). Todas las tablas tienen dígitos verificadores que detectan modificaciones hechas por fuera de la aplicación (sección 1.13). Todos los accesos a la BD utilizan SqlParameter parametrizados, eliminando SQL Injection. Las constraints CHECK validan valores de enumeraciones a nivel de motor.

### 

### **1.4.5 Auditoría y Bitácora**

Toda operación significativa queda registrada en EventoBitacora. BO\_Bitacora es tolerante a fallos: si el insert falla, el error va a Trace.TraceError() sin interrumpir la operación principal. Se registran: LoginOk, LoginFail, Logout, Alta, Modificacion, Baja, Emision, Endoso, CambioPermiso y Sistema (migraciones e integridad). Cada evento incluye fecha, usuario, IP y descripción; la descripción y la IP se guardan cifradas y cada evento tiene su DVH.

### 

### **1.4.6 Seguridad Física y Lógica**

Bajas lógicas (Activo=false) en lugar de físicas preservan trazabilidad histórica. PaginaSegura verifica que haya una sesión activa (SesionSeguridad) en cada request, redirigiendo al Login ante cualquier acceso no autenticado.

## 

## **1.5 Nivel de Seguridad de Contraseñas**

### **1.5.1 Requisitos de Contraseñas**

| Requisito | Valor | Implementación |
| ----- | ----- | ----- |
| Longitud mínima | 8 caracteres | BO\_Usuario.ValidarPoliticaPassword() en el alta y en el cambio de contraseña |
| Complejidad | Al menos una mayúscula, una minúscula, un número y un carácter especial | BO\_Usuario.ValidarPoliticaPassword() |
| Almacenamiento | Hash PBKDF2 con sal aleatoria por usuario | Hashing.Calcular(password) — HMAC-SHA256, 100.000 iteraciones, sal de 16 bytes, hash de 32 bytes |
| Verificación | Hashing.Verificar() | Comparación en tiempo constante, resistente a timing attacks |
| Bloqueo por intentos | 3 intentos fallidos | IntentosFallidos \>= 3 → Bloqueado \= true, persiste en BD |
| Desbloqueo | Usuario con patente ABM\_USUARIO | BO\_Usuario.Desbloquear() desde Usuarios.aspx |
| Cambio de contraseña | Desde el ABM de usuarios | BO\_Usuario, con la misma política; registrado en Bitácora |

### 

### **1.5.2 PBKDF2 vs SHA-256 simple — Decisión de Diseño**

La consigna de la materia hace referencia al uso de SHA-256 para las contraseñas. En InsurMaster se usa SHA-256, pero dentro del algoritmo PBKDF2 (Rfc2898DeriveBytes con HMAC-SHA256) y no como una sola pasada, por las siguientes razones técnicas:

* SHA-256 de una sola pasada es un hash genérico diseñado para ser rápido. Un hardware moderno calcula miles de millones por segundo, lo que lo hace vulnerable a fuerza bruta y diccionario.

* PBKDF2 aplica HMAC-SHA256 100.000 veces por contraseña. Eso hace cada intento deliberadamente costoso para un atacante, sin impacto perceptible en un login legítimo.

* Cada usuario tiene una sal aleatoria de 16 bytes, generada con RandomNumberGenerator. Dos usuarios con la misma contraseña tienen hashes distintos y las rainbow tables no sirven.

* PBKDF2 está incluido en .NET Framework (no requiere librerías externas) y es una de las opciones recomendadas por OWASP y NIST para almacenar contraseñas.

Hashing.Verificar() también acepta el formato legado de SHA-256 con sal ("\<sal-hex\>:\<hash-hex\>") para no invalidar hashes ya almacenados; todas las altas y cambios de contraseña generan el formato PBKDF2.

### 

### **1.5.3 Funcionamiento de PBKDF2 con Sal — Flujo Paso a Paso**

**Paso 1:** Se genera una sal aleatoria de 16 bytes con RandomNumberGenerator.

**Paso 2:** Rfc2898DeriveBytes deriva 32 bytes a partir de la contraseña y la sal, aplicando HMAC-SHA256 100.000 veces.

**Paso 3:** Se arma el texto "pbkdf2:\<iteraciones\>:\<sal-hex\>:\<hash-hex\>", que guarda junto al hash los parámetros necesarios para verificarlo.

**Paso 4:** Ese texto se almacena en Usuario.PasswordHash.

| Operación | Código C\# | Resultado |
| ----- | ----- | ----- |
| Alta de usuario | Hashing.Calcular(password) | "pbkdf2:100000:\<sal\>:\<hash\>" |
| Login exitoso | Hashing.Verificar(password, hash) | true → sesión iniciada |
| Login fallido | Hashing.Verificar(incorrecta, hash) | false → IntentosFallidos++ |
| Cambio de contraseña | Hashing.Calcular(nueva) | Nueva sal y nuevo hash, distintos al anterior |

## 

## **1.6 Capas del Sistema y Patrones de Diseño**

### **1.6.1 Arquitectura N-Capas**

InsurMaster implementa arquitectura N-Capas estricta organizada en cuatro proyectos independientes más el proyecto de presentación web.

### 

### **1.6.2 GUI — Capa de Presentación (CotizadorSeguros.GUI)**

Responsabilidades: Capturar entrada del usuario, invocar BO, presentar resultados, gestionar sesión web.

Tecnología: ASP.NET WebForms sobre .NET Framework 4.8. Páginas: Login, Default, Clientes, Vehiculos, Cotizar, Cotizaciones, Polizas, PolizaDetalle, Usuarios, Familias, Patentes, Productos, Coberturas, FactoresRiesgo, Descuentos, Idiomas, Bitacora, BackupRestore, Mantenimiento, ErrorPage, Logout; Site (Master Page). Servicio web: RenaperService.asmx.

Clases base: PaginaTraducible (observer del idioma, sección 2.5) y PaginaSegura (hereda de PaginaTraducible y exige las patentes de la página). SesionSeguridad centraliza el acceso a la sesión.

La GUI no contiene lógica de negocio ni accede directamente a la BD. Toda operación se delega a la capa BO. La sesión almacena el id y nombre del usuario, sus componentes de seguridad y el idioma elegido.

### 

### **1.6.3 BO — Capa de Negocio (CotizadorSeguros.BO)**

Responsabilidades: Implementar reglas de negocio, coordinar flujos, aplicar validaciones de dominio y garantizar consistencia.

Clases principales: BO\_Usuario, BO\_Cliente, BO\_Cotizacion, BO\_Poliza, BO\_Producto, BO\_TipoCobertura, BO\_FactorRiesgo, BO\_Descuento, BO\_Vehiculo, BO\_Patente, BO\_Idioma, BO\_Bitacora, BO\_Backup, BO\_Restore, VerificadorIntegridad, Hashing, SujetoIdioma, Auditoria, DatosSemilla, TraduccionesSemilla, ClienteXml.

Subcarpetas: Builders/ (CotizacionBuilder, PolizaBuilder, VehiculoBuilder), Descuentos/ (ICalculadorDescuento \+ 3 implementaciones \+ Factory), Endosos/ (IPolizaCommand \+ 7 comandos \+ PolizaCommandInvoker), Factories/ (PolizaFactory), Documentos/ (GeneradorPdfPoliza).

### 

### **1.6.4 DAL — Capa de Acceso a Datos (CotizadorSeguros.DAL)**

Responsabilidades: Abstraer el acceso a SQL Server, traducir entre objetos y filas, gestionar transacciones.

Clase base: BaseDAL (abstracta). Provee Leer(), Escribir(), EscribirEscalar(), IniciarTransaccion(), Confirmar(), Deshacer(); encapsula la cadena de conexión; y ofrece los helpers de cifrado (Cifrar, Descifrar) y de sellado de dígitos verificadores (EscribirSellado). Clases concretas: DAL\_Usuario, DAL\_Cliente, DAL\_Vehiculo, DAL\_Cotizacion, DAL\_Poliza, DAL\_PolizaVersion, DAL\_EndosoPoliza, DAL\_Bitacora, DAL\_Producto, DAL\_TipoCobertura, DAL\_FactorRiesgo, DAL\_Descuento, DAL\_Patente, DAL\_Idioma, DAL\_Traduccion, DAL\_DigitoVerificador, DAL\_Backup, DAL\_Restore. Complementos: UnidadDeTrabajo (transacción compartida entre varios DAL), DigitoVerificadorFila (DVH genérico) y DAL\_MigracionCifrado (migración de la base existente).

Todo acceso a BD usa SqlParameter (sin concatenación de strings), eliminando SQL Injection.

### 

### **1.6.5 Entity — Capa de Entidades (CotizadorSeguros.Entity)**

Responsabilidades: Definir los objetos de dominio (POCOs) que circulan entre todas las capas. Esta capa no tiene dependencias hacia ninguna otra.

Entidades: Usuario, Cliente, Vehiculo, Cotizacion, CotizacionVehiculo, CotizacionDescuento, FactorRiesgoCliente, Poliza, PolizaVehiculo, PolizaVersion, EndosoPoliza, Producto, TipoCobertura, FactorRiesgo, Descuento, Componente (abstracta), Patente, Familia, FamiliaHijo, UsuarioComponente, EventoBitacora, Idioma, Traduccion, BackupInfo, ResultadoAcceso.

Interfaces: IAuditable. Enums: EstadoPoliza, EstadoCotizacion, TipoFactor, TipoDescuento, TipoEndoso, CategoriaCobertura, TipoEventoBitacora, SeveridadBitacora. Excepciones: ExcepcionLogin, ExcepcionNegocio, ExcepcionEstadoPoliza, ExcepcionEndoso.

### 

### **1.6.6 DB — Base de Datos (SQL Server)**

Base de datos CotizadorSeguros sobre SQL Server 2019+ (en producción, Azure SQL Edge). Contiene 36 tablas, 2 vistas (VW\_ClienteCompleto, que devuelve los clientes descifrados, y VW\_PolizaActiva), las funciones dbo.fn\_HashDni y dbo.fn\_HashIp y múltiples índices de rendimiento. Integridad referencial completa con FOREIGN KEY. Constraints CHECK para enumeraciones. Defaults para campos de auditoría. Las claves de cifrado (Database Master Key, certificado CertInsurMaster y clave simétrica ClaveInsurMaster) viven en la propia base.

### 

### **1.6.7 Patrones de Diseño Utilizados**

Los cuatro patrones principales son Observer, Strategy, Command y Composite. Como complementarios se usan Builder (BO/Builders/), Factory (BO/Factories/), Unit of Work (DAL/UnidadDeTrabajo) y Layer Supertype (DAL/BaseDAL).

**Patrón 1 — OBSERVER (BO/SujetoIdioma.cs, GUI/PaginaTraducible.cs, Site.Master)**

El multiidioma implementa Observer. SujetoIdioma es el sujeto (IObservable\<Idioma\>): al cambiar el idioma guarda la elección en la sesión y notifica con OnNext a cada observer suscripto. PaginaTraducible, base de todas las páginas, y la Master Page son observers (IObserver\<Idioma\>): al ser notificados recorren sus controles y traducen los que llevan la clave data-i18n. Ver sección 2.5.

**Patrón 2 — STRATEGY (BO/Descuentos/)**

El cálculo de descuentos implementa Strategy. ICalculadorDescuento define el contrato (Calcular, EsAplicable, Descripcion). Estrategias concretas: DescuentoPorcentaje, DescuentoMontoFijo, DescuentoEscalonado. FactoryCalculadorDescuento instancia la estrategia correcta según el tipo del descuento. BO\_Cotizacion invoca calc.Calcular() sin conocer el tipo concreto.

Reglas de aplicabilidad evaluadas por la lógica Strategy:

| BUEN\_CONDUCTOR | Edad \>= 25, AntecedentesNegativos \= false, CantidadSiniestros \= 0 |
| :---- | :---- |
| **CLIENTE\_ANTIGUO** | (Hoy \- FechaCreacion) \>= 730 días (2 años en cartera) |
| **CLIENTE\_NUEVO** | (Hoy \- FechaCreacion) \< 180 días |
| **MULTIPLES\_VEH** | cantidadVehiculos \>= 3 |
| **PAGO\_ANUAL** | Siempre aplicable |
| **VEHICULO\_NUEVO** | Siempre aplicable |
| **VEHICULO\_ALARMA** | Siempre aplicable |
| **Cualquier otro código** | default: return true (siempre aplicable) |

Descuentos sembrados en base de datos por DatosSemilla.cs:

| Código en BD | Nombre | Tipo | Valor |
| ----- | ----- | ----- | ----- |
| PROMO\_BIENVENIDA | Promo Bienvenida | Porcentaje | 10% |
| MULTIPLE\_VEH | Descuento Flota | Porcentaje | 15% |
| FIDELIDAD | Cliente Fidelizado | Porcentaje | 5% |
| PROMO\_OTONO | Promo Otoño (monto fijo) | Monto Fijo | $5.000 |
| ESCALONADO\_PREMIUM | Escalonado Premium | Escalonado | 8% base / 4% extra sobre prima \> $100.000 — requiere aprobación |

**Patrón 3 — COMMAND (BO/Endosos/)**

Los endosos implementan Command. IPolizaCommand define Ejecutar(Poliza) y Deshacer(Poliza). Comandos concretos: ActivarPolizaCommand, SuspenderPolizaCommand, CancelarPolizaCommand, RenovarPolizaCommand, CambiarCoberturaCommand, AltaVehiculoFlotaCommand, BajaVehiculoFlotaCommand. PolizaCommandInvoker mantiene, por póliza, un historial de hasta 10 comandos (descarta el más viejo) y permite deshacer el último: la pantalla PolizaDetalle guarda un invoker por póliza en la sesión y el botón "Deshacer último endoso" llama a BO_Poliza.DeshacerUltimoEndoso, que solo revierte el último endoso no revertido de la póliza y lo registra como una nueva versión. Cada comando registra su propio EndosoPoliza en la BD con snapshot del estado anterior.

**Patrón 4 — COMPOSITE (Entity/Componente.cs, Patente.cs, Familia.cs)**

El sistema de permisos implementa Composite. Componente es la clase abstracta base. Patente es la hoja (Leaf): responde TienePatente() comparando su propio código. Familia es el nodo compuesto: agrupa patentes y otras familias, y TienePatente() delega recursivamente a cada hijo, con control de ciclos. El código que pregunta (PaginaSegura, el menú) trata igual a una patente suelta que a una familia anidada. El ABM rechaza una familia que se contenga a sí misma, directa o indirectamente.

## 

## **1.7 Encriptación**

InsurMaster usa dos mecanismos distintos: hash irreversible para las contraseñas y cifrado reversible para los datos sensibles.

### **1.7.1 Contraseñas: Hash PBKDF2**

Las contraseñas se guardan con PBKDF2 (Rfc2898DeriveBytes con HMAC-SHA256, 100.000 iteraciones, sal aleatoria de 16 bytes, hash de 32 bytes), en BO/Hashing.cs. No es cifrado reversible sino hash de una sola vía: no existe forma de recuperar la contraseña original. El detalle y la justificación frente a SHA-256 simple están en las secciones 1.5.2 y 1.5.3.

### 

### **1.7.2 Datos Sensibles: Cifrado en el Motor de Base de Datos**

Los datos sensibles se cifran con las claves del propio SQL Server, organizadas en jerarquía:

| Nivel | Objeto | Protegido por |
| ----- | ----- | ----- |
| 1 | Service Master Key (instancia) | El motor |
| 2 | Database Master Key | Contraseña y Service Master Key |
| 3 | Certificado CertInsurMaster | Database Master Key |
| 4 | Clave simétrica ClaveInsurMaster (AES\_256) | Certificado |

**Escritura:** ENCRYPTBYKEY(KEY\_GUID('ClaveInsurMaster'), valor), con la clave abierta en la conexión. **Lectura:** DECRYPTBYKEYAUTOCERT(CERT\_ID('CertInsurMaster'), NULL, columna), que abre la clave a través del certificado. Toda esta lógica está encapsulada en BaseDAL (Cifrar, Descifrar): las capas superiores no saben que el dato está cifrado.

Se cifran 32 columnas en 21 tablas: los datos personales del cliente (Dni, Nombre, Apellido, Email, Telefono, Direccion, CodigoPostal), el email del usuario, el número de motor y de chasis del vehículo, las descripciones de los catálogos, los motivos de pólizas y endosos, la descripción e IP de la bitácora, la IP y el usuario escrito en los intentos de login, la IP bloqueada, la descripción de las incidencias, la IP y el navegador de las sesiones, el secreto del doble factor, la descripción y los comentarios de los siniestros, y los valores anterior y nuevo del historial de cambios. No se cifran claves, importes ni fechas, porque eso impediría filtrar, totalizar y calcular primas. Las columnas cifradas son VARBINARY(MAX).

### 

### **1.7.3 Descifrado desde SQL**

Un usuario con permiso sobre el certificado puede leer los datos en claro desde SSMS, por ejemplo con SELECT \* FROM VW\_ClienteCompleto, o aplicando DECRYPTBYKEYAUTOCERT sobre cualquier columna cifrada.

### 

### **1.7.4 Búsqueda y Unicidad del DNI**

ENCRYPTBYKEY no es determinista: el mismo DNI cifrado dos veces da resultados distintos, así que no se puede buscar ni poner un UNIQUE sobre la columna cifrada. Para eso existe Cliente.DniHash, calculado por la función dbo.fn\_HashDni como SHA-256 de la firma del DNI con el certificado (SIGNBYCERT). La firma es determinista, pero sin la clave privada del certificado no se puede recalcular, así que no permite averiguar un DNI probando los valores posibles. DniHash tiene un índice UNIQUE (UQ\_Cliente\_DniHash), que garantiza la unicidad del DNI en la base y permite buscar por índice.

## 

## **1.8 Diagrama de Clases**

### **1.8.1 Clases Principales y Relaciones**

A continuación se presenta la estructura de clases del sistema InsurMaster con sus relaciones y responsabilidades:

| \<\<interface\>\> IAuditable |
| ----- |
| \+ FechaCreacion : DateTime \+ FechaModificacion : DateTime? \+ CreadoPor : int? \+ ModificadoPor : int? \+ Activo : bool |

| \<\<abstract\>\> Componente | Patente (Leaf) | Familia (Composite) | Usuario |
| ----- | ----- | ----- | ----- |
| \+ abstract Codigo \+ TienePatente() | \+ Codigo \+ TienePatente() | \+ Hijos : List\<Componente\> \+ TienePatente() | \+ NombreUsuario \+ PasswordHash \+ Bloqueado \+ IntentosFallidos |

| Cliente | Cotizacion | Poliza | Vehiculo |
| ----- | ----- | ----- | ----- |
| \+ Dni \+ Nombre \+ Edad (calc) | \+ NumeroCotizacion \+ PrimaFinal \+ Estado : enum | \+ NumeroPoliza \+ Prima \+ Estado : enum → 1:N EndosoPoliza | \+ Patente \+ Marca \+ Anio (calc) |

## 

## **1.9 Diagrama Entidad-Relación (DER)**

### **1.9.1 Tablas del Sistema**

| Tabla | PK | FKs principales | Descripción |
| ----- | ----- | ----- | ----- |
| Usuario | Id INT IDENTITY | CreadoPor→Usuario | Usuarios con credenciales, estado de bloqueo e intentos fallidos. Email cifrado |
| Componente | Id INT IDENTITY | CreadoPor→Usuario | Patentes y Familias. TipoComponente CHECK constraint |
| FamiliaHijo | FamiliaId+HijoId (compuesta) | FamiliaId→Componente, HijoId→Componente | Jerarquía Composite: patentes y familias por familia |
| UsuarioComponente | UsuarioId+ComponenteId (compuesta) | UsuarioId→Usuario, ComponenteId→Componente | Asignación de patentes/familias a usuarios |
| Producto | Id INT IDENTITY | CreadoPor→Usuario | Catálogo: tipo de seguro, prima base, restricciones |
| TipoCobertura | Id INT IDENTITY | CreadoPor→Usuario | RC / Terceros / Todo Riesgo con % prima y suma asegurada |
| FactorRiesgo | Id INT IDENTITY | CreadoPor→Usuario | Multiplicadores por tipo y clave string. UNIQUE(Tipo,Clave) |
| Descuento | Id INT IDENTITY | CreadoPor→Usuario | PORCENTAJE / MONTO\_FIJO / ESCALONADO con vigencia. UNIQUE(Codigo) |
| Cliente | Id INT IDENTITY | CreadoPor→Usuario | Asegurados con datos personales cifrados, antecedentes y perfil de riesgo. DNI único por DniHash (UQ\_Cliente\_DniHash) |
| Vehiculo | Id INT IDENTITY | ClienteId→Cliente | Vehículos con patente única, tipo, valor mercado y asegurado |
| Cotizacion | Id INT IDENTITY | ClienteId, ProductoId, TipoCoberturaId | Cotizaciones con prima calculada, factores y vigencia |
| CotizacionVehiculo | Id INT IDENTITY | CotizacionId (CASCADE), VehiculoId | Vehículos por cotización con factores individuales |
| CotizacionDescuento | Id INT IDENTITY | CotizacionId (CASCADE), DescuentoId | Descuentos aplicados con monto calculado |
| FactorRiesgoCliente | Id INT IDENTITY | CotizacionId (CASCADE, UNIQUE) | Factores del cliente: edad, antecedentes, historial y total |
| Poliza | Id INT IDENTITY | CotizacionId, ClienteId, ProductoId | Pólizas con estado, forma de pago y fechas |
| PolizaVehiculo | Id INT IDENTITY | PolizaId (CASCADE), VehiculoId | Vehículos cubiertos con fecha de baja opcional |
| EndosoPoliza | Id INT IDENTITY | PolizaId, EmitidoPor→Usuario | Historial de modificaciones con snapshots JSON |
| PolizaVersion | Id INT IDENTITY | PolizaId, EndosoId, TipoCoberturaId | Versionado inmutable de la póliza: una revisión por endoso (append-only) |
| EventoBitacora | Id INT IDENTITY | UsuarioId→Usuario (nullable) | Log de auditoría: tipo, módulo, descripción, severidad, IP (descripción e IP cifradas) |
| DigitoVerificador | Tabla | — | DVV de cada tabla protegida (sección 1.13) |
| Idioma | Id INT IDENTITY | CreadoPor→Usuario | Idiomas disponibles; uno marcado por defecto (EsDefecto) |
| Traduccion | Id INT IDENTITY | IdiomaId→Idioma | Textos de la interfaz: clave → texto por idioma |
| IntentoLogin | Id INT IDENTITY | UsuarioId→Usuario (nullable) | Cada intento de inicio de sesión, con resultado, motivo e IP cifrada |
| BloqueoIp | Id INT IDENTITY | LevantadoPor→Usuario | IP bloqueadas por actividad sospechosa o a mano, con vigencia |
| ChatbotRespuesta | Id INT IDENTITY | — | Respuestas del asistente de ayuda: palabras clave, patente y textos |
| Incidencia | Id INT IDENTITY | ReportadaPor, AsignadaA→Usuario | Incidencias automáticas y reportadas, con tipo, severidad y estado |
| IncidenciaHistorial | Id INT IDENTITY | IncidenciaId→Incidencia, UsuarioId→Usuario | Cambios de estado y comentarios de cada incidencia |
| RecuperacionClave | Id INT IDENTITY | UsuarioId→Usuario | Pedidos de recuperación de contraseña (solo el hash del token) |
| SesionActiva | Id INT IDENTITY | UsuarioId, CerradaPor→Usuario | Sesiones abiertas: hash del token, IP y navegador cifrados, último acceso y cierre |
| UsuarioDobleFactor | Id INT IDENTITY | UsuarioId→Usuario | Secreto TOTP cifrado y último período aceptado |
| CodigoRecuperacion | Id INT IDENTITY | UsuarioId→Usuario | Hash de cada código de recuperación del doble factor |
| Siniestro | Id INT IDENTITY | ClienteId, PolizaId, VehiculoId | Siniestros con tipo, montos y estado; los históricos no tienen póliza ni vehículo |
| SiniestroHistorial | Id INT IDENTITY | SiniestroId→Siniestro, UsuarioId→Usuario | Cambios de estado de cada siniestro, con comentario cifrado |
| Cuota | Id INT IDENTITY | PolizaId→Poliza | Cuotas de cada póliza con vencimiento, importe, estado y pago |
| AuditoriaCambio | Id INT IDENTITY | UsuarioId→Usuario | Historial campo por campo, con valor anterior y nuevo cifrados |
| Configuracion | Clave NVARCHAR(50) | — | Parámetros del sistema que edita el webmaster |

Las 35 tablas protegidas tienen una columna DVH (sección 1.13): todas menos DigitoVerificador, que guarda los DVV.

### 

### **1.9.2 Relaciones y Cardinalidades**

| Relación | Cardinalidad | Descripción |
| ----- | ----- | ----- |
| Cliente → Vehiculo | 1:N | Un cliente puede tener múltiples vehículos |
| Cliente → Cotizacion | 1:N | Un cliente puede tener múltiples cotizaciones |
| Cliente → Poliza | 1:N | Un cliente puede tener múltiples pólizas |
| Cotizacion → CotizacionVehiculo | 1:N | Una cotización incluye entre 1 y 20 vehículos |
| Cotizacion → CotizacionDescuento | 1:N | Una cotización puede tener múltiples descuentos |
| Cotizacion → Poliza | 1:0..1 | Una cotización puede generar como máximo una póliza |
| Poliza → PolizaVehiculo | 1:N | Una póliza cubre uno o más vehículos |
| Poliza → EndosoPoliza | 1:N | Una póliza registra todos sus endosos históricos |
| Poliza → PolizaVersion | 1:N | Una póliza conserva una versión inmutable por cada endoso |
| Idioma → Traduccion | 1:N | Un idioma tiene un texto por cada clave de la interfaz |
| Usuario → Componente | M:N (vía UsuarioComponente) | Un usuario puede tener múltiples permisos/familias |
| Familia → Componente | M:N (vía FamiliaHijo) | Una familia puede contener múltiples permisos/familias (recursivo) |

## 

## **1.10 Política de Backup y Restore**

### **1.10.1 Implementación**

La política está implementada en dos niveles:

* **Automática:** database/003\_backup\_jobs.sql crea los jobs de SQL Server Agent que ejecutan la estrategia de la sección 1.10.2 (full, diferencial y log).

* **Manual, desde la aplicación:** BackupRestore.aspx (patente WEBMASTER) genera un backup full en el directorio indicado, lista el historial de backups y permite restaurar uno. Mantenimiento.aspx ofrece la misma restauración cuando la integridad de la base está comprometida (sección 1.13).

### 

### **1.10.2 Estrategia de Respaldo**

| Tipo | Frecuencia | Retención | Descripción |
| ----- | ----- | ----- | ----- |
| Backup completo (Full) | Semanal — Domingos 02:00 hs | 4 semanas | Respaldo total de CotizadorSeguros |
| Backup diferencial | Diario — Lunes a Sábado 02:00 hs | 7 días | Cambios desde el último full backup |
| Backup de log de transacciones | Cada 4 horas | 48 horas | Permite point-in-time recovery con granularidad de 4 horas |

### 

### **1.10.3 RTO y RPO**

* Recovery Time Objective (RTO): 4 horas desde la detección del incidente.

* Recovery Point Objective (RPO): 4 horas (intervalo entre backups de log).

### 

### **1.10.4 Procedimiento de Restauración**

**Paso 1:** Restaurar último backup full: RESTORE DATABASE CotizadorSeguros FROM DISK='\<ruta\>' WITH NORECOVERY

**Paso 2:** Aplicar diferencial más reciente anterior al incidente: WITH NORECOVERY

**Paso 3:** Aplicar logs de transacciones en orden con WITH STOPAT='\<fecha\>'

**Paso 4:** Finalizar: RESTORE DATABASE CotizadorSeguros WITH RECOVERY

**Paso 5:** Verificar: DBCC CHECKDB('CotizadorSeguros')

### 

### **1.10.5 Scripts de Automatización**

Los jobs están en database/003\_backup\_jobs.sql. El script se ejecuta sobre msdb y crea un job por cada tipo de backup: full los domingos a las 02:00 (retención 4 semanas), diferencial de lunes a sábado a las 02:00 (retención 7 días) y log cada 4 horas (retención 48 horas). Requiere SQL Server Agent habilitado, la base en RECOVERY MODEL FULL y la carpeta de destino con permiso de escritura para la cuenta del servicio.

## 

## **1.11 Funcionamiento Conectado / Desconectado**

### **1.11.1 Modo Conectado (Online)**

InsurMaster opera en modo completamente conectado. Cada operación realiza llamadas a SQL Server en tiempo real. BaseDAL gestiona conexiones con el patrón abrir-usar-cerrar mediante bloques using. El pool de conexiones de ADO.NET reutiliza conexiones físicas minimizando la latencia.

### 

### **1.11.2 Gestión de Transacciones**

Para operaciones críticas que afectan múltiples tablas (emisión de póliza: inserta en Poliza, PolizaVehiculo y EndosoPoliza, y actualiza Cotizacion), BaseDAL provee IniciarTransaccion(), Confirmar() y Deshacer(). Cuando la operación cruza varios DAL, la UnidadDeTrabajo abre una única conexión y transacción que todos comparten: la usan, entre otras, la emisión y los endosos de pólizas, el ABM de usuarios y familias, y la importación XML de clientes (todo o nada). Si cualquier operación falla, el rollback revierte todos los cambios parciales. Cada escritura sobre una tabla protegida graba la fila, su DVH y el DVV de la tabla en la misma transacción (sección 1.13).

### 

### **1.11.3 Requisitos de Red**

| Servidor web (IIS) | Acceso TCP al puerto SQL Server (1433) al servidor de BD |
| :---- | :---- |
| **Cliente (navegador)** | HTTPS (puerto 443\) al servidor IIS. Latencia \< 200ms recomendada |
| **SQL Server** | Disponibilidad \>= 99.5% para operación normal |

### 

### **1.11.4 Modo Offline**

**⚠** *InsurMaster no implementa modo offline. Si la conexión a la BD no está disponible, las operaciones fallan con SqlException. Para implementar operación offline sería necesario agregar caché local de catálogos (Session/Application cache) y una cola de operaciones pendientes de sincronización. Esto queda como mejora futura.*

## 

## **1.12 Diagramas de Casos de Uso**

### **1.12.1 Actores del Sistema**

| Actor | Tipo | Descripción |  |
| ----- | ----- | ----- | ----- |
| Administrador | Primario | Acceso total. Gestiona usuarios, catálogos y consulta bitácora. |  |
| Supervisor | Primario | Operaciones completas de negocio incluyendo endosos. |  |
| Operador | Primario | Alta de clientes/vehículos, cotización y emisión. Sin endosos ni administración. |  |
| Webmaster | Primario | Backup y restore de la base, consulta de bitácora y recuperación cuando la integridad está comprometida. |  |
| Servicio RENAPER (simulado) | Secundario (sistema) | Servicio web SOAP que devuelve los datos de identidad de un DNI. |  |
| SQL Server | Secundario (sistema) | Almacena, cifra y recupera todos los datos del sistema. |  |

### 

### **1.12.2 Caso de Uso: Login (CU-01)**

| Nombre | CU-01: Autenticación de Usuario |
| :---- | :---- |
| **Actores** | Todos los usuarios (Administrador, Supervisor, Operador) |
| **Precondiciones** | El usuario existe en tabla Usuario con Activo=true y Bloqueado=false |
| **Postcondiciones** | Sesión iniciada con IdUsuario, NombreUsuario y lista de permisos en Session\[\]. Evento LoginOk en bitácora. |
| **Flujo Principal** | 1→ Accede a Login.aspx  2→ Ingresa credenciales  3→ GUI invoca BO\_Usuario.IniciarSesion()  4→ BO valida existencia, estado e integridad de la base  5→ Hashing.Verificar(password, hash)  6→ Resetea IntentosFallidos  7→ Inicializa sesión  8→ Redirección a Default.aspx |
| **Flujo Alt. A** | Contraseña incorrecta: IntentosFallidos++. Si \>= 3: Bloqueado=true. Evento LoginFail. |
| **Flujo Alt. B** | Usuario bloqueado: ExcepcionLogin lanzada. Mensaje al usuario. Evento LoginFail. |
| **Excepciones** | Fallo de BD: SqlException → ErrorPage.aspx |

### 

### **1.12.3 Caso de Uso: Emisión de Póliza (CU-05)**

| Nombre | CU-05: Emitir Póliza desde Cotización |
| :---- | :---- |
| **Actores** | Supervisor, Administrador (requiere permiso EMITIR\_POLIZA) |
| **Precondiciones** | Existe cotización con Estado=Activa y VigenteHasta \>= Hoy |
| **Postcondiciones** | Póliza creada en Estado=Vigente. Cotización marcada Convertida. EndosoPoliza de emisión creado. Evento Emision en bitácora. |
| **Flujo Principal** | 1→ Busca cotización en Polizas.aspx?emitir=\<id\>  2→ Selecciona forma de pago  3→ BO\_Poliza.Emitir() valida estado y vigencia  4→ PolizaFactory.CrearDesdeCotizacion()  5→ DAL persiste póliza, endoso y actualiza cotización  6→ Muestra NumeroPoliza y botón PDF |
| **Flujo Alt. A** | Cotización vencida: ExcepcionNegocio. No se emite. |
| **Flujo Alt. B** | Ya convertida: ExcepcionNegocio('Cotizacion no está activa'). |
| **Excepciones** | Fallo en DAL: transacción revierte todos los cambios parciales. |

### 

### **1.12.4 Caso de Uso: Cotizar Seguro (CU-03)**

| Nombre | CU-03: Cotizar Seguro de Vehículo |
| :---- | :---- |
| **Actores** | Operador, Supervisor, Administrador (requiere permiso COTIZAR) |
| **Precondiciones** | Existen clientes, vehículos, productos y coberturas activos en la BD |
| **Postcondiciones** | Cotización generada con NumeroCotizacion único, prima calculada y vigencia. Evento Alta en bitácora. |
| **Flujo Principal** | 1→ Selecciona cliente y vehículos (máx. 20\)  2→ Selecciona producto, cobertura y descuentos  3→ BO calcula FactorRiesgoCliente  4→ BO calcula prima por vehículo  5→ Aplica descuentos via Strategy (tope 70%)  6→ CotizacionBuilder construye la Cotizacion  7→ DAL\_Cotizacion.Alta() persiste  8→ GUI muestra prima total |
| **Flujo Alternativo** | Edad del cliente fuera de rango del producto: ExcepcionNegocio. |
| **Excepciones** | Más de 20 vehículos: ExcepcionNegocio('Máximo 20 vehículos por cotización'). |

### 

### **1.12.5 Caso de Uso: Reporte de Siniestro (CU-08)**

| Nombre | CU-08: Reporte / Denuncia de Siniestro |
| :---- | :---- |
| **Actores** | Operador, Supervisor, Administrador (requiere permiso DENUNCIAR\_SINIESTRO). La resolución (evaluar, aprobar, rechazar, pagar) es de Supervisor y Administrador (permiso RESOLVER\_SINIESTRO). |
| **Módulo asociado** | Siniestros.aspx, BO\_Siniestro y DAL\_Siniestro |
| **Descripción** | Permite registrar la denuncia de un siniestro sobre un vehículo cubierto por una póliza vigente. El siniestro queda en estado 'Denunciado' para su posterior evaluación y pago. |
| **Precondiciones** | Usuario tiene permiso DENUNCIAR\_SINIESTRO. Póliza existe con Activo=true. En la fecha de ocurrencia la póliza estaba vigente (según sus versiones) y el vehículo estaba cubierto. La fecha de ocurrencia no es futura. |
| **Postcondiciones** | Siniestro creado con Numero único y Estado=Denunciado, primera fila en SiniestroHistorial y evento Alta en EventoBitacora, todo sellado con DVH y DVV. Cliente.CantidadSiniestros no se guarda: se calcula como los siniestros Aprobados o Pagados de los últimos años (parámetro SINIESTROS\_ANIOS, 5 por defecto), así que la denuncia no la cambia hasta que se aprueba. |
| **Flujo Principal** | 1→ Abre el detalle de la póliza y elige Denunciar siniestro  2→ Completa vehículo, fecha, tipo, descripción y monto estimado  3→ BO\_Siniestro.Denunciar() valida permiso, póliza, vehículo y fecha  4→ DAL\_Siniestro.Alta() asigna el número y persiste el siniestro y su historial  5→ Siniestros.aspx muestra el detalle |
| **Flujo Alternativo** | Resolución: Denunciado → En evaluación → Aprobado o Rechazado; Aprobado → Pagado. Cada cambio queda en SiniestroHistorial con usuario, fecha y comentario. |

Entidad Siniestro — Campos de la tabla (script database/014\_siniestros.sql):

| Campo | Tipo SQL | Descripción |
| ----- | ----- | ----- |
| Id | INT IDENTITY PK | Identificador único |
| Numero | NVARCHAR(20) UNIQUE NOT NULL | Número único. Formato: SIN-yyyyMMdd-nnn |
| ClienteId | INT NOT NULL FK→Cliente | Titular de la póliza |
| PolizaId | INT NULL FK→Poliza | Póliza sobre la que se denuncia (NULL solo si es histórico) |
| VehiculoId | INT NULL FK→Vehiculo | Vehículo involucrado (NULL solo si es histórico) |
| FechaOcurrencia | DATE NOT NULL | Fecha en que ocurrió |
| FechaDenuncia | DATETIME NOT NULL | Fecha y hora de la denuncia |
| Tipo | NVARCHAR(20) NOT NULL | CHECK: Choque / Robo / Incendio / Granizo / Cristales / Otro |
| Descripcion | VARBINARY(MAX) NOT NULL | Relato del hecho, cifrado |
| MontoEstimado | DECIMAL(18,2) NULL | Estimación inicial de daños (NULL solo si es histórico) |
| MontoAprobado | DECIMAL(18,2) NULL | Monto aprobado al resolver |
| Estado | NVARCHAR(20) NOT NULL | CHECK: Denunciado / EnEvaluacion / Aprobado / Rechazado / Pagado |
| EsHistorico | BIT NOT NULL | 1 si viene del valor que antes se cargaba a mano |
| DVH | NVARCHAR(64) NULL | Dígito verificador horizontal |

Entidad SiniestroHistorial: SiniestroId, Fecha, UsuarioId, EstadoAnterior, EstadoNuevo, Comentario (cifrado) y DVH.

Excepciones del Caso de Uso CU-08:

| Excepción | Origen | Manejo |
| ----- | ----- | ----- |
| Usuario sin permiso | BO\_Siniestro.Denunciar() | ExcepcionNegocio → mensaje al usuario |
| Póliza no existe o inactiva | BO\_Siniestro.Denunciar() | ExcepcionNegocio → mensaje al usuario |
| Póliza no vigente en la fecha de ocurrencia | BO\_Siniestro.Denunciar() | ExcepcionNegocio → mensaje con la fecha |
| Vehículo ajeno a la póliza o sin cobertura ese día | BO\_Siniestro.Denunciar() | ExcepcionNegocio → mensaje con la patente y la fecha |
| Fecha de ocurrencia futura | BO\_Siniestro.Denunciar() | ExcepcionNegocio → mensaje al usuario |
| Siniestro ya denunciado (misma póliza, vehículo, fecha y tipo) | DAL\_Siniestro.Alta() | ExcepcionNegocio → mensaje al usuario |
| Fallo en base de datos | DAL\_Siniestro.Alta() | SqlException → rollback → ErrorPage.aspx |

## 

## **1.13 Dígitos Verificadores**

### **1.13.1 Propósito y Cobertura**

Los dígitos verificadores protegen la integridad de la base de datos: detectan cualquier modificación, alta o baja de filas hecha por fuera de la aplicación (por ejemplo, un UPDATE directo en SSMS). Cubren 35 de las 36 tablas: todas menos DigitoVerificador, que guarda los DVV.

* **DVH (dígito verificador horizontal):** SHA-256 de los campos de cada fila, guardado en la columna DVH de la propia fila. Si alguien cambia un dato, el DVH deja de coincidir.

* **DVV (dígito verificador vertical):** SHA-256 de todos los DVH de la tabla, en orden de Id, guardado en la tabla DigitoVerificador. Detecta filas agregadas o borradas. En las 26 tablas con DVH genérico el DVV es encadenado (DVV = SHA-256(DVV anterior + DVH de la fila), prefijo v2:): agregar una fila lo actualiza en tiempo constante, sin releer la tabla. Con 30.000 eventos en la bitácora, registrar uno pasó de ~570 ms a ~19 ms.

### 

### **1.13.2 Implementación**

| Grupo | Tablas | Cálculo del DVH |
| ----- | ----- | ----- |
| DVH armado en el BO (VerificadorIntegridad) | Usuario, Cliente, Poliza, PolizaVersion, Cotizacion, Vehiculo, Componente, FamiliaHijo, UsuarioComponente | Campos elegidos de la entidad. Los contadores volátiles (IntentosFallidos, UltimoAcceso) quedan fuera para no recalcular la tabla en cada login |
| DVH genérico (DAL/DigitoVerificadorFila) | Producto, TipoCobertura, FactorRiesgo, Descuento, CotizacionVehiculo, CotizacionDescuento, FactorRiesgoCliente, PolizaVehiculo, EndosoPoliza, EventoBitacora, Idioma, Traduccion, IntentoLogin, BloqueoIp, ChatbotRespuesta, Incidencia, IncidenciaHistorial, RecuperacionClave, Configuracion, SesionActiva, UsuarioDobleFactor, CodigoRecuperacion, Siniestro, SiniestroHistorial, Cuota, AuditoriaCambio | Todas las columnas de la fila, con formato independiente de la cultura del servidor. Las columnas cifradas entran como su valor cifrado |

Al proteger también el árbol de seguridad (Componente, FamiliaHijo, UsuarioComponente), un INSERT hecho a mano no puede regalar permisos. Cliente.DniHash no forma parte del DVH porque se deriva del DNI; el verificador controla aparte que cada DniHash corresponda a su DNI.

**Escritura atómica.** Cada escritura sobre una tabla protegida graba la fila, su DVH y el DVV de la tabla en una sola transacción (BaseDAL.EscribirSellado). Las escrituras de una misma tabla se serializan con un bloqueo de aplicación (sp\_getapplock) tomado antes de escribir, y el verificador lee las filas y el DVV en una transacción snapshot, una foto de lo confirmado que no frena a las escrituras (si la base no tiene snapshot habilitado, usa el mismo bloqueo en modo compartido). Así la verificación nunca ve una fila a medio sellar y no hay interbloqueos entre transacciones concurrentes.

### 

### **1.13.3 Verificación y Modo Mantenimiento**

La integridad se verifica completa al arrancar la aplicación, en Mantenimiento.aspx y después de un recálculo del Webmaster. En el login y el dashboard se reutiliza la última verificación si tiene menos de 60 segundos (VerificadorIntegridad.VerificarSiVencida): con muchos eventos en la bitácora, recorrer todas las tablas en cada login lo volvía lento. Una verificación incompleta (por un error de la base) no se reutiliza.

Si hay diferencias, el sistema entra en modo mantenimiento:

* Los usuarios comunes no pueden entrar y ven el mensaje genérico "El sistema no está disponible en este momento".

* Solo entra el Webmaster, al que Global.asax redirige a Mantenimiento.aspx. Ahí ve las diferencias encontradas (tabla, fila y tipo) y elige entre restaurar un backup o recalcular los dígitos, si la modificación era legítima.

* Cada login bloqueado queda registrado en la bitácora con severidad Critical.

# **2\. DOCUMENTACIÓN DEL SISTEMA**

## **2.1 Pantallas del Sistema**

### **Login.aspx — Autenticación**

| Objetivo | Formulario de ingreso al sistema. |
| :---- | :---- |
| **Controles / Botones** | TxtUsuario, TxtPassword (TextMode=Password), BtnLogin, PanelError, LblError. |
| **Validaciones** | Campos no vacíos. Si sesión activa: redirige a Default.aspx. Contraseña nunca en texto plano. |
| **Flujo de navegación** | Login → Default.aspx (éxito)  |  Login → Login.aspx (fallo con mensaje) |

### 

### **Default.aspx — Dashboard / Inicio**

| Objetivo | Página post-login con estadísticas y accesos rápidos. |
| :---- | :---- |
| **Controles / Botones** | Contadores de pólizas vigentes, botones de acceso a módulos frecuentes. |
| **Validaciones** | Requiere sesión activa. Master Page redirige a Login si no hay sesión. |
| **Flujo de navegación** | Default → cualquier módulo según menú |

### 

### **Clientes.aspx — Gestión de Clientes**

| Objetivo | ABM de clientes asegurados con búsqueda por apellido/nombre/DNI/email. |
| :---- | :---- |
| **Controles / Botones** | Filtros (TxtBuscar, DdlFiltroValidado), GridView paginado, formulario (DNI, Nombre, Apellido, FechaNacimiento, Email, Teléfono, CP), botón Consultar RENAPER, botones Alta/Editar/Baja, Exportar XML e Importar XML. |
| **Validaciones** | DNI único, garantizado por el índice UQ\_Cliente\_DniHash y controlado en el alta, la modificación y la importación. La importación XML es todo o nada. Baja lógica (Activo=false). |
| **Flujo de navegación** | Clientes → Vehiculos  |  Clientes → Cotizar |

### 

### 

### **Vehiculos.aspx — Gestión de Vehículos**

| Objetivo | ABM de vehículos por cliente: patente, marca, modelo, año, tipo, valor. |
| :---- | :---- |
| **Controles / Botones** | Selector de cliente, GridView de vehículos, formulario de alta/edición. |
| **Validaciones** | Patente única (UQ\_Vehiculo\_Patente). Año entre 1900 y 2100\. |
| **Flujo de navegación** | Vehiculos → Cotizar |

### 

### **Cotizar.aspx — Cotización de Seguros**

| Objetivo | Wizard multi-paso para calcular primas con flota (hasta 20 vehículos). |
| :---- | :---- |
| **Controles / Botones** | DropDownList de clientes y vehículos, selección de producto/cobertura/descuentos, panel de resultado. |
| **Validaciones** | Al menos 1 vehículo, máximo 20\. Vigencia 1-24 meses. Cliente validado. Edad en rango del producto. |
| **Flujo de navegación** | Cotizar → Polizas (emitir desde cotización confirmada) |

### 

### **Polizas.aspx — Listado de Pólizas**

| Objetivo | Grilla de pólizas con filtros. Permite emitir desde cotización y descargar PDF. |
| :---- | :---- |
| **Controles / Botones** | Filtros (TxtBuscar por número/cliente, DdlFiltroEstado, fechas), GridView paginado, panel de emisión (?emitir=\<id\>), BtnEmitir, DdlFormaPago, descarga PDF. |
| **Validaciones** | Solo pólizas con Activo=true. Emisión requiere cotización Activa y no vencida. |
| **Flujo de navegación** | Polizas → PolizaDetalle |

### 

### **PolizaDetalle.aspx — Detalle y Gestión de Póliza**

| Objetivo | Vista completa: datos, vehículos, historial de endosos. Permite operar la póliza. |
| :---- | :---- |
| **Controles / Botones** | Panel datos, GridView vehículos, GridView endosos, botones: Activar / Suspender / Cancelar / Renovar / Cambiar Cobertura. |
| **Validaciones** | Botones contextuales según estado. Cancelar requiere campo Motivo. |
| **Flujo de navegación** | PolizaDetalle → Polizas |

### 

### **Usuarios.aspx — Gestión de Usuarios**

| Objetivo | ABM de usuarios con asignación de familias y patentes (requiere ABM\_USUARIO). |
| :---- | :---- |
| **Controles / Botones** | Filtros (TxtBuscar, DdlFiltroEstado, DdlFiltroFamilia), GridView paginado, formulario alta (NombreUsuario, Email, Password), selección de componentes, Desbloquear. |
| **Validaciones** | Contraseña de al menos 8 caracteres con mayúscula, minúscula, número y carácter especial. NombreUsuario único. No se puede quitar el último administrador. |
| **Flujo de navegación** | Usuarios → Usuarios |

### 

### **Bitacora.aspx — Bitácora del Sistema**

| Objetivo | Consulta de eventos de auditoría (requiere VER\_BITACORA). Solo lectura. |
| :---- | :---- |
| **Controles / Botones** | DatePicker desde/hasta, DropDownList módulos/tipos, TextBox usuario, BtnBuscar, GridView paginado. |
| **Validaciones** | Solo lectura. No permite modificar registros. |
| **Flujo de navegación** | Bitacora → Bitacora |

### 

### **Cotizaciones.aspx — Listado de Cotizaciones**

| Objetivo | Consulta de las cotizaciones generadas, con acceso a emitir la póliza (requiere COTIZAR). |
| :---- | :---- |
| **Controles / Botones** | TxtBuscar (número/cliente), DdlFiltroEstado, BtnBuscar, BtnLimpiar, GridView paginado con enlace a emitir póliza. |
| **Validaciones** | Al filtrar se vuelve a la primera página. |
| **Flujo de navegación** | Cotizaciones → Cotizar  |  Cotizaciones → Polizas.aspx?emitir=\<id\> |

### 

### **Familias.aspx — Gestión de Familias**

| Objetivo | ABM de familias de permisos (requiere ABM\_FAMILIA). |
| :---- | :---- |
| **Controles / Botones** | Filtros (TxtBuscar, DdlFiltroOrigen: sistema o propias), GridView paginado, BtnNueva, formulario con TxtNombre, ChkPatentes y ChkFamilias (familias anidadas), BtnGuardar. |
| **Validaciones** | Nombre obligatorio. Se rechaza una familia que se contenga a sí misma (ciclos). Las familias de sistema no se pueden dar de baja. |
| **Flujo de navegación** | Familias → Familias  |  Familias → Usuarios |

### 

### **Patentes.aspx — Gestión de Patentes**

| Objetivo | ABM de patentes (permisos atómicos) (requiere ABM\_PATENTE). |
| :---- | :---- |
| **Controles / Botones** | Filtros (TxtBuscar, DdlFiltroOrigen), GridView paginado, BtnNueva, formulario con TxtCodigo y TxtNombre, BtnGuardar. |
| **Validaciones** | Código y nombre obligatorios, código con formato validado. El código de una patente de sistema es fijo y no se puede dar de baja. Antes de dar de baja una patente hay que quitarla de las familias que la contienen. |
| **Flujo de navegación** | Patentes → Familias |

### 

### **Idiomas.aspx — Idiomas y Traducciones**

| Objetivo | ABM de idiomas y de sus traducciones (requiere ABM\_IDIOMA). |
| :---- | :---- |
| **Controles / Botones** | GridIdiomas (traducciones, editar, hacer defecto, baja), BtnNuevo; GridTraducciones paginado con filtro por módulo (DdlModulo) y búsqueda (TxtBuscar); formularios de idioma (código, nombre, defecto, activo) y de traducción (clave, módulo, texto). |
| **Validaciones** | Código, nombre, clave y texto obligatorios; formato de código y clave validado. Al crear un idioma se copian los textos del idioma por defecto para completarlos. |
| **Flujo de navegación** | Idiomas → Idiomas |

### 

### **BackupRestore.aspx — Backup y Restore**

| Objetivo | Backup y restauración de la base desde la aplicación (requiere WEBMASTER). |
| :---- | :---- |
| **Controles / Botones** | TxtDirectorio, BtnBackup (backup full), BtnActualizar, GridBackups paginado con botón Restaurar por fila. |
| **Validaciones** | Directorio obligatorio y con formato de ruta validado. Confirmación antes de ejecutar un backup o un restore. |
| **Flujo de navegación** | BackupRestore → BackupRestore |

### 

### **Mantenimiento.aspx — Modo Mantenimiento**

| Objetivo | Pantalla del Webmaster cuando la integridad de la base está comprometida (sección 1.13). |
| :---- | :---- |
| **Controles / Botones** | GridDetalle paginado con las diferencias (tabla, fila, tipo), BtnRecalcular (recalcular DVH/DVV), GridBackups con botón Restaurar. |
| **Validaciones** | Solo accesible para el Webmaster mientras la integridad está comprometida; si la base está sana redirige al Dashboard. |
| **Flujo de navegación** | Mantenimiento → Default (cuando la integridad vuelve a estar sana) |

### 

### 

### **Logout.aspx — Cierre de Sesión**

| Objetivo | Invoca BO\_Usuario.Logout(), registra evento en bitácora y destruye la sesión. |
| :---- | :---- |
| **Controles / Botones** | Sin controles visibles. Redirige automáticamente a Login.aspx. |
| **Validaciones** | Sin validaciones. |
| **Flujo de navegación** | Logout → Login.aspx |

### 

### **ErrorPage.aspx — Página de Error**

| Objetivo | Muestra información del error capturado por Application\_Error en Global.asax. |
| :---- | :---- |
| **Controles / Botones** | Label con Session\['ErrorMessage'\], botón 'Volver al inicio'. |
| **Validaciones** | No expone stack trace completo en producción. |
| **Flujo de navegación** | ErrorPage → Default.aspx |

## 

### **Otras pantallas**

El sistema tiene 36 páginas .aspx y 3 handlers AJAX (Chatbot.ashx, Renaper.ashx y VehiculosCliente.ashx). Además de las descriptas arriba:

| Pantalla | Objetivo | Patente requerida |
| :---- | :---- | :---- |
| **Productos.aspx** | ABM de productos de seguro | ABM\_PRODUCTO |
| **Coberturas.aspx** | ABM de tipos de cobertura | ABM\_COBERTURA |
| **FactoresRiesgo.aspx** | ABM de factores de riesgo, con el mapa de zonas | ABM\_FACTOR |
| **Descuentos.aspx** | ABM de descuentos | ABM\_DESCUENTO |
| **Siniestros.aspx** | Listado de siniestros y cambio de estado (evaluar, aprobar, rechazar, pagar) | DENUNCIAR\_SINIESTRO o RESOLVER\_SINIESTRO |
| **CuotasVencidas.aspx** | Cuotas vencidas y registro de pagos | REGISTRAR\_PAGO |
| **Reportes.aspx** | Reportes de gestión y de seguridad, con exportación a Excel (CSV) y PDF | VER\_REPORTES o GESTIONAR\_INCIDENCIAS |
| **Incidencias.aspx** | Gestión de incidencias con historial | GESTIONAR\_INCIDENCIAS |
| **SeguridadUsuarios.aspx** | Bloqueos de usuarios e IP, intentos de login, sesiones activas y reinicio del doble factor | BLOQUEAR\_USUARIO |
| **Configuracion.aspx** | Parámetros del sistema y correo de prueba | WEBMASTER |
| **HistorialCambios.aspx** | Historial de cambios campo por campo de todo el sistema | WEBMASTER |
| **ChatbotRespuestas.aspx** | Respuestas del asistente de ayuda | ABM\_CHATBOT |
| **ReportarProblema.aspx** | Un usuario reporta un problema (abre una incidencia) | Sesión iniciada |
| **CambiarClave.aspx** | Cambio de la propia contraseña | Sesión iniciada |
| **MisSesiones.aspx** | Sesiones abiertas del propio usuario, con cierre | Sesión iniciada |
| **DobleFactor.aspx** | Código TOTP después de la contraseña; alta con QR y códigos de recuperación | Contraseña correcta |
| **RecuperarClave.aspx** | Pedido del link de recuperación por correo | Pública |
| **RestablecerClave.aspx** | Nueva contraseña con el link recibido | Pública, con link vigente |
| **NoEncontrado.aspx** | Página de error 404 | Pública |

## **2.2 Login y Autenticación — Análisis Técnico**

### **2.2.1 Flujo Técnico de Autenticación**

Login.aspx.cs captura credenciales y delega a BO\_Usuario.IniciarSesion(). La capa BO valida existencia, estado Activo y no Bloqueado; verifica la integridad de la base (VerificadorIntegridad.VerificarSiVencida, sección 1.13), dejando pasar solo al Webmaster si está comprometida; y verifica la contraseña con Hashing.Verificar() (PBKDF2). En éxito: resetea IntentosFallidos, actualiza UltimoAcceso y la GUI inicia la sesión con SesionSeguridad.Iniciar(). En fallo: IntentosFallidos++, Bloqueado si \>= 3\. Todos los intentos quedan en la bitácora.

### 

### **2.2.2 Protección de Sesión**

PaginaSegura verifica en cada request que haya una sesión activa (SesionSeguridad.HaySesion) y que el usuario tenga alguna de las patentes de la página. Sin sesión válida, redirige a Login.aspx. La sesión expira tras 20 minutos de inactividad (sessionState en Web.config). Al expirar, el próximo request redirige al Login.

### 

### **2.2.3 Logout Seguro**

Logout.aspx invoca BO\_Usuario.CerrarSesion(), que registra el evento en bitácora, y SesionSeguridad.Cerrar(), que vacía la sesión y la destruye con Session.Abandon(), previniendo el acceso por historial del navegador.

## 

## **2.3 Bitácora del Sistema**

### **2.3.1 Eventos Registrados**

| TipoEvento | Severidad | Módulo | Cuándo se registra |
| ----- | ----- | ----- | ----- |
| LoginOk | Info | Auth | Login exitoso |
| LoginFail | Warning | Auth | Credencial incorrecta, usuario bloqueado o inactivo |
| Logout | Info | Auth | Cierre de sesión |
| Alta | Info | Módulo | Creación de cualquier entidad |
| Modificacion | Info | Módulo | Edición de cualquier entidad |
| Baja | Info | Módulo | Baja lógica de cualquier entidad |
| Emision | Info | Poliza | Emisión de nueva póliza |
| Endoso | Info/Warning | Poliza | Cualquier operación de endoso |
| CambioPermiso | Info | Usuario | Asignación o revocación de permisos |
| Sistema | Info/Warning/Critical | Integridad | Migraciones de la base, baseline de dígitos verificadores e inconsistencias de integridad detectadas |

### 

### **2.3.2 Estructura de la Tabla EventoBitacora**

| Campo | Tipo | Descripción |
| ----- | ----- | ----- |
| Id | INT IDENTITY PK | Identificador único autoincremental |
| Fecha | DATETIME DEFAULT GETDATE() | Fecha y hora exacta del evento |
| UsuarioId | INT NULL FK→Usuario | ID del usuario (null si no autenticado, ej: LoginFail) |
| NombreUsuario | NVARCHAR(50) | Snapshot del nombre — preserva trazabilidad si el usuario se elimina |
| TipoEvento | NVARCHAR(40) | Tipo de evento según enum TipoEventoBitacora |
| Modulo | NVARCHAR(40) | Módulo del sistema que generó el evento |
| Descripcion | VARBINARY(MAX), cifrado | Descripción con parámetros (truncada a 1000 caracteres por BO\_Bitacora antes de cifrarla) |
| Severidad | NVARCHAR(20) CHECK | Info | Warning | Error | Critical |
| IpAddress | VARBINARY(MAX), cifrado | IP del cliente (IPv4 o IPv6, obtenida de HttpContext.Request) |
| DVH | NVARCHAR(64) | Dígito verificador horizontal de la fila (sección 1.13) |

### 

### **2.3.3 Trazabilidad y Auditoría**

Para cualquier entidad (póliza, cliente, cotización) es posible rastrear: quién la creó (CreadoPor), cuándo (FechaCreacion), quién la modificó (ModificadoPor), cuándo (FechaModificacion), y el detalle de cada operación en EventoBitacora. Los índices sobre Fecha, UsuarioId y Modulo garantizan rendimiento en consultas de bitácora.

## 

## **2.4 Base de Datos**

### **2.4.1 Motor y Configuración**

SQL Server 2019+ (en producción, Azure SQL Edge). Base de datos: CotizadorSeguros. La cadena de conexión está encapsulada en la capa de acceso a datos (BaseDAL), no en Web.config, según lo pedido por la cátedra. No contiene credenciales en el código: BaseDAL la lee de la variable de entorno INSURMASTER_DB (en producción la carga el deploy en el app pool desde un secret del repositorio) y, sin ella, usa la base local de desarrollo. La aplicación se conecta con un usuario propio, insurmaster_app, con permisos mínimos (db_owner de la base, dbcreator para restaurar y lectura del historial de backups), no con sa.

Scripts (carpeta database/): CotizadorSeguros\_DDL.sql crea una base nueva completa (tablas, claves de cifrado, función fn\_HashDni, vistas e índices). Sobre una base existente se aplican en orden las migraciones 004 (seguridad usuario-familia-patente), 005 (idiomas y traducciones) y 006 (cifrado en el motor y DVH en todas las tablas); después del 006 hay que levantar la aplicación, que re-cifra los clientes, crea el índice único del DNI y calcula los dígitos verificadores. 003 crea los jobs de backup.

### 

### **2.4.2 Catálogo Inicial (DatosSemilla)**

Al iniciar la aplicación, Global.asax llama a DatosSemilla.Inicializar(), que primero completa la migración de una base existente si hace falta y después siembra los datos iniciales en cada grupo que esté vacío:

| Usuarios | webmaster, admin, supervisor, operador y operador2 (contraseñas que cumplen la política, guardadas con PBKDF2) |
| :---- | :---- |
| **Familias** | Operador (6 patentes), Supervisor (9), Administrador (19: todas salvo WEBMASTER, BLOQUEAR\_USUARIO y GESTIONAR\_INCIDENCIAS), Webmaster (4) |
| **Idiomas** | Español (por defecto) e inglés, con los textos de TraduccionesSemilla.cs |
| **Productos** | Auto Particular Standard ($50.000 base), Auto Comercial Flota ($80.000), Moto Standard ($30.000) |
| **Coberturas** | RC Básica (0%), Terceros Completos Plata (+15%), Terceros Completos Oro (+25%), Todo Riesgo Plata (+50%), Todo Riesgo Premium (+80%) |
| **Factores de riesgo** | Edad (5 rangos), Zona (CABA 1.30x / GBA 1.15x / INTERIOR 1.00x / RURAL 0.90x), Antigüedad vehículo (4 rangos), Tipo vehículo (10 tipos), Antecedentes (5 valores), Historial (2 valores) |
| **Descuentos** | PROMO\_BIENVENIDA 10%, MULTIPLE\_VEH 15%, FIDELIDAD 5%, PROMO\_OTONO $5.000 fijo, ESCALONADO\_PREMIUM 8%/4% escalonado |

### 

### **2.4.3 Integridad Referencial**

Todas las relaciones tienen FOREIGN KEY. CotizacionVehiculo, CotizacionDescuento, FactorRiesgoCliente y PolizaVehiculo usan ON DELETE CASCADE desde sus tablas maestras. Las demás FK no tienen CASCADE para preservar datos históricos.

### 

### **2.4.4 Índices de Rendimiento**

| Índice | Tabla | Columnas |
| ----- | ----- | ----- |
| UQ\_Cliente\_DniHash (único) | Cliente | DniHash (búsqueda y unicidad del DNI cifrado) |
| UX\_Componente\_Codigo (único) | Componente | Codigo WHERE Codigo IS NOT NULL |
| IX\_Vehiculo\_Cliente | Vehiculo | ClienteId WHERE Activo=1 |
| IX\_Cotizacion\_Cliente | Cotizacion | ClienteId |
| IX\_Cotizacion\_Estado | Cotizacion | Estado WHERE Activo=1 |
| IX\_Poliza\_Estado | Poliza | Estado WHERE Activo=1 |
| IX\_Poliza\_Cliente | Poliza | ClienteId WHERE Activo=1 |
| IX\_Poliza\_Vigencia | Poliza | FechaInicio, FechaFin |
| IX\_EndosoPoliza\_Poliza | EndosoPoliza | PolizaId, FechaEndoso DESC |
| IX\_EventoBitacora\_Fecha | EventoBitacora | Fecha DESC |
| IX\_EventoBitacora\_Usuario | EventoBitacora | UsuarioId, Fecha DESC |
| IX\_EventoBitacora\_Modulo | EventoBitacora | Modulo, Fecha DESC |
| IX\_PolizaVersion\_Poliza | PolizaVersion | PolizaId, NumeroRevision |
| IX\_Traduccion\_Idioma | Traduccion | IdiomaId |

### 

### **2.4.5 Mantenimiento**

* Reorganización de índices semanal (fragmentación \< 30%) y reconstrucción mensual (fragmentación \>= 30%).

* Estadísticas con AUTO\_UPDATE\_STATISTICS \= ON.

* El acceso a SQL Server debe estar restringido al servidor IIS mediante firewall.

## 

## **2.5 Multiidioma — Patrón Observer**

Todos los textos de las pantallas salen de la tabla Traduccion (clave → texto por idioma) y cada sesión tiene su propio idioma. El cambio es dinámico: el mismo request que recibe el cambio ya se muestra en el idioma nuevo.

| Pieza | Rol |
| ----- | ----- |
| BO/SujetoIdioma.cs | Sujeto (IObservable\<Idioma\>). Una instancia por request. CambiarIdioma(id) guarda la elección en la sesión y en una cookie, y notifica con OnNext a cada observer. Traducir(clave) resuelve idioma actual → idioma por defecto → clave. |
| GUI/PaginaTraducible.cs | Observer base de todas las páginas (IObserver\<Idioma\>). Al ser notificada recorre los controles y traduce los que llevan data-i18n="CLAVE"; expone T("CLAVE") para el HTML estático. |
| GUI/Site.Master | También observer: menú, selector de idioma y pie. |
| BO/BO\_Idioma.cs | ABM de idiomas y traducciones, validaciones, bitácora y caché de diccionarios por idioma. |
| BO/TraduccionesSemilla.cs | Textos de fábrica en español (por defecto) e inglés. En cada arranque inserta solo las claves que faltan, sin pisar lo editado desde el ABM. |
| GUI/Idiomas.aspx | ABM de idiomas y traducciones (patente ABM\_IDIOMA). |

### 

## **2.6 Filtros y Paginación**

Todas las pantallas de listado tienen una barra de filtros (texto libre más los combos que corresponden, con botones Buscar y Limpiar) y paginación de GridView (AllowPaging, PageIndexChanging). Al filtrar se vuelve a la primera página. Los botones de cada fila usan el Id del registro y no su posición en la grilla, así siguen funcionando en cualquier página.

| Pantalla | Filtros |
| ----- | ----- |
| Clientes | Apellido / nombre / DNI / email, validado |
| Vehículos | Patente / marca / modelo, tipo |
| Usuarios | Usuario / email, estado, familia |
| Pólizas | Número / cliente, estado, fechas |
| Cotizaciones | Número / cliente, estado |
| Productos, Descuentos | Texto, tipo |
| Coberturas | Texto, categoría |
| Factores de Riesgo | Texto, dentro de la solapa de cada tipo de factor |
| Familias, Patentes | Texto, origen (de sistema o propias) |
| Bitácora, Idiomas | Filtros propios (usuario, módulo, tipo, severidad, fechas; módulo y búsqueda) |
| BackupRestore, PolizaDetalle, Mantenimiento | Solo paginación |

### 

## **2.7 Servicio Web — Consulta de Identidad (RENAPER Simulado)**

La aplicación publica un servicio web SOAP (RenaperService.asmx) que simula la consulta de identidad del RENAPER. No se conecta a ningún organismo real, pero expone el mismo contrato que tendría una integración productiva y se consume como un servicio externo, a través de una referencia de servicio WCF (Connected Services/ServiceReference1, proxy RenaperServiceSoapClient).

| Operación | ConsultarPersona(dni) → PersonaRenaper |
| :---- | :---- |
| **Respuesta** | Encontrada, Dni, Nombre, Apellido, FechaNacimiento, Sexo, Nacionalidad, Fallecido, Mensaje |
| **Uso** | En el alta y la edición de clientes, el botón Consultar RENAPER completa nombre, apellido y fecha de nacimiento y define el campo Validado del cliente, que habilita cotizar. |
| **Padrón simulado** | Los DNI de los clientes sembrados devuelven sus datos. Otro documento devuelve datos derivados del propio número, con un año de nacimiento coherente con el tramo del DNI (tabla en `BO/Identidad/PadronSimulado.cs`); los múltiplos de 100 figuran como fallecidos. Un DNI de menos de 10 millones o entre 60 y 70 millones figura como no encontrado. La URL del servicio es configurable (`INSURMASTER_RENAPER_URL`) y por defecto es el padrón simulado local. |

### 

## **2.8 Importación y Exportación XML**

La tabla Cliente se puede exportar e importar en XML desde Clientes.aspx, con XmlSerializer (BO/ClienteXml.cs, BO\_Cliente.ExportarXml e ImportarXml). La exportación escribe los clientes activos en texto plano: la DAL los descifra al leer. La importación valida cada cliente (campos obligatorios, formatos, zona existente y DNI no repetido ni ya registrado) y es todo o nada: si un solo cliente tiene errores no se importa ninguno, y las altas corren dentro de una UnidadDeTrabajo, así que una falla a mitad de camino hace rollback de todo el archivo.

### 

## **2.9 Integración y Despliegue Continuo (CI/CD)**

Cada push a la rama master dispara el workflow .github/workflows/deploy.yml de GitHub Actions, que corre en un runner propio instalado en el servidor de producción:

1. Restaura los paquetes NuGet y compila la solución en Release.

2. Ajusta el Web.config publicado: apaga el modo debug y configura la URL del servicio RENAPER.

3. Publica en IIS: deja el sitio fuera de línea con app\_offline.htm, copia los archivos y reinicia el application pool.

4. Hace un smoke test de Login.aspx y RenaperService.asmx.

El sitio publicado es insurmaster.example.com. Si el runner está apagado, el deploy queda en cola hasta que vuelva.
