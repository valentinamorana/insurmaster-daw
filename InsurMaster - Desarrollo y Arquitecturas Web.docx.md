  
**UNIVERSIDAD ABIERTA INTERAMERICANA**

Facultad de Tecnología Informática

**TRABAJO PRÁCTICO FINAL**

**InsurMaster**

*Sistema de Gestión Digital de Productos de Seguros*

| Materia | Desarrollo y Arquitecturas Web |
| :---: | :---: |
| **Docente** | Ing. Claudio Milio |
| **Sede** | Centro | Comisión: 4A | Turno: Noche |

| Alumnos | Agustín Tamae Nakazato Ignacio Garcia Gimenez Valentina Morana |
| :---: | :---: |
| **Año** | 2026 |
| **Fecha de entrega** | 01 de Junio de 2026 |

**ÍNDICE DE CONTENIDOS**

[1\. PRIMERA ENTREGA	6](#heading=)

[1.1 Descripción del Negocio	6](#heading=)

[1.1.1 Propósito del Sistema	6](#heading=)

[1.1.2 Objetivos	6](#heading=)

[1.1.3 Impacto Esperado	6](#heading=)

[1.1.4 Gestiones Organizacionales	7](#heading=)

[1.1.5 Roles del Sistema	7](#heading=)

[1.2 Diseño de Pantallas	8](#heading=)

[1.2.1 Principios MDI Aplicados en la Arquitectura Web	8](#heading=)

[1.2.2 Estructura General de la Interfaz	8](#heading=)

[1.2.3 Tabla de Módulos y Pantallas por Rol	9](#heading=)

[1.2.4 Descripción Funcional de Pantallas Principales	9](#heading=)

[1.3 Políticas de Programación	10](#heading=)

[1.3.1 Nomenclatura y Convenciones	10](#heading=)

[1.3.2 Equivalencia de Nomenclatura de Capas	10](#heading=)

[1.3.3 Separación por Capas	10](#heading=)

[1.3.4 Principios SOLID Aplicados	11](#heading=)

[1.3.5 Normalización de Base de Datos — Tercera Forma Normal (3FN)	11](#heading=)

[1.4 Estrategia para Evitar Intrusos	11](#heading=)

[1.4.1 Autenticación	11](#heading=)

[1.4.2 Autorización	12](#heading=)

[1.4.3 Seguridad de Red	12](#heading=)

[1.4.4 Seguridad en Base de Datos	12](#heading=)

[1.4.5 Auditoría y Bitácora	12](#heading=)

[1.4.6 Seguridad Física y Lógica	12](#heading=)

[1.5 Nivel de Seguridad de Contraseñas	13](#heading=)

[1.5.1 Requisitos de Contraseñas	13](#heading=)

[1.5.2 BCrypt vs SHA-256 — Decisión de Diseño	13](#heading=)

[1.5.3 Funcionamiento de BCrypt con Salt — Flujo Paso a Paso	14](#heading=)

[1.6 Capas del Sistema y Patrones de Diseño	14](#heading=)

[1.6.1 Arquitectura N-Capas	14](#heading=)

[1.6.2 GUI — Capa de Presentación (CotizadorSeguros.GUI)	14](#heading=)

[1.6.3 BO — Capa de Negocio (CotizadorSeguros.BO)	15](#heading=)

[1.6.4 DAL — Capa de Acceso a Datos (CotizadorSeguros.DAL)	15](#heading=)

[1.6.5 Entity — Capa de Entidades (CotizadorSeguros.Entity)	15](#heading=)

[1.6.6 DB — Base de Datos (SQL Server)	16](#heading=)

[1.6.7 Los Cuatro Patrones de Diseño Utilizados	16](#heading=)

[1.7 Encriptación	17](#heading=)

[1.7.1 Algoritmo Utilizado: BCrypt	17](#heading=)

[1.7.2 Flujo de Encriptación Paso a Paso	18](#heading=)

[1.7.3 Verificación de Contraseña	18](#heading=)

[1.8 Diagrama de Clases	18](#heading=)

[1.8.1 Clases Principales y Relaciones	18](#heading=)

[1.9 Diagrama Entidad-Relación (DER)	19](#heading=)

[1.9.1 Tablas del Sistema	19](#heading=)

[1.9.2 Relaciones y Cardinalidades	20](#heading=)

[1.10 Política de Backup y Restore	21](#heading=)

[1.10.1 Nota sobre Implementación	21](#heading=)

[1.10.2 Estrategia de Respaldo Propuesta	21](#heading=)

[1.10.3 RTO y RPO	21](#heading=)

[1.10.4 Procedimiento de Restauración	21](#heading=)

[1.10.5 Scripts de Automatización	21](#heading=)

[1.11 Funcionamiento Conectado / Desconectado	22](#heading=)

[1.11.1 Modo Conectado (Online)	22](#heading=)

[1.11.2 Gestión de Transacciones	22](#heading=)

[1.11.3 Requisitos de Red	22](#heading=)

[1.11.4 Modo Offline	22](#heading=)

[1.12 Diagramas de Casos de Uso	23](#heading=)

[1.12.1 Actores del Sistema	23](#heading=)

[1.12.2 Caso de Uso: Login (CU-01)	23](#heading=)

[1.12.3 Caso de Uso: Emisión de Póliza (CU-05)	23](#heading=)

[1.12.4 Caso de Uso: Cotizar Seguro (CU-03)	24](#heading=)

[1.12.5 Caso de Uso: Reporte de Siniestro (CU-08)	24](#heading=)

[1.13 Dígitos Verificadores	26](#heading=)

[1.13.1 Propósito y Campos Afectados	26](#heading=)

[1.13.2 Algoritmo Módulo 11 — Teoría	26](#heading=)

[1.13.3 Implementación en el Proyecto	26](#heading=)

[2\. DOCUMENTACIÓN DEL SISTEMA	27](#heading=)

[2.1 Pantallas del Sistema	27](#heading=)

[Login.aspx — Autenticación	27](#heading=)

[Default.aspx — Dashboard / Inicio	27](#heading=)

[Clientes.aspx — Gestión de Clientes	27](#heading=)

[Vehiculos.aspx — Gestión de Vehículos	28](#heading=)

[Cotizar.aspx — Cotización de Seguros	28](#heading=)

[Polizas.aspx — Listado de Pólizas	28](#heading=)

[PolizaDetalle.aspx — Detalle y Gestión de Póliza	28](#heading=)

[Usuarios.aspx — Gestión de Usuarios	29](#heading=)

[Bitacora.aspx — Bitácora del Sistema	29](#heading=)

[MapaRiesgo.aspx — Mapa de Riesgo	29](#heading=)

[Logout.aspx — Cierre de Sesión	30](#heading=)

[ErrorPage.aspx — Página de Error	30](#heading=)

[2.2 Login y Autenticación — Análisis Técnico	30](#heading=)

[2.2.1 Flujo Técnico de Autenticación	30](#heading=)

[2.2.2 Protección de Sesión	30](#heading=)

[2.2.3 Logout Seguro	31](#heading=)

[2.3 Bitácora del Sistema	31](#heading=)

[2.3.1 Eventos Registrados	31](#heading=)

[2.3.2 Estructura de la Tabla EventoBitacora	31](#heading=)

[2.3.3 Trazabilidad y Auditoría	32](#heading=)

[2.4 Base de Datos	32](#heading=)

[2.4.1 Motor y Configuración	32](#heading=)

[2.4.2 Catálogo Inicial (SeedData)	32](#heading=)

[2.4.3 Integridad Referencial	33](#heading=)

[2.4.4 Índices de Rendimiento	33](#heading=)

[2.4.5 Mantenimiento	33](#heading=)

# **1\. PRIMERA ENTREGA**

## **1.1 Descripción del Negocio**

### **1.1.1 Propósito del Sistema**

InsurMaster es un sistema de información orientado a la gestión integral de seguros automotores. Su propósito fundamental es centralizar en una única plataforma web las operaciones de cotización, emisión, administración y seguimiento de pólizas de seguros para vehículos particulares, comerciales y motocicletas. El sistema está diseñado para ser utilizado por operadores, supervisores y personal de administración, permitiendo una gestión eficiente, trazable y segura de todos los procesos del negocio asegurador.

### **1.1.2 Objetivos**

Los objetivos del sistema InsurMaster son:

* Automatizar el proceso de cotización de seguros aplicando factores de riesgo paramétricos según edad del cliente, zona geográfica, tipo y antigüedad del vehículo.

* Gestionar el ciclo de vida completo de las pólizas: emisión, activación, suspensión, renovación, cambio de cobertura y cancelación mediante un sistema de endosos.

* Administrar carteras de clientes con sus vehículos, incluyendo validaciones de antecedentes y cálculo de perfiles de riesgo.

* Controlar el acceso al sistema mediante autenticación robusta con hashing BCrypt, control de intentos fallidos y bloqueo automático.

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
| Gestión de Usuarios | ABM de operadores con asignación de permisos por Familia/Permiso | Usuarios.aspx |
| Bitácora | Consulta de eventos auditados del sistema | Bitacora.aspx |
| Catálogos | Gestión de productos, coberturas, factores de riesgo y descuentos | Productos / Coberturas / FactoresRiesgo / Descuentos |

### 

### **1.1.5 Roles del Sistema**

Los siguientes roles están definidos en SeedData.cs e implementados en el sistema real:

| Rol | Permisos asignados | Descripción |
| ----- | ----- | ----- |
| Administrador | Todos los permisos (Familia Administrador) | Acceso total. Gestiona usuarios, catálogos, bitácora y todas las operaciones. |
| Supervisor | ABM\_CLIENTE, ABM\_VEHICULO, COTIZAR, EMITIR\_POLIZA, ENDOSAR\_POLIZA | Operaciones completas de negocio incluyendo endosos. No gestiona usuarios ni catálogos. |
| Operador | ABM\_CLIENTE, ABM\_VEHICULO, COTIZAR, EMITIR\_POLIZA | Gestión de clientes, vehículos, cotización y emisión. Sin acceso a endosos ni administración. |

Los permisos individuales definidos en el sistema son:

| ABM\_CLIENTE | Administración completa de clientes (alta, modificación, baja) |
| :---- | :---- |
| **ABM\_VEHICULO** | Administración completa de vehículos |
| **COTIZAR** | Realizar cotizaciones de seguros |
| **EMITIR\_POLIZA** | Emitir pólizas desde cotizaciones |
| **ENDOSAR\_POLIZA** | Realizar endosos sobre pólizas vigentes |
| **ABM\_COBERTURA** | Administración de tipos de cobertura |
| **ABM\_FACTOR** | Administración de factores de riesgo |
| **ABM\_PRODUCTO** | Administración de productos de seguro |
| **ABM\_DESCUENTO** | Administración de descuentos |
| **ABM\_USUARIO** | Administración de usuarios del sistema |
| **VER\_BITACORA** | Consulta de la bitácora del sistema |

## 

## **1.2 Diseño de Pantallas**

### **1.2.1 Principios MDI Aplicados en la Arquitectura Web**

InsurMaster es una aplicación web ASP.NET WebForms que aplica los conceptos del paradigma MDI (Multiple Document Interface) adaptados al contexto web mediante una Master Page (Site.Master) como 'ventana madre'. Esta actúa como contenedor unificado que provee la barra de navegación, el menú lateral con accesos a módulos según permisos, el encabezado con datos del usuario logueado y el pie de página. Cada página .aspx representa una 'ventana hija' que se renderiza dentro del ContentPlaceHolder de la Master Page.

### **1.2.2 Estructura General de la Interfaz**

La interfaz cuenta con tres zonas principales:

* Encabezado: logo, usuario activo y botón de logout.

* Navegación lateral: menú filtrado por permisos mediante UsuarioTienePermiso().

* Contenido central: formulario de cada módulo.

### 

### **1.2.3 Tabla de Módulos y Pantallas por Rol**

| Pantalla | Archivo | Administrador | Supervisor | Operador |
| ----- | ----- | ----- | ----- | ----- |
| Login | Login.aspx | ✓ | ✓ | ✓ |
| Dashboard | Default.aspx | ✓ | ✓ | ✓ |
| Clientes | Clientes.aspx | ✓ | ✓ | ✓ |
| Vehículos | Vehiculos.aspx | ✓ | ✓ | ✓ |
| Cotización | Cotizar.aspx | ✓ | ✓ | ✓ |
| Pólizas (listado) | Polizas.aspx | ✓ | ✓ | ✓ |
| Detalle de Póliza | PolizaDetalle.aspx | ✓ | ✓ | Solo lectura |
| Endosos | PolizaDetalle.aspx | ✓ | ✓ | ✗ |
| Usuarios | Usuarios.aspx | ✓ | ✗ | ✗ |
| Productos | Productos.aspx | ✓ | ✗ | ✗ |
| Coberturas | Coberturas.aspx | ✓ | ✗ | ✗ |
| Factores de Riesgo | FactoresRiesgo.aspx | ✓ | ✗ | ✗ |
| Descuentos | Descuentos.aspx | ✓ | ✗ | ✗ |
| Bitácora | Bitacora.aspx | ✓ | ✗ | ✗ |
| Mapa de Riesgo | MapaRiesgo.aspx | ✓ | ✓ | ✗ |
| Logout | Logout.aspx | ✓ | ✓ | ✓ |
| Error | ErrorPage.aspx | ✓ | ✓ | ✓ |

### 

### **1.2.4 Descripción Funcional de Pantallas Principales**

* Default.aspx: Inicio post-login con resumen de pólizas vigentes y accesos rápidos.

* Clientes.aspx: ABM de clientes. Búsqueda por apellido/nombre/DNI. Baja lógica (Activo=false).

* Cotizar.aspx: Wizard multi-paso. Selección de cliente, vehículos (hasta 20), producto, cobertura y descuentos. Muestra prima calculada antes de confirmar.

* Polizas.aspx: Grilla con filtros por estado. Botón emitir desde cotización. Descarga PDF de póliza.

* PolizaDetalle.aspx: Vista completa con historial de endosos. Botones contextuales según estado: Activar, Suspender, Cancelar, Renovar, Cambiar Cobertura.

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

* LSP: Permiso y Familia derivan de Componente y son intercambiables donde se requiere un Componente, manteniendo el contrato de TienePermiso().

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

BO\_Usuario.Login() valida credenciales comparando la contraseña ingresada contra el hash BCrypt almacenado con BCrypt.Net.BCrypt.Verify(). Tras 3 intentos incorrectos, la cuenta queda bloqueada (Bloqueado \= true). Solo un Administrador puede desbloquearla mediante BO\_Usuario.Desbloquear().

### 

### **1.4.2 Autorización**

Después del login, el sistema verifica permisos mediante el patrón Composite. La Master Page llama a UsuarioTienePermiso(string codigo) en cada carga de página. Los permisos se leen de Session\['Permisos'\] (lista de Componentes cargada al login) sin consultar la BD en cada request.

### 

### **1.4.3 Seguridad de Red**

El sistema opera sobre HTTPS (TLS 1.2+). Las credenciales nunca viajan en texto plano. La cadena de conexión a SQL Server se define en Web.config / App.config.

### 

### **1.4.4 Seguridad en Base de Datos**

Las contraseñas se almacenan exclusivamente como hashes BCrypt. Todos los accesos a la BD utilizan SqlParameter parametrizados, eliminando SQL Injection. Las constraints CHECK validan valores de enumeraciones a nivel de motor.

### 

### **1.4.5 Auditoría y Bitácora**

Toda operación significativa queda registrada en EventoBitacora. BO\_Bitacora es tolerante a fallos: si el insert falla, el error va a Trace.TraceError() sin interrumpir la operación principal. Se registran: LoginOk, LoginFail, Logout, Alta, Modificacion, Baja, Emision, Endoso, CambioPermiso. Cada evento incluye fecha, usuario, IP y descripción.

### 

### **1.4.6 Seguridad Física y Lógica**

Bajas lógicas (Activo=false) en lugar de físicas preservan trazabilidad histórica. La Master Page verifica Session\['IdUsuario'\] en cada request, redirigiendo al Login ante cualquier acceso no autenticado.

## 

## **1.5 Nivel de Seguridad de Contraseñas**

### **1.5.1 Requisitos de Contraseñas**

| Requisito | Valor | Implementación |
| ----- | ----- | ----- |
| Longitud mínima | 6 caracteres | BO\_Usuario.Alta() y CambiarPassword() validan password.Length \>= 6 |
| Almacenamiento | BCrypt hash con salt automático | BCrypt.Net.BCrypt.HashPassword(password) — work factor 10 (2^10 iteraciones) |
| Verificación | BCrypt.Verify() | Comparación tiempo-constante, resistente a timing attacks |
| Bloqueo por intentos | 3 intentos fallidos | IntentosFallidos \>= 3 → Bloqueado \= true, persiste en BD |
| Desbloqueo | Solo Administrador | BO\_Usuario.Desbloquear() — requiere permiso ABM\_USUARIO |
| Cambio de contraseña | Por el propio usuario o Admin | BO\_Usuario.CambiarPassword() — registrado en Bitácora |

### 

### **1.5.2 BCrypt vs SHA-256 — Decisión de Diseño**

La consigna de la materia hace referencia al uso de SHA-256 como mecanismo de encriptación de contraseñas. En InsurMaster se tomó la decisión de utilizar BCrypt en lugar de SHA-256 por las siguientes razones técnicas:

* SHA-256 es un algoritmo de hash genérico, diseñado para ser rápido. Esta velocidad lo hace vulnerable a ataques de fuerza bruta: un hardware moderno puede calcular miles de millones de hashes SHA-256 por segundo.

* BCrypt es un algoritmo específicamente diseñado para almacenamiento de contraseñas. Su work factor configurable (default 10 en este proyecto \= 2^10 \= 1024 iteraciones) lo hace intencionalmente lento, dificultando ataques de diccionario.

* BCrypt incorpora un salt aleatorio de 128 bits automáticamente en cada hash, eliminando la posibilidad de ataques de rainbow table, sin necesidad de gestionar el salt por separado.

En consecuencia, BCrypt es la práctica recomendada por OWASP para almacenamiento de contraseñas y es superior a SHA-256 para este propósito específico.

### 

### 

### **1.5.3 Funcionamiento de BCrypt con Salt — Flujo Paso a Paso**

**Paso 1:** Se genera automáticamente un salt aleatorio de 128 bits (22 caracteres base64).

**Paso 2:** Se aplica Eksblowfish con el work factor 10 (1024 iteraciones de setup de clave).

**Paso 3:** Se cifra la cadena fija 'OrpheanBeholderScryDoubt' con la clave expandida.

**Paso 4:** El resultado ($2a$10$\<salt\>\<hash\>) de 60 caracteres se almacena en PasswordHash.

| Operación | Código C\# | Resultado |
| ----- | ----- | ----- |
| Alta de usuario | BCrypt.Net.BCrypt.HashPassword('demoadmin-26') | $2a$10$xK8L9...mP3eQ... (60 chars) |
| Login exitoso | BCrypt.Net.BCrypt.Verify('demoadmin-26', hash) | true → sesión iniciada |
| Login fallido | BCrypt.Net.BCrypt.Verify('incorrecto', hash) | false → IntentosFallidos++ |
| Cambio contraseña | BCrypt.Net.BCrypt.HashPassword('nuevaClave\!') | Nuevo hash único, distinto al anterior |

## 

## **1.6 Capas del Sistema y Patrones de Diseño**

### **1.6.1 Arquitectura N-Capas**

InsurMaster implementa arquitectura N-Capas estricta organizada en cuatro proyectos independientes más el proyecto de presentación web.

### 

### **1.6.2 GUI — Capa de Presentación (CotizadorSeguros.GUI)**

Responsabilidades: Capturar entrada del usuario, invocar BO, presentar resultados, gestionar sesión web.

Tecnología: ASP.NET WebForms sobre .NET Framework. Clases: Login, Default, Clientes, Vehiculos, Cotizar, Polizas, PolizaDetalle, Usuarios, Productos, Coberturas, FactoresRiesgo, Descuentos, Bitacora, MapaRiesgo, ErrorPage, Logout (todas heredan de System.Web.UI.Page), Site (Master Page).

La GUI no contiene lógica de negocio ni accede directamente a la BD. Toda operación se delega a la capa BO. La sesión almacena IdUsuario, NombreUsuario y lista de Componentes.

### 

### **1.6.3 BO — Capa de Negocio (CotizadorSeguros.BO)**

Responsabilidades: Implementar reglas de negocio, coordinar flujos, aplicar validaciones de dominio y garantizar consistencia.

Clases principales: BO\_Usuario, BO\_Cliente, BO\_Cotizacion, BO\_Poliza, BO\_Producto, BO\_TipoCobertura, BO\_FactorRiesgo, BO\_Descuento, BO\_Vehiculo, BO\_Permiso, BO\_Bitacora, Auditoria, SeedData.

Subcarpetas: Builders/ (CotizacionBuilder, PolizaBuilder, ClienteBuilder, VehiculoBuilder), Descuentos/ (ICalculadorDescuento \+ 3 implementaciones \+ Factory), Endosos/ (IPolizaCommand \+ 7 comandos \+ PolizaCommandInvoker), Factories/ (ClienteFactory, PolizaFactory), Documentos/ (GeneradorPdfPoliza).

### 

### **1.6.4 DAL — Capa de Acceso a Datos (CotizadorSeguros.DAL)**

Responsabilidades: Abstraer el acceso a SQL Server, traducir entre objetos y filas, gestionar transacciones.

Clase base: BaseDAL (abstracta). Provee Leer(), Escribir(), EscribirEscalar(), IniciarTransaccion(), Confirmar(), Deshacer(). Clases concretas: DAL\_Usuario, DAL\_Cliente, DAL\_Vehiculo, DAL\_Cotizacion, DAL\_Poliza, DAL\_EndosoPoliza, DAL\_Bitacora, DAL\_Producto, DAL\_TipoCobertura, DAL\_FactorRiesgo, DAL\_Descuento, DAL\_Permiso.

Todo acceso a BD usa SqlParameter (sin concatenación de strings), eliminando SQL Injection.

### 

### **1.6.5 Entity — Capa de Entidades (CotizadorSeguros.Entity)**

Responsabilidades: Definir los objetos de dominio (POCOs) que circulan entre todas las capas. Esta capa no tiene dependencias hacia ninguna otra.

Entidades: Usuario, Cliente, Vehiculo, Cotizacion, CotizacionVehiculo, CotizacionDescuento, FactorRiesgoCliente, Poliza, PolizaVehiculo, EndosoPoliza, Producto, TipoCobertura, FactorRiesgo, Descuento, Componente (abstracta), Permiso, Familia, Sesion, EventoBitacora.

Interfaces: IAuditable. Enums: EstadoPoliza, EstadoCotizacion, TipoFactor, TipoDescuento, TipoEndoso, CategoriaCobertura, TipoEventoBitacora, SeveridadBitacora. Excepciones: ExcepcionLogin, ExcepcionNegocio, ExcepcionEstadoPoliza, ExcepcionEndoso.

### 

### **1.6.6 DB — Base de Datos (SQL Server)**

Base de datos CotizadorSeguros sobre SQL Server 2019+. Contiene 16 tablas operativas, 2 vistas (VW\_ClienteCompleto, VW\_PolizaActiva) y múltiples índices de rendimiento. Integridad referencial completa con FOREIGN KEY. Constraints CHECK para enumeraciones. Defaults para campos de auditoría.

### 

### **1.6.7 Los Cuatro Patrones de Diseño Utilizados**

**Patrón 1 — SINGLETON (Entity/Sesion.cs)**

Sesion implementa Singleton mediante Lazy\<T\> thread-safe y constructor privado. La instancia única se accede como Sesion.Instancia. Centraliza el estado del usuario autenticado (UsuarioActual, InicioSesion). Nota: en entorno web multi-usuario, la verificación de sesión real se realiza mediante HttpContext.Current.Session\['IdUsuario'\] (por usuario) en Auditoria.UsuarioActual().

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

Descuentos sembrados en base de datos por SeedData.cs:

| Código en BD | Nombre | Tipo | Valor |
| ----- | ----- | ----- | ----- |
| PROMO\_BIENVENIDA | Promo Bienvenida | Porcentaje | 10% |
| MULTIPLE\_VEH | Descuento Flota | Porcentaje | 15% |
| FIDELIDAD | Cliente Fidelizado | Porcentaje | 5% |
| PROMO\_OTONO | Promo Otoño (monto fijo) | Monto Fijo | $5.000 |
| ESCALONADO\_PREMIUM | Escalonado Premium | Escalonado | 8% base / 4% extra sobre prima \> $100.000 — requiere aprobación |

**Patrón 3 — COMMAND (BO/Endosos/)**

Los endosos implementan Command. IPolizaCommand define Ejecutar(Poliza) y Deshacer(Poliza). Comandos concretos: ActivarPolizaCommand, SuspenderPolizaCommand, CancelarPolizaCommand, RenovarPolizaCommand, CambiarCoberturaCommand, AltaVehiculoFlotaCommand, BajaVehiculoFlotaCommand. PolizaCommandInvoker mantiene un Stack con historial de hasta 10 comandos y permite DeshacerUltimo(). Cada comando registra su propio EndosoPoliza en la BD con snapshot del estado anterior.

**Patrón 4 — COMPOSITE (Entity/Componente.cs, Permiso.cs, Familia.cs)**

El sistema de permisos implementa Composite. Componente es la clase abstracta base. Permiso es la hoja (Leaf): TienePermiso() compara su propio código. Familia es el nodo compuesto: TienePermiso() delega recursivamente a cada hijo. UsuarioTienePermiso() es idéntico para ambos tipos.

## 

## **1.7 Encriptación**

### **1.7.1 Algoritmo Utilizado: BCrypt**

InsurMaster utiliza BCrypt (librería BCrypt.Net-Next) para hashing de contraseñas. No es cifrado reversible sino hash de una sola vía. BCrypt es deliberadamente lento para dificultar ataques de fuerza bruta. Ver sección 1.5.2 para la justificación de la elección frente a SHA-256.

### 

### **1.7.2 Flujo de Encriptación Paso a Paso**

**Paso 1:** Generación automática de salt aleatorio de 128 bits (22 chars en base64).

**Paso 2:** Expansión de clave Eksblowfish con work factor 10 (1024 iteraciones).

**Paso 3:** Cifrado de la cadena fija 'OrpheanBeholderScryDoubt' por 64 rondas.

**Paso 4:** Hash resultante: '$2a$10$\<22-chars-salt\>\<31-chars-hash\>' (60 chars total).

**Paso 5:** El string de 60 caracteres se almacena en Usuario.PasswordHash (NVARCHAR(200)).

### 

### **1.7.3 Verificación de Contraseña**

Al hacer login, BCrypt.Verify(passwordIngresada, hashAlmacenado) extrae el salt del hash almacenado, lo aplica a la contraseña ingresada y compara los resultados en tiempo constante. No existe forma de recuperar la contraseña original desde el hash.

## 

## **1.8 Diagrama de Clases**

### **1.8.1 Clases Principales y Relaciones**

A continuación se presenta la estructura de clases del sistema InsurMaster con sus relaciones y responsabilidades:

| \<\<interface\>\> IAuditable |
| ----- |
| \+ FechaCreacion : DateTime \+ FechaModificacion : DateTime? \+ CreadoPor : int? \+ ModificadoPor : int? \+ Activo : bool |

| \<\<abstract\>\> Componente | Permiso (Leaf) | Familia (Composite) | Usuario |
| ----- | ----- | ----- | ----- |
| \+ abstract Codigo \+ abstract TienePermiso() | \+ Codigo \+ TienePermiso() | \+ Hijos : List\<Comp\> \+ TienePermiso() | \+ NombreUsuario \+ PasswordHash \+ Bloqueado \+ IntentosFallidos |

| Cliente | Cotizacion | Poliza | Vehiculo |
| ----- | ----- | ----- | ----- |
| \+ Dni \+ Nombre \+ Edad (calc) | \+ NumeroCotizacion \+ PrimaFinal \+ Estado : enum | \+ NumeroPoliza \+ Prima \+ Estado : enum → 1:N EndosoPoliza | \+ Patente \+ Marca \+ Anio (calc) |

## 

## **1.9 Diagrama Entidad-Relación (DER)**

### **1.9.1 Tablas del Sistema**

| Tabla | PK | FKs principales | Descripción |
| ----- | ----- | ----- | ----- |
| Usuario | Id INT IDENTITY | CreadoPor→Usuario | Usuarios con credenciales, estado de bloqueo e intentos fallidos |
| Componente | Id INT IDENTITY | CreadoPor→Usuario | Permisos y Familias. TipoComponente CHECK constraint |
| FamiliaHijo | FamiliaId+HijoId (compuesta) | FamiliaId→Componente, HijoId→Componente | Jerarquía Composite: permisos por familia |
| UsuarioComponente | UsuarioId+ComponenteId (compuesta) | UsuarioId→Usuario, ComponenteId→Componente | Asignación de permisos/familias a usuarios |
| Producto | Id INT IDENTITY | CreadoPor→Usuario | Catálogo: tipo de seguro, prima base, restricciones |
| TipoCobertura | Id INT IDENTITY | CreadoPor→Usuario | RC / Terceros / Todo Riesgo con % prima y suma asegurada |
| FactorRiesgo | Id INT IDENTITY | CreadoPor→Usuario | Multiplicadores por tipo y clave string. UNIQUE(Tipo,Clave) |
| Descuento | Id INT IDENTITY | CreadoPor→Usuario | PORCENTAJE / MONTO\_FIJO / ESCALONADO con vigencia. UNIQUE(Codigo) |
| Cliente | Id INT IDENTITY | CreadoPor→Usuario | Asegurados con DNI único, antecedentes y perfil de riesgo |
| Vehiculo | Id INT IDENTITY | ClienteId→Cliente | Vehículos con patente única, tipo, valor mercado y asegurado |
| Cotizacion | Id INT IDENTITY | ClienteId, ProductoId, TipoCoberturaId | Cotizaciones con prima calculada, factores y vigencia |
| CotizacionVehiculo | Id INT IDENTITY | CotizacionId (CASCADE), VehiculoId | Vehículos por cotización con factores individuales |
| CotizacionDescuento | Id INT IDENTITY | CotizacionId (CASCADE), DescuentoId | Descuentos aplicados con monto calculado |
| FactorRiesgoCliente | Id INT IDENTITY | CotizacionId (CASCADE, UNIQUE) | Factores del cliente: edad, antecedentes, historial y total |
| Poliza | Id INT IDENTITY | CotizacionId, ClienteId, ProductoId | Pólizas con estado, forma de pago y fechas |
| PolizaVehiculo | Id INT IDENTITY | PolizaId (CASCADE), VehiculoId | Vehículos cubiertos con fecha de baja opcional |
| EndosoPoliza | Id INT IDENTITY | PolizaId, EmitidoPor→Usuario | Historial de modificaciones con snapshots JSON |
| EventoBitacora | Id INT IDENTITY | UsuarioId→Usuario (nullable) | Log de auditoría: tipo, módulo, descripción, severidad, IP |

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
| Usuario → Componente | M:N (vía UsuarioComponente) | Un usuario puede tener múltiples permisos/familias |
| Familia → Componente | M:N (vía FamiliaHijo) | Una familia puede contener múltiples permisos/familias (recursivo) |

## 

## **1.10 Política de Backup y Restore**

### **1.10.1 Nota sobre Implementación**

**⚠** *Los scripts de SQL Server Agent Job, archivos .bat o cualquier artefacto de automatización de backups no están incluidos en el repositorio del proyecto. La política descripta a continuación es una propuesta técnica para entorno de producción.*

### 

### **1.10.2 Estrategia de Respaldo Propuesta**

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

**⚠** *Scripts de SQL Server Agent Job para programar los backups automáticos no implementados. Incluir en esta sección el T-SQL de creación del job con los pasos de backup full, diferencial y de log.*

## 

## **1.11 Funcionamiento Conectado / Desconectado**

### **1.11.1 Modo Conectado (Online)**

InsurMaster opera en modo completamente conectado. Cada operación realiza llamadas a SQL Server en tiempo real. BaseDAL gestiona conexiones con el patrón abrir-usar-cerrar mediante bloques using. El pool de conexiones de ADO.NET reutiliza conexiones físicas minimizando la latencia.

### 

### **1.11.2 Gestión de Transacciones**

Para operaciones críticas que afectan múltiples tablas (emisión de póliza: inserta en Poliza, PolizaVehiculo y EndosoPoliza, y actualiza Cotizacion), BaseDAL provee IniciarTransaccion(), Confirmar() y Deshacer(). Si cualquier operación falla, el rollback revierte todos los cambios parciales.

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
| SQL Server | Secundario (sistema) | Almacena y recupera todos los datos del sistema. |  |

### 

### **1.12.2 Caso de Uso: Login (CU-01)**

| Nombre | CU-01: Autenticación de Usuario |
| :---- | :---- |
| **Actores** | Todos los usuarios (Administrador, Supervisor, Operador) |
| **Precondiciones** | El usuario existe en tabla Usuario con Activo=true y Bloqueado=false |
| **Postcondiciones** | Sesión iniciada con IdUsuario, NombreUsuario y lista de permisos en Session\[\]. Evento LoginOk en bitácora. |
| **Flujo Principal** | 1→ Accede a Login.aspx  2→ Ingresa credenciales  3→ GUI invoca BO\_Usuario.Login()  4→ BO valida existencia y estado  5→ BCrypt.Verify(password, hash)  6→ Resetea IntentosFallidos  7→ Inicializa sesión  8→ Redirección a Default.aspx |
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
| **Actores** | Supervisor, Administrador (requiere permiso DENUNCIAR\_SINIESTRO) |
| **Módulo asociado** | Siniestros.aspx (a implementar) |
| **Descripción** | Permite registrar la denuncia de un siniestro sobre un vehículo cubierto por una póliza vigente. El siniestro queda en estado 'Denunciado' para su posterior evaluación y liquidación. |
| **Precondiciones** | Usuario tiene permiso DENUNCIAR\_SINIESTRO. Póliza existe con Activo=true y Estado ∈ {Vigente, Renovada}. Vehículo cubierto (PolizaVehiculo con FechaBaja IS NULL). Fecha del siniestro dentro del período de vigencia. |
| **Postcondiciones** | Siniestro creado con NumeroSiniestro único y Estado=Denunciado. Cliente.CantidadSiniestros incrementado en 1\. Evento Alta registrado en EventoBitacora. |

Diseño de la Entidad Siniestro — Campos de la tabla:

| Campo | Tipo SQL | Descripción |  |
| ----- | ----- | ----- | ----- |
| Id | INT IDENTITY PK | Identificador único |  |
| NumeroSiniestro | NVARCHAR(50) UNIQUE NOT NULL | Número único. Formato: SIN-yyyyMMddHHmmss-xxx |  |
| PolizaId | INT NOT NULL FK→Poliza | Póliza sobre la que se denuncia |  |
| VehiculoId | INT NOT NULL FK→Vehiculo | Vehículo involucrado en el siniestro |  |
| FechaSiniestro | DATETIME NOT NULL | Fecha y hora del siniestro |  |
| TipoSiniestro | NVARCHAR(30) NOT NULL | CHECK: CHOQUE / ROBO\_TOTAL / ROBO\_PARCIAL / INCENDIO / GRANIZO / INUNDACION / OTRO |  |
| MontoEstimado | DECIMAL(18,2) NULL | Estimación inicial de daños (puede ser null) |  |
| Estado | NVARCHAR(30) NOT NULL | CHECK: Denunciado / EnInvestigacion / Aprobado / Rechazado / Liquidado / Cerrado |  |

Excepciones del Caso de Uso CU-08:

| Excepción | Origen | Manejo |
| ----- | ----- | ----- |
| Póliza no existe o inactiva | BO\_Siniestro.Denunciar() | ExcepcionNegocio → mensaje al usuario |
| Póliza en estado no vigente | BO\_Siniestro.Denunciar() | ExcepcionEstadoPoliza → mensaje con estado actual |
| Vehículo no cubierto | BO\_Siniestro.Denunciar() | ExcepcionNegocio → listar vehículos cubiertos |
| Fecha fuera de período de vigencia | BO\_Siniestro.Denunciar() | ExcepcionNegocio → indicar período válido |
| Fallo en base de datos | DAL\_Siniestro.Alta() | SqlException → rollback → ErrorPage.aspx |

## 

## **1.13 Dígitos Verificadores**

### **1.13.1 Propósito y Campos Afectados**

Los dígitos verificadores permiten detectar errores de transcripción en números de identificación. En InsurMaster el concepto aplica a los números de documento (DNI) de clientes y potencialmente a los números de póliza/cotización.

### 

### **1.13.2 Algoritmo Módulo 11 — Teoría**

**Paso 1:** Tomar los dígitos del número (ej: DNI \= 3 0 4 5 6 7 8 9).

**Paso 2:** Multiplicar cada dígito de derecha a izquierda por los pesos 2, 3, 4, 5, 6, 7, 2, 3... (cíclico).

**Paso 3:** Sumar todos los productos.

**Paso 4:** Calcular el resto: suma MOD 11\.

**Paso 5:** DV \= 11 \- resto. Si DV \= 11 → dígito \= 0; si DV \= 10 → dígito \= X.

### 

### **1.13.3 Implementación en el Proyecto**

**⚠** *No existe ninguna clase en el código fuente que implemente el algoritmo Módulo 11\. La validación de DNI en la base de datos se realiza únicamente mediante la constraint UNIQUE (UQ\_Cliente\_Dni), que garantiza unicidad pero no calcula ni verifica dígito verificador. Para implementarlo, agregar la clase VerificadorDNI.cs en CotizadorSeguros.BO con el método bool Validar(string dni) que aplique el algoritmo Módulo 11 y llamarla desde BO\_Cliente antes de hacer el Alta.*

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

| Objetivo | ABM de clientes asegurados con búsqueda por DNI/Nombre/Apellido. |
| :---- | :---- |
| **Controles / Botones** | GridView, formulario (DNI, Nombre, Apellido, FechaNacimiento, Email, Teléfono, CP), botones Alta/Editar/Baja. |
| **Validaciones** | DNI único (UQ\_Cliente\_Dni). Baja lógica (Activo=false). |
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
| **Controles / Botones** | GridView, filtros de búsqueda, panel de emisión (?emitir=\<id\>), BtnEmitir, DdlFormaPago. |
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

| Objetivo | ABM de usuarios con asignación de permisos (requiere ABM\_USUARIO). |
| :---- | :---- |
| **Controles / Botones** | GridView usuarios, formulario alta (NombreUsuario, Email, Password), panel de Componentes, BtnDesbloquear. |
| **Validaciones** | Password mínimo 6 caracteres. NombreUsuario único. |
| **Flujo de navegación** | Usuarios → Usuarios |

### 

### **Bitacora.aspx — Bitácora del Sistema**

| Objetivo | Consulta de eventos de auditoría (requiere VER\_BITACORA). Solo lectura. |
| :---- | :---- |
| **Controles / Botones** | DatePicker desde/hasta, DropDownList módulos/tipos, TextBox usuario, BtnBuscar, GridView paginado. |
| **Validaciones** | Solo lectura. No permite modificar registros. |
| **Flujo de navegación** | Bitacora → Bitacora |

### 

### **MapaRiesgo.aspx — Mapa de Riesgo**

| Objetivo | Visualización de factores de riesgo por zona geográfica. |
| :---- | :---- |
| **Controles / Botones** | Mapa interactivo, selector de tipo de factor, tabla de multiplicadores. |
| **Validaciones** | Solo lectura. |
| **Flujo de navegación** | MapaRiesgo → FactoresRiesgo |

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

## **2.2 Login y Autenticación — Análisis Técnico**

### **2.2.1 Flujo Técnico de Autenticación**

Login.aspx.cs captura credenciales y delega a BO\_Usuario.Login(). La capa BO valida existencia (DAL\_Usuario.ObtenerPorNombre()), estado Activo y no Bloqueado, y verifica con BCrypt.Verify(). En éxito: resetea IntentosFallidos, actualiza UltimoAcceso, inicializa Sesion y almacena en Session\[\]. En fallo: IntentosFallidos++, Bloqueado si \>= 3\.

### 

### **2.2.2 Protección de Sesión**

La Master Page verifica Session\['IdUsuario'\] en cada Page\_Load. Sin sesión válida, redirige a Login.aspx. La sesión expira tras 20 minutos de inactividad (configurable en Web.config). Al expirar, el próximo request redirige al Login.

### 

### **2.2.3 Logout Seguro**

Logout.aspx invoca BO\_Usuario.Logout() que registra el evento en bitácora y llama a Sesion.Instancia.Limpiar(). La GUI debe invocar Session.Abandon() para destruir todos los datos de sesión en el servidor, previniendo acceso por historial del navegador.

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
| Sistema | Info | Sistema | Eventos de infraestructura (definido en enum, sin uso actual) |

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
| Descripcion | NVARCHAR(1000) | Descripción con parámetros (truncada a 1000 chars por BO\_Bitacora.Truncar()) |
| Severidad | NVARCHAR(20) CHECK | Info | Warning | Error | Critical |
| IpAddress | NVARCHAR(45) | IP del cliente (IPv4 o IPv6, obtenida de HttpContext.Request) |

### 

### **2.3.3 Trazabilidad y Auditoría**

Para cualquier entidad (póliza, cliente, cotización) es posible rastrear: quién la creó (CreadoPor), cuándo (FechaCreacion), quién la modificó (ModificadoPor), cuándo (FechaModificacion), y el detalle de cada operación en EventoBitacora. Los índices sobre Fecha, UsuarioId y Modulo garantizan rendimiento en consultas de bitácora.

## 

## **2.4 Base de Datos**

### **2.4.1 Motor y Configuración**

SQL Server 2019+. Base de datos: CotizadorSeguros. Cadena de conexión: 'CotizadorSegurosContext' en Web.config/App.config. BaseDAL lanza InvalidOperationException si no encuentra la configuración.

### 

### **2.4.2 Catálogo Inicial (SeedData)**

Al iniciar la aplicación, Global.asax llama a SeedData.Inicializar(), que siembra datos iniciales solo si la base está vacía:

| Usuarios | admin / admin@cotizador.com / hash BCrypt de 'demoadmin-26' |
| :---- | :---- |
| **Familias** | Operador (4 permisos), Supervisor (5 permisos), Administrador (11 permisos) |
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
| IX\_Cliente\_Apellido\_Nombre | Cliente | Apellido, Nombre WHERE Activo=1 |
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

### 

### **2.4.5 Mantenimiento**

* Reorganización de índices semanal (fragmentación \< 30%) y reconstrucción mensual (fragmentación \>= 30%).

* Estadísticas con AUTO\_UPDATE\_STATISTICS \= ON.

* El acceso a SQL Server debe estar restringido al servidor IIS mediante firewall.