# InsurMaster — Sistema de Gestión Digital de Productos de Seguros

> Trabajo Práctico Final — **Metodologías y Desarrollos Web** (UAI)
> ASP.NET WebForms · .NET Framework 4.8 · SQL Server · ADO.NET (sin Entity Framework)

---

## 1. Descripción del negocio

**InsurMaster** es un sistema de información para la **gestión integral de seguros automotores**.
Centraliza en una única plataforma web las operaciones de **cotización, emisión, administración y
seguimiento de pólizas** para vehículos particulares, comerciales y motocicletas.

El núcleo del negocio es el **cotizador**: calcula la prima aplicando **factores de riesgo
paramétricos** (edad del cliente, zona geográfica, antigüedad y tipo de vehículo, antecedentes e
historial) y **descuentos** configurables, sin tocar el código. A partir de una cotización se
**emite la póliza**, que luego evoluciona mediante **endosos** (activar, suspender, cancelar,
renovar, cambiar cobertura, alta/baja de vehículos de flota) con **versionado inmutable**.

El sistema está pensado para cuatro perfiles —**Operador, Supervisor, Administrador y Webmaster**—
con foco en que la operación sea **trazable y segura**: bitácora de auditoría, control de acceso
por patentes y familias, dígitos verificadores de integridad y política de backup/restore.

---

## 2. Stack tecnológico

| Capa | Tecnología |
|------|-----------|
| Presentación | ASP.NET **WebForms** (.NET Framework 4.8), Master Page, Bootstrap 5.3 (archivos locales en `Content/` y `Scripts/`, sin NuGet) |
| Servicios | **ASMX/SOAP** (servicio propio) consumido con **WCF** (referencia de servicio) |
| Negocio | C# (biblioteca de clases) |
| Acceso a datos | **ADO.NET puro** (`SqlConnection`/`SqlCommand`/`SqlDataAdapter`), sin ORM |
| Base de datos | **SQL Server** 2019+ (producción: Azure SQL Edge) |
| Seguridad | PBKDF2 (HMAC-SHA256), cifrado AES-256 en el motor (`ENCRYPTBYKEY`), SHA-256 (dígitos verificadores) |
| Deploy | GitHub Actions con runner propio → IIS ([insurmaster.clustermagico.com](https://insurmaster.clustermagico.com)) |

---

## 3. Arquitectura por capas

Solución en **4 capas** (más la base de datos), cada una en su propio proyecto de Visual Studio:

```
CotizadorSeguros.GUI     → Presentación (páginas .aspx, Master Page, PaginaSegura)
CotizadorSeguros.BO      → Lógica de negocio (BO_*, patrones, seguridad)
CotizadorSeguros.DAL     → Acceso a datos (DAL_*, BaseDAL, cifrado, transacciones)
CotizadorSeguros.Entity  → Entidades de dominio (POCOs, enums, excepciones)
database/                → Scripts SQL (DDL consolidado, migraciones, jobs de backup)
```

**Patrones de diseño** (en `CotizadorSeguros.BO`):

- **Strategy** — cálculo de descuentos (`Descuentos/ICalculadorDescuento` + estrategias + factory).
- **Command** — endosos de póliza (`Endosos/IPolizaCommand` + 7 comandos con `Ejecutar()`/`Deshacer()` +
  `PolizaCommandInvoker`). `GUI/PolizaDetalle.aspx` guarda un invoker por póliza en `Session` y ejecuta
  todos los endosos a través de él; el botón **Deshacer último endoso** llama a
  `BO_Poliza.DeshacerUltimoEndoso`, que revierte el comando bajo la misma `UnidadDeTrabajo` y lock de
  integridad que el endoso (DVH/DVV de la póliza, nueva revisión inmutable en `PolizaVersion` con el ajuste
  inverso) y marca el endoso como revertido (columna *Revertido* del historial). Solo se puede deshacer el
  **último endoso no revertido** de la póliza (si otro usuario endosó después, no se puede); el historial
  guarda hasta 10 comandos y un comando entra o sale de él recién cuando la transacción se confirmó.
- **Composite** — árbol de seguridad Usuario–Familia–Patente (`Entity/Componente`, `Familia`, `Patente`).
- **Builder** — construcción de entidades complejas (`Builders/`): `CotizacionBuilder` y `PolizaBuilder`
  (cotizar/emitir) y `VehiculoBuilder` (alta y modificación de vehículos en `GUI/Vehiculos.aspx`).
- **Observer** — multiidioma: `BO/SujetoIdioma` (`IObservable<Idioma>`) notifica a las páginas y al master (`GUI/PaginaTraducible`, `Site.Master`, `IObserver<Idioma>`) cuando cambia el idioma.
- Complementarios: **Factory** (`Factories/PolizaFactory`: póliza a partir de una cotización), **Unit of Work** (`DAL/UnidadDeTrabajo`), **Layer Supertype** (`DAL/BaseDAL`).

---

## 4. Puntos de las entregas

### 🔹 Primera entrega

| Punto de la consigna | Dónde está |
|----------------------|-----------|
| **Descripción del negocio** (propósito, objetivos, roles) | Este README §1 · informe §1.1 |
| **Diseño de pantallas** (MDI con Master Page, módulos por rol) | `GUI/Site.Master`, `*.aspx` · informe §1.2 |
| **Políticas de programación** (nomenclatura, capas, 3FN) | Todo el código · informe §1.3, §1.6 |
| **Estrategia para evitar intrusos** (autenticación, red, BD, auditoría, física) | `BO/BO_Usuario`, `GUI/PaginaSegura`, `DAL/BaseDAL` · informe §1.4 |
| **Nivel de seguridad de contraseñas** (mín. 8 + complejidad, hash+salt, sin MD5) | `BO/BO_Usuario.ValidarPoliticaPassword`, `BO/Hashing.cs` · informe §1.5 |
| **Capas del sistema** (GUI/BLL/DAL/BE/DB + 4 patrones) | Solución completa · informe §1.6 |
| **Encriptación** (hash de contraseñas + cifrado reversible) | `BO/Hashing.cs`, `DAL/BaseDAL.cs` (`Cifrar`/`Descifrar`, claves del motor) · informe §1.7 |
| **Diagrama de clases** | `Entity/ClassDiagram1.cd` · informe §3.1 |
| **DER** (todas las tablas y relaciones) | `database/CotizadorSeguros_DDL.sql` · informe §3.2 |
| **Política de backup y restore** (RTO/RPO, full/diferencial/log) | `database/003_backup_jobs.sql`, `GUI/BackupRestore.aspx` · informe §1.8 |
| **Conectado / desconectado** (sin Entity Framework) | `DAL/BaseDAL` (using/pooling + DataTable + transacciones) · informe §1.9 |
| **Diagrama de casos de uso** | informe §3.3 |
| **Dígitos verificadores** (DVH/DVV de integridad de la BD) | `BO/VerificadorIntegridad.cs` · informe §1.10 |
| **Pantallas** (Login, Bitácora, gestión de BD, etc.) | `GUI/*.aspx` · informe §2.1 |

### 🔹 Segunda entrega (mejoras + devolución de la cátedra)

| Mejora | Implementación |
|--------|----------------|
| **Hashing PBKDF2** (HMAC-SHA256, 100.000 iteraciones, sal de 16 bytes) en reemplazo de SHA-256 simple | `BO/Hashing.cs` |
| **Cifrado reversible AES-256** de datos sensibles del cliente | Desde la tercera entrega lo hace SQL Server con sus claves (ver abajo). `DAL/CifradoAes.cs` (CBC + PKCS7) es legado: solo descifra los clientes de una base anterior al migrarla |
| **Integridad DVH/DVV** + **lockdown**: si se manipula la BD por fuera, solo el Webmaster entra | `BO/VerificadorIntegridad.cs`, `GUI/Global.asax.cs` |
| **Pantalla de Mantenimiento**: al romperse el sistema, el Webmaster solo puede **restaurar** o **recalcular** (sin navegar) | `GUI/Mantenimiento.aspx(.cs)` |
| **Mensaje "sistema no disponible"** (no revela que es una inconsistencia de datos) | `BO/BO_Usuario.cs` |
| **Conexión encapsulada en la DAL** (no en Web.config) | `DAL/BaseDAL.cs` |
| **Filtros de bitácora** (usuario, módulo, tipo, severidad, fechas, paginación) | `DAL/DAL_Bitacora.cs` (`FiltroBitacora`) |
| **Versionado inmutable de pólizas** (`PolizaVersion`, append-only) | `Entity/PolizaVersion.cs`, `BO/BO_Poliza.cs` |
| **Casos de uso de seguridad/backup** documentados (CU-07/08/09) | informe §3.3 |
| **Servicio web SOAP** de consulta de identidad (RENAPER simulado), consumido desde el ABM de clientes | `GUI/RenaperService.asmx(.cs)`, `GUI/Connected Services/ServiceReference1` |
| **Multiidioma con patrón Observer** + ABM de idiomas y traducciones | `BO/SujetoIdioma.cs`, `BO/BO_Idioma.cs`, `GUI/PaginaTraducible.cs`, `GUI/Idiomas.aspx` · §8 |

### 🔹 Tercera entrega (Clase 13/8)

| Pedido | Implementación |
|--------|----------------|
| **Encriptación de todas las tablas** | Clave AES-256 del motor (master key → certificado `CertInsurMaster` → clave `ClaveInsurMaster`); 32 columnas sensibles en 21 tablas · `DAL/BaseDAL.cs` (`Cifrar`/`Descifrar`) |
| **Decrypt con SQL** | `DECRYPTBYKEYAUTOCERT` desde SSMS y la vista `VW_ClienteCompleto` · `database/CotizadorSeguros_DDL.sql` |
| **DVH/DVV en todas las tablas** | 35 tablas; cada escritura (fila + DVH + DVV) es atómica y serializada por tabla · `DAL/DigitoVerificadorFila.cs`, `BaseDAL.EscribirSellado` |
| **Filtros y paginación en todas las páginas** | Barra de filtros + `GridView` paginado en todos los listados · `GUI/*.aspx` |
| **Probar familia-patente** | Herencia anidada, ciclos y revocación sin re-login, probados |
| **XML (import/export de una tabla)** | Clientes; el import es todo o nada (`UnidadDeTrabajo`) · `BO/BO_Cliente.cs` |
| Mejoras | DNI único garantizado por la base (`Cliente.DniHash`); verificación de integridad reutilizada 60 s en el login |

> El detalle (técnico y el marco teórico de Scrum/XP y CORBA) está en `docs/Entrega Clase 13-8.md`.

### 🔹 Mejoras posteriores (QA y usabilidad)

| Mejora | Implementación |
|--------|----------------|
| **Backups automáticos** al iniciar sesión (todos los roles) y **cada 24 h** aunque nadie entre; intervalo configurable y archivos rotativos (ver §6) | `BO/BO_Backup.cs`, `BO/BackupProgramado.cs`, `GUI/Login.aspx.cs`, `GUI/BackupRestore.aspx` |
| **Export XML filtrado**: exporta solo los clientes de la búsqueda; sin filtro pide confirmación | `GUI/Clientes.aspx.cs`, `BO/BO_Cliente.ExportarXml` |
| **Import XML reactiva clientes dados de baja** (mismo registro, conserva historial) en vez de rechazar el DNI | `BO/BO_Cliente.ImportarXml` |
| **Campos de fecha en AAAA/MM/DD** (filtros y formularios) con calendario; las grillas y los PDF muestran las fechas con el formato del idioma (RF-10) | `GUI/PaginaTraducible.cs`, `BO/Formato.cs`, `GUI/Scripts/fechas.js` |
| **Orden por columna** en Bitácora, Clientes, Cotizaciones, Pólizas y Usuarios (click: menor a mayor, otro click invierte) | `GUI/PaginaTraducible.cs` (`Ordenar`, `AlternarOrden`), `DAL/DAL_Bitacora.cs` |
| **Paginador de la bitácora** (antes no se veían los eventos desde el 51) | `GUI/Bitacora.aspx` (`AllowCustomPaging`) |
| **Dashboard** con indicadores, gráficos (cotizaciones/pólizas por mes, clientes por zona), accesos rápidos y actividad reciente, según permisos | `GUI/Default.aspx(.cs)` |
| **Mapa de zonas** con el contorno real de Argentina, CABA y GBA trazados por General Paz, Riachuelo y la costa, detalle del AMBA y zonas sin área (RURAL) en la leyenda | `BO/MapaZonas.cs`, `GUI/FactoresRiesgo.aspx` |
| **Login rediseñado** (panel de marca, íconos, mostrar contraseña) y **checkboxes** con el mismo diseño en toda la app | `GUI/Login.aspx`, `GUI/PaginaTraducible.EstilarCheckBoxes`, `Content/Site.css` |
| Usuarios: se quitó la asignación de **patentes sueltas** (solo familias; las existentes se conservan) | `GUI/Usuarios.aspx(.cs)` |

### 🔹 Seguridad de usuarios, asistente y RENAPER (RF-01 a RF-05)

| Requerimiento | Implementación |
|---------------|----------------|
| **RF-01 Bloqueo manual**: el webmaster bloquea y desbloquea usuarios e IP, con motivo y registro en la bitácora. Quien administra usuarios no puede levantar un bloqueo manual | `BO/BO_Usuario.cs` (`BloquearManual`, `DesbloquearManual`), `GUI/SeguridadUsuarios.aspx` |
| **RF-02 Intentos de login**: cada intento queda registrado (usuario escrito e IP cifrados), con filtros y exportación a PDF | `BO/BO_IntentoLogin.cs`, `GUI/SeguridadUsuarios.aspx` |
| **RF-03 Actividad sospechosa**: muchos fallos o muchos usuarios probados desde una IP la bloquean un tiempo; un usuario con forma de inyección SQL se avisa en la bitácora y en el tablero | `BO/DetectorActividadSospechosa.cs`, `BO/IpCliente.cs` |
| **RF-04 Asistente de ayuda**: contesta por palabras clave, según la patente de quien pregunta, en español e inglés; las respuestas se administran | `BO/BO_Chatbot.cs`, `GUI/Chatbot.ashx`, `GUI/ChatbotRespuestas.aspx` · ver "Asistente de ayuda" |
| **RF-05 RENAPER desacoplado**: la consulta de identidad pasa por una interfaz, con un padrón simulado coherente con los datos de demo | `BO/Identidad/ServicioIdentidad.cs`, `BO/Identidad/PadronSimulado.cs` |

### 🔹 Incidencias, recuperación, reportes y accesibilidad (RF-06 a RF-10)

| Requerimiento | Implementación |
|---------------|----------------|
| **RF-06 Incidencias**: se abren solas ante integridad comprometida, bloqueo de IP, inyección, restore y errores no controlados (sin duplicar en la hora); los usuarios reportan problemas desde el menú; el webmaster las gestiona con historial y objetivo de resolución de 4 h | `BO/BO_Incidencia.cs`, `GUI/Incidencias.aspx`, `GUI/ReportarProblema.aspx` · patente `GESTIONAR_INCIDENCIAS` |
| **RF-07 Recuperar contraseña** por correo: link de un solo uso (se guarda solo su hash), vence en 30 min (configurable), máximo 3 pedidos por hora, misma respuesta exista o no el usuario | `BO/BO_RecuperacionClave.cs`, `BO/Correo`, `GUI/RecuperarClave.aspx`, `GUI/RestablecerClave.aspx` |
| **RF-08 Reportes**: conversión de cotizaciones por mes, primas por producto, cobertura, zona y mes, pólizas por vencer a 30/60/90 días y, para el webmaster, seguridad (intentos, bloqueos, incidencias); exportación a Excel (CSV `;` en UTF-8 con BOM) y PDF | `BO/BO_Reportes.cs`, `DAL/DAL_Reportes.cs`, `GUI/Reportes.aspx` · patente `VER_REPORTES` (Administrador y Supervisor) |
| **RF-09 Accesibilidad y configuración**: grillas con scroll horizontal en pantallas chicas, etiquetas en todos los campos, errores asociados a su campo, foco visible, "saltar al contenido", contraste ≥ 4,5:1, **modo oscuro** (menú de usuario, cookie) y pantalla de **configuración** del webmaster (sesión, intentos de bloqueo, umbrales de IP, vigencia del link) | `GUI/Content/Site.css`, `GUI/Apariencia.cs`, `GUI/PaginaTraducible.AsociarValidadores`, `BO/BO_Configuracion.cs`, `GUI/Configuracion.aspx` |
| **RF-10 Traducciones**: todo texto visible sale de una clave en español e inglés (lo controla una prueba), y fechas, números y moneda con el formato de cada idioma (es: 21/12/2026 y $ 1.234,56; en: 12/21/2026 y $1,234.56). La carga de fechas sigue en AAAA/MM/DD | `BO/TraduccionesSemilla.cs`, `BO/Formato.cs`, `Tests/TraduccionesTests.cs` |

### 🔹 Tercera tanda de mejoras (M-01 a M-07)

| Mejora | Implementación |
|--------|----------------|
| **M-06 Sesiones activas**: cada inicio de sesión queda en la tabla `SesionActiva` (hash del token, nunca el token; IP y navegador cifrados). Cada pedido controla que siga abierta: si el webmaster la cierra, el usuario queda afuera en su próximo pedido. El último acceso se graba como mucho una vez por minuto. Se cierran solas al salir, por inactividad, al bloquear la cuenta, al cambiar o restablecer la contraseña y con la baja del usuario. El webmaster las ve y las cierra en *Seguridad de usuarios → Sesiones activas*; cada usuario ve las suyas en *Mis sesiones* | `BO/BO_SesionActiva.cs`, `DAL/DAL_SesionActiva.cs`, `GUI/SesionSeguridad.cs`, `GUI/SeguridadUsuarios.aspx`, `GUI/MisSesiones.aspx` · script `012` |
| **M-02 Doble factor (TOTP)**: obligatorio para quien tiene `WEBMASTER` o `ABM_USUARIO` (con la semilla, `webmaster` y `admin`). Después de la contraseña correcta pide el código de 6 dígitos de una app compatible (Google Authenticator, Microsoft Authenticator, etc.); la sesión se crea recién con el código. La primera vez muestra un QR y la clave para cargar a mano, y al confirmarlo entrega 8 códigos de recuperación de un solo uso (se muestran una sola vez; se guardan con PBKDF2). El secreto va cifrado. Un código no sirve dos veces, se acepta un período de 30 s de desfase y los códigos incorrectos cuentan como intentos fallidos (bloquean igual que la contraseña). El webmaster lo reinicia desde *Seguridad de usuarios* con un motivo (no el propio); eso cierra las sesiones del usuario. Si el doble factor del **webmaster** falta (nunca se dio de alta o lo borraron por SQL), solo se puede dar de alta desde el propio servidor (localhost, sin proxy) o con la clave de emergencia de la variable `INSURMASTER_2FA_CLAVE_EMERGENCIA`; cada alta, reinicio o intento rechazado queda en la bitácora como Crítico | `BO/BO_DobleFactor.cs`, `BO/Seguridad/Totp.cs` (RFC 6238), `DAL/DAL_DobleFactor.cs`, `GUI/DobleFactor.aspx`, `GUI/SeguridadUsuarios.aspx` · QR con QRCoder 1.10.0 (MIT) · script `013` |
| **M-01 Siniestros**: se denuncian desde el detalle de la póliza, solo si estaba vigente el día en que ocurrió y para un vehículo que cubría ese día (sale del historial de versiones). Estados: Denunciado → En evaluación → Aprobado o Rechazado → Pagado; cada cambio lleva comentario y queda en el historial y en la bitácora. La **cantidad de siniestros del cliente ya no se carga a mano**: son los aprobados o pagados de los últimos `SINIESTROS_ANIOS` años (5 por defecto, en Configuración) y entra en el factor de antecedentes de la próxima cotización. Patentes `DENUNCIAR_SINIESTRO` (Operador, Supervisor, Administrador) y `RESOLVER_SINIESTRO` (Supervisor, Administrador) | `GUI/Siniestros.aspx`, `BO/BO_Siniestro.cs`, `DAL/DAL_Siniestro.cs`, `database/014_siniestros.sql` |
| **M-04 Cuotas y mora**: al emitir se generan las cuotas según la forma de pago (Contado, 1; Mensual, Trimestral, Semestral y Anual, por la vigencia); se pagan por adelantado y el redondeo va en la última, así la suma da exacta la prima del período. Al renovar se agregan las del período nuevo. Un endoso que cambia la prima (cobertura, vehículos) **no** recalcula las cuotas ya generadas. Con más de `MORA_DIAS` días de atraso (30 por defecto, en Configuración) la póliza se suspende con el endoso Suspender, motivo "Mora"; al pagar todas las vencidas se reactiva con el endoso Activar. El control corre una vez por día y al abrir el detalle de la póliza. Las pólizas emitidas antes de esta mejora no tienen cuotas ni entran en el control. Patente `REGISTRAR_PAGO` (Operador, Supervisor, Administrador). Reporte de mora en *Reportes* | `BO/BO_Cuota.cs`, `BO/MoraProgramada.cs`, `DAL/DAL_Cuota.cs`, `GUI/CuotasVencidas.aspx`, `GUI/PolizaDetalle.aspx` · script `015` |
| **M-05 Historial de cambios**: cada modificación de un cliente, vehículo, usuario, producto, cobertura, factor de riesgo, descuento o parámetro deja una fila por campo que cambió, con el valor anterior y el nuevo **cifrados**, quién, cuándo y el hash de la IP, en la misma transacción. La contraseña no se registra nunca. Se ve en la pestaña "Historial de cambios" del diálogo de cada cliente, vehículo y usuario, y el webmaster tiene la pantalla general con filtros y PDF. Las altas no se registran (no hay valor anterior) y las bajas quedan como cambio de "Activo" | `DAL/HistorialDeCambios.cs`, `BaseDAL.EscribirFila`, `BO/BO_HistorialCambios.cs`, `GUI/HistorialCambios.aspx`, `GUI/CambiosRegistro.ascx`, `database/016_auditoria_cambios.sql` |
| **M-03 Alertas por correo**: al abrirse una incidencia automática crítica se avisa a los webmasters activos con email. Un correo por incidencia (los eventos que se suman no mandan otro), con número, tipo, fecha y link, sin datos personales, IP ni detalles. Sale en segundo plano; si falla, la incidencia se crea igual y el fallo queda en la bitácora. Se apaga con el parámetro `ALERTAS_CORREO` | `BO/AlertaIncidencia.cs`, `BO/BO_Incidencia.cs` |
| **M-07 Correo con servidor real**: servidor, puerto, usuario, clave, SSL y remitente solo por variables de entorno; botón "Enviar correo de prueba" en Configuración (webmaster, a su propio email), con el motivo de la falla sin datos internos y registro en la bitácora | `BO/Correo/ServicioCorreo.cs`, `BO/BO_CorreoPrueba.cs`, `GUI/Configuracion.aspx` |

---

## 5. Seguridad — resumen

- **Contraseñas:** hash **PBKDF2** (irreversible) con sal por usuario; mínimo 8 caracteres con
  mayúscula, minúscula, número y carácter especial; **3 intentos** fallidos → bloqueo; desbloqueo
  por un Administrador. El bloqueo de las cuentas que administran (patente `WEBMASTER` o
  `ABM_USUARIO`) vence solo a los 2 minutos: el login es anónimo y, sin eso, cualquiera podía dejar
  al sistema sin nadie que desbloquee. Cada usuario cambia su propia contraseña desde el menú de
  usuario (`CambiarClave.aspx`).
- **Cambio de contraseña obligatorio** (auditoría A-01): los usuarios iniciales, los que da de alta
  un administrador y aquellos a los que un administrador les cambia la contraseña la tienen que
  cambiar en su próximo ingreso. Hasta entonces solo ven `CambiarClave.aspx`, y los servicios AJAX
  responden 403. Los usuarios de demo (`webmaster`, `admin`, `supervisor`, `operador`,
  `operador2`) se crean **solo en Debug**, y solo ahí pueden saltear el cambio (una vez; queda en la
  bitácora). En Release la base vacía arranca con `webmaster` y `admin`, con la contraseña de
  `INSURMASTER_CLAVE_INICIAL`; sin esa variable no se crea ningún usuario y queda avisado en la
  bitácora. El resto de los usuarios los da de alta el administrador.
- **Datos sensibles:** cifrados **en el motor** con AES-256 (`ENCRYPTBYKEY`); se pueden descifrar
  desde SQL con permiso sobre el certificado. El DNI se busca y se mantiene único por `DniHash`
  (SHA-256 de su firma con el certificado, índice `UNIQUE`), sin agregar claves al código.
- **Integridad:** **DVH** (SHA-256 por fila) y **DVV** (SHA-256 por tabla) en las 35 tablas
  detectan manipulación directa de la BD; el sistema entra en modo mantenimiento. Una tabla que no
  se puede verificar (error al leerla) tampoco se da por sana. El DVH del cliente incluye todos sus
  datos (zona, contacto, `Validado`, aprobación especial). El formato del DVH de las pólizas **se migra
  solo** al arrancar o al restaurar un backup anterior, y solo si los datos coinciden con el DVH que
  traían; si no coinciden, no se modifica nada y se informa. **Antes de cada escritura** se compara
  el DVV guardado con los DVH de la tabla: si no coinciden (alguien borró, agregó o cambió filas por
  fuera), la escritura se rechaza y la diferencia se sigue informando, en vez de quedar tapada por el
  recálculo. Las tablas de registro (bitácora, intentos de login, sesiones, incidencias, doble factor)
  sí aceptan altas, que se encadenan sin tapar la diferencia. Un DVV que falta es siempre una
  diferencia, aunque la tabla esté vacía. Cubre también el
  árbol de seguridad (`Componente`, `FamiliaHijo`, `UsuarioComponente`), así un `INSERT` a mano no
  regala permisos. El login y el dashboard reutilizan la última verificación durante 60 s; la
  verificación lee en una transacción snapshot (no frena a las escrituras) y las tablas genéricas
  usan un DVV encadenado, así que agregar una fila cuesta lo mismo con 100 que con 100.000.
- **Credenciales:** ninguna en el código. La conexión sale de `INSURMASTER_DB` y la app usa un
  usuario propio (`insurmaster_app`, no `sa` ni sysadmin); la contraseña de la master key se pasa a
  los scripts. Ese usuario es `db_owner` de la base y `dbcreator` del servidor porque la app hace el
  restore: no son permisos mínimos (ver la auditoría, A-07).
- **Acceso:** autorización **server-side** por patentes (Composite) en `PaginaSegura` — no alcanza
  con conocer la URL. La BO repite el control en cada operación que escribe (y en la lectura de la
  bitácora): una página o un endpoint nuevo sin control no la deja abierta. La semilla y los datos
  de demo, que corren sin sesión, usan variantes `internal` (`...SinControlDePermiso`).
  Con la integridad comprometida, las páginas van a Mantenimiento y los endpoints AJAX responden 503. Los cambios del ABM impactan en la sesión abierta, sin re-login.
- **Auditoría:** toda operación significativa queda en la **bitácora** (`EventoBitacora`).
- **SQL Injection:** todo el acceso usa `SqlParameter` (sin concatenación).
- **CSRF:** con sesión, `ViewStateUserKey` es el `SessionID`. Sin sesión (login, doble factor,
  recuperar y restablecer la contraseña) cada formulario lleva un token al azar en la cookie
  `IM_Form` y en un campo oculto, que se comparan en tiempo constante (auditoría A-15). Si falta o
  no coincide, el envío no se procesa y la página vuelve a mostrarse con un aviso. Los endpoints
  AJAX exigen `X-Requested-With` y, si viene, `Sec-Fetch-Site: same-origin`.
- **https:** el sitio publicado se usa solo por https, a través del túnel de Cloudflare. El https
  termina en Cloudflare y la app recibe http, así que `Web.Release.config` agrega
  `requireSSL` y todas las cookies salen `Secure`, también `ASP.NET_SessionId` (A-13). En
  desarrollo no, porque se entra por `http://localhost`.

---

## 6. Backups

| Backup | Cuándo | Archivo |
|---|---|---|
| **Manual** | Botón "Ejecutar backup" (Webmaster, `BackupRestore.aspx`) | `manual_AAAAMMDD_HHMMSS_fff.bak`, único, nunca se pisa |
| **Al iniciar sesión** | En cada login de cualquier rol, salvo que el último backup tenga menos que el intervalo configurado (por defecto **60 minutos**; 0 = en todos los logins) | Rotativo |
| **Programado** | Un reloj dentro de la app (`BackupProgramado`, arranca en `Global.asax`) revisa cada hora y hace uno si el último tiene **24 h o más** | Rotativo |
| **Jobs del SQL Server Agent** (opcional) | `database/003_backup_jobs.sql`; no existe en SQL Server Express | Los define el job |

- **Rotativos:** los automáticos escriben en 7 archivos fijos, uno por día de la semana
  (`auto_lunes.bak` … `auto_domingo.bak`), con `BACKUP ... WITH INIT`: cada uno guarda el último
  backup de ese día y el disco queda acotado. Siempre hay un punto de restauración por cada uno de
  los últimos 7 días.
- **Todos usan el mismo backup** (`BO_Backup.HacerBackupFull`) y la misma carpeta: la carpeta de
  backups por defecto del SQL Server.
- El reloj y el intervalo del login miden contra el **historial de SQL Server** (`msdb`): cualquier
  backup reinicia la cuenta y un reinicio de la app no la pierde. Con la integridad comprometida no
  se hace ningún backup automático (no se guarda como punto de restauración una base adulterada).
- La lista de la pantalla muestra **una fila por archivo** (la más reciente): restaurar un archivo
  rotativo trae lo que dice la fila. La pantalla también muestra hace cuánto fue el último backup y
  cuándo toca el próximo programado.
- El **intervalo del login** se edita en la pantalla de Backup y se guarda en la tabla
  `Configuracion` (clave `BACKUP_LOGIN_INTERVALO_MINUTOS`).
- Avisos: el Dashboard informa el resultado del backup del login. Solo el Webmaster ve la ruta del
  archivo y el detalle de un error.
- **Producción:** para que el reloj no se apague, el deploy deja el app pool siempre activo (sin
  *idle timeout*, `AlwaysRunning` y *preload*).

---

## 7. Servicio web — consulta de identidad

La aplicación publica un **servicio web SOAP** (`RenaperService.asmx`) que **simula la consulta de
identidad del RENAPER**: no se conecta a ningún organismo real, pero expone el mismo contrato que
tendría una integración productiva y se consume como tal.

| | |
|---|---|
| Endpoint | `http://localhost:54680/RenaperService.asmx` (WSDL en `?wsdl`) |
| Operación | `ConsultarPersona(dni)` → `PersonaRenaper` |
| Respuesta | `Encontrada`, `Dni`, `Nombre`, `Apellido`, `FechaNacimiento`, `Sexo`, `Nacionalidad`, `Fallecido`, `Mensaje` |
| Consumo | la BO usa la interfaz `IServicioIdentidad` (`BO/Identidad`); la implementación `ServicioIdentidadSoap` (GUI) llama al servicio con la referencia `Connected Services/ServiceReference1` (proxy WCF `RenaperServiceSoapClient`) |

**Uso en el sistema.** En el alta y edición de clientes, el botón **Consultar RENAPER** trae los
datos de identidad del documento y completa nombre, apellido y fecha de nacimiento. Al **guardar**,
el servidor vuelve a consultar el servicio para el DNI que se está guardando y ese resultado define
el campo `Validado` del cliente, que es el que después habilita cotizar: una identidad sin
registro en el padrón, o con el titular fallecido, deja al cliente sin validar (y la pantalla lo
avisa). La importación XML hace la misma consulta para los clientes que el archivo trae validados.

**Padrón simulado.** Los documentos de los clientes sembrados (`31163703`, `37843948`,
`20622679`) devuelven sus datos. Cualquier otro documento devuelve datos derivados del propio
número (la misma consulta siempre responde lo mismo): el año de nacimiento es coherente con el
tramo del DNI (por ejemplo, uno de 44 millones nació entre 2000 y 2008; la tabla de tramos está
en `BO/Identidad/PadronSimulado.cs`), el sexo sale de la paridad y los múltiplos de 100 figuran
como **fallecidos**. Un DNI de menos de 10 millones o entre 60 y 70 millones, o de un largo
distinto de 8 a 10 dígitos, figura como **no encontrado**.

La URL del servicio sale de la variable de entorno `INSURMASTER_RENAPER_URL` o del
`appSettings` `RenaperUrl`; si no hay ninguna, se usa el padrón simulado local
(`RenaperService.asmx`). La aplicación nunca consulta el RENAPER real.

**Es un simulador y solo atiende pedidos locales** (auditoría A-16). El servicio responde sin sesión
ni límite de pedidos, así que solo atiende a la propia aplicación: los pedidos que llegan desde otra
máquina o por el túnel de Cloudflare (con `CF-Connecting-IP` u otro encabezado de proxy) reciben 403,
también el WSDL. Para consultarlo a mano, abrir `http://localhost:54680/RenaperService.asmx` en la
misma compu. En el sitio publicado, la URL del servicio también tiene que ser `http://localhost…`
(no la pública del túnel): si no, la propia app recibe 403. Conectar un padrón real exigiría agregarle autenticación y límite de pedidos.

---

## 8. Multiidioma — patrón Observer

Todos los textos de las pantallas salen de la tabla `Traduccion` (clave → texto por idioma) y el
idioma en uso es de cada sesión. El cambio es dinámico: el mismo request que recibe el cambio ya
se renderiza en el idioma nuevo.

| Pieza | Rol |
|---|---|
| `BO/SujetoIdioma.cs` | **Sujeto** (`IObservable<Idioma>`). Una instancia por request (`HttpContext.Items`). `CambiarIdioma(id)` guarda la elección en la sesión (y una cookie) y llama `OnNext` en cada observer suscripto. `Traducir(clave)` resuelve idioma actual → idioma por defecto → clave. |
| `GUI/PaginaTraducible.cs` | **Observer** base de todas las páginas (`IObserver<Idioma>`). Se suscribe en `OnInit`, en `OnNext` recorre el árbol de controles y traduce los que llevan `data-i18n="CLAVE"` (el equivalente del `Tag` de WinForms); expone `T("CLAVE")` para el HTML estático. |
| `GUI/Site.Master` | También observer: menú, selector de idioma y pie. El selector navega a `?idioma=N`. |
| `BO/BO_Idioma.cs` | ABM de idiomas/traducciones, validaciones, bitácora y caché de diccionarios por idioma. |
| `BO/TraduccionesSemilla.cs` | Textos de fábrica en `es` (defecto) y `en`. Se vuelcan en cada arranque insertando solo las claves que faltan (lo editado desde el ABM no se pisa). |
| `GUI/Idiomas.aspx` | ABM (patente `ABM_IDIOMA`): idiomas (alta, edición, baja, idioma por defecto) y traducciones del idioma seleccionado (filtro por módulo, búsqueda, alta/edición/eliminación). Al crear un idioma se copian todos los textos del idioma por defecto marcados con `*` para completarlos. |

**Cómo se etiqueta una pantalla.** Controles de servidor: `data-i18n="CLAVE"` (botones, labels,
validadores, ítems de listas), `data-i18n-placeholder` en cajas de texto, `AccessibleHeaderText="CLAVE"`
en columnas de grilla. HTML estático: `<%: T("CLAVE") %>` (dentro de templates, `<%# T("CLAVE") %>`).
Desde code-behind, `Etiquetar(control, "CLAVE", argumento)` cambia la clave (no el texto) para que el
observer la resuelva. Cada clave nueva se agrega a `TraduccionesSemilla` con su texto en `es` y `en`.
Convención: `PANTALLA_TIPO_NOMBRE` (`CLIENTES_BTN_NUEVO`); las claves `COMUN` (`BTN_EDITAR`,
`COL_NOMBRE`, …) se reutilizan en todas las pantallas.

---

### Asistente de ayuda

La ventana *Ayuda* contesta 68 preguntas frecuentes en español e inglés: cómo se usa cada pantalla, conceptos del
seguro, cuenta y seguridad, siniestros, administración y tareas del webmaster. Busca por palabras clave (sin tildes, por raíz de
5 letras), no usa servicios externos y no muestra datos. Cada pregunta puede exigir una patente: quien no la tiene
recibe "no disponible para tu rol". Si no entiende, sugiere 3 preguntas.

El administrador edita las respuestas en *Seguridad → Asistente de ayuda*. Al iniciar, la aplicación agrega a la base
las preguntas de fábrica que falten, sin pisar las editadas ni las desactivadas; si la tabla `ChatbotRespuesta` fue
adulterada, no agrega nada y lo registra en la bitácora como crítico.

La lista completa, con palabras clave, patente y roles, está en
[docs/asistente-preguntas.md](docs/asistente-preguntas.md).

---

## 9. Puesta en marcha

**Desarrollo y demo, en un solo paso:** `database/InsurMaster_COMPLETO.sql` deja la base lista, con el
esquema, el 008 y los datos de demo. Si la base ya existe, hace un backup, la borra y la recrea. No es
para producción. Se corre desde SSMS o con
`sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i database\InsurMaster_COMPLETO.sql`; después, seguir en el paso 3.

Para un servidor, o para armar la base por partes:

1. **Base de datos:** la forma más simple es `database/CotizadorSeguros_MASTER.sql`, que en un solo
   script crea la base, el usuario de la app y (opcional) los jobs de backup; completar sus
   variables y correrlo con `sqlcmd -S <servidor> -E -I -i database\CotizadorSeguros_MASTER.sql`.
   También se puede ejecutar solo `database/CotizadorSeguros_DDL.sql` (crea la base
   `CotizadorSeguros` y todas las tablas). Opcional: `database/003_backup_jobs.sql` para los jobs
   de respaldo (SQL Server Agent). La tabla `Configuracion` la crea la propia app al arrancar si
   falta, así que una base anterior no necesita ningún script nuevo para los backups. Sobre una base existente, correr en orden las migraciones que
   falten: `005_idioma_traduccion.sql` (crea `Idioma` y `Traduccion`),
   `006_cifrado_sql_y_dvh.sql` (cifrado en el motor y DVH en todas las tablas) y
   `007_usuario_app_y_claves.sql` (usuario de la app sin `sa`, rotación de la master key, snapshot).
   Sobre una base existente, correr también `008_check_tipo_endoso.sql` (CHECK de `TipoEndoso`).
   Una base nueva ya lo trae en el DDL, el MASTER y el COMPLETO.
   Sobre una base existente, correr también `009_seguridad_intentos_chatbot.sql` (bloqueo manual,
   intentos de login, bloqueo de IP, asistente de ayuda y DNI de ejemplo; idempotente). Una base
   nueva ya lo trae en el DDL y en el MASTER. Sin el 009, la versión nueva no arranca: la
   verificación de integridad informa las tablas que faltan.
   Después del 009, correr `010_incidencias_recuperacion.sql` (incidencias, recuperación de
   contraseña, patente `VER_REPORTES` y configuración del webmaster; idempotente). También una base
   nueva lo trae en el DDL y en el MASTER. Sin el 010, la verificación de integridad informa las
   tablas `Incidencia`, `IncidenciaHistorial` y `RecuperacionClave` y el sistema entra en
   mantenimiento. Después de correrlo, **reiniciar la app**.
   Después del 010, correr `011_configuracion_dvh.sql`: la tabla `Configuracion` (umbrales de
   seguridad, tiempo de sesión, intentos antes del bloqueo) pasa a tener DVH y DVV como las demás
   tablas protegidas (idempotente; una base nueva ya lo trae en el DDL y en el MASTER). Si no se
   corre, la app hace lo mismo al arrancar. También sella la tabla después de restaurar un backup
   anterior a este cambio.
   Después del 011, correr `012_sesiones_activas.sql` (tabla `SesionActiva`, M-06; idempotente;
   una base nueva ya la trae en el DDL, el MASTER y el COMPLETO). Sin el 012 la verificación de
   integridad informa la tabla que falta y solo el webmaster puede entrar (a Mantenimiento).
   Después de correrlo, **reiniciar la app**.
   Después del 012, correr `013_doble_factor.sql` (tablas `UsuarioDobleFactor` y `CodigoRecuperacion`,
   M-02; idempotente). En el próximo inicio de sesión, `webmaster` y `admin` dan de alta el doble
   factor con el QR: tener a mano el celular con la app y guardar los códigos de recuperación.
   El alta del `webmaster` se acepta solo desde el propio servidor; para hacerla desde otra máquina
   (el sitio publicado, por ejemplo) hay que definir en el servidor la variable de entorno
   `INSURMASTER_2FA_CLAVE_EMERGENCIA` (20 caracteres o más) y escribir esa clave en la pantalla. Conviene
   borrar la variable después de usarla.
   Después de correrlo, **reiniciar la app** (y restaurar los paquetes NuGet si falta QRCoder).
   Después del 013, **parar la app** y correr `014_siniestros.sql` (tablas `Siniestro` y
   `SiniestroHistorial`, M-01; idempotente). Pasa la cantidad de siniestros cargada a mano en cada
   cliente a siniestros históricos aprobados y borra la columna: el precio de los clientes no cambia.
   Si `Cliente` no coincide con sus dígitos verificadores se detiene sin cambiar nada. Levantar la
   versión nueva y **hacer un backup nuevo**: la pantalla de restore rechaza los backups anteriores al
   014. Si se usan los jobs de `003_backup_jobs.sql`, volver a crearlos (ahora guardan la versión del esquema).
   Después del 014, **parar la app** y correr `015_cuotas.sql` (tabla `Cuota` y patente
   `REGISTRAR_PAGO`, M-04; idempotente). No genera cuotas para las pólizas que ya existen.
   Después del 015, con la app parada, correr `016_auditoria_cambios.sql` (tabla `AuditoriaCambio`, M-05; idempotente). Levantar la
   versión nueva, **hacer un backup nuevo** (la pantalla de restore rechaza los anteriores al 016) y,
   si se usan, volver a crear los jobs de `003_backup_jobs.sql`.
   Después del 016, correr `017_checks_poliza.sql`: los `CHECK` de `Poliza` y `Cotizacion` (estados,
   forma y estado de pago, montos y fechas; idempotente). Se puede correr con la app andando. Si alguna
   fila no los cumple, las lista y se detiene sin cambiar nada. La app crea los mismos `CHECK` al
   arrancar y después de un restore si faltan, y en el primer arranque corrige el estado de pago de
   las pólizas que ya tenían cuotas pagas. No hace falta un backup nuevo: los del 016 se siguen
   pudiendo restaurar.
   Después del 017, correr `018_cambio_clave_obligatorio.sql`: la columna `Usuario.DebeCambiarClave`
   (A-01; idempotente, se puede correr con la app andando). No marca a los usuarios que ya
   existen: si alguno tiene todavía la contraseña de la semilla, cambiarla. La app agrega la misma
   columna al arrancar y después de un restore si falta, así que los backups del 016 y el 017 se
   siguen pudiendo restaurar.
   Después del 006 **hay que levantar la app**: al arrancar re-cifra los clientes, crea el índice
   único del DNI y calcula los dígitos verificadores. Si la base tiene clientes con el cifrado
   viejo de C#, la app necesita la variable `INSURMASTER_AES_LEGADO` con esa clave (está en el
   historial de git). Correr `sqlcmd` con `-I` (sin eso falla por `QUOTED_IDENTIFIER`).
2. **Cadena de conexión:** la arma la DAL (`CotizadorSeguros.DAL/BaseDAL.cs`), pero **sin
   credenciales en el código**: se lee de la variable de entorno `INSURMASTER_DB`. Sin la
   variable, usa la base local de desarrollo (`(localdb)\MSSQLLocalDB`, seguridad integrada).
   Para apuntar a otro servidor:
   `setx INSURMASTER_DB "Server=...;Database=CotizadorSeguros;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=True"`
   (y reabrir Visual Studio). `TrustServerCertificate=True` cifra la conexión pero **no valida el
   certificado** del servidor: sirve con un certificado autofirmado en una red propia. Si el
   servidor tiene un certificado válido para su nombre, usar `TrustServerCertificate=False`.
   Los scripts de base piden la contraseña de la master key como parámetro:
   `sqlcmd -S <servidor> -I -v DMK_PASSWORD="<contraseña>" -i database\CotizadorSeguros_DDL.sql`.
3. **Compilar y ejecutar** `CotizadorSeguros.sln` con Visual Studio (IIS Express). Al primer
   arranque, `Global.asax` siembra los datos iniciales con `DatosSemilla.Inicializar()` (solo si la
   base está vacía).
4. **Correo (recuperación de contraseña y alertas).** En Debug los correos no salen: se guardan como `.eml`
   en `CotizadorSeguros.GUI/App_Data/Correos` (ignorada por git). En Release se envían por SMTP
   con estas variables de entorno del servidor, sin credenciales en el código ni en `Web.config`:
   `INSURMASTER_SMTP_HOST`, `INSURMASTER_SMTP_PUERTO` (587 si falta), `INSURMASTER_SMTP_USUARIO`,
   `INSURMASTER_SMTP_CLAVE`, `INSURMASTER_SMTP_SSL` (`true` si falta) e
   `INSURMASTER_CORREO_REMITENTE`. `INSURMASTER_CORREO_MODO` (`Smtp` o `Carpeta`) y
   `INSURMASTER_CORREO_CARPETA` cambian el modo y la carpeta.
   El link del correo se arma con el `appSettings` **`UrlPublica`** (por ejemplo
   `https://insurmaster.example.com`); no se toma del pedido, así nadie puede hacer que el link
   apunte a otro sitio. Si está vacío, solo funciona desde el propio equipo (desarrollo); en un
   servidor, sin `UrlPublica` no se envía el correo y queda un error en la bitácora.
   Las alertas de incidencias críticas (M-03) usan la misma dirección; sin ella salen sin link.

   **Con Gmail.** Gmail no acepta la contraseña de la cuenta: hay que activar la verificación en dos
   pasos y crear una [contraseña de aplicación](https://myaccount.google.com/apppasswords) (16 letras,
   sin espacios). Después, en el servidor:

   ```
   setx INSURMASTER_CORREO_MODO "Smtp"
   setx INSURMASTER_SMTP_HOST "smtp.gmail.com"
   setx INSURMASTER_SMTP_PUERTO "587"
   setx INSURMASTER_SMTP_SSL "true"
   setx INSURMASTER_SMTP_USUARIO "<tu cuenta de Gmail>"
   setx INSURMASTER_SMTP_CLAVE "<la contraseña de aplicación>"
   setx INSURMASTER_CORREO_REMITENTE "<la misma cuenta de Gmail>"
   ```

   `setx` las guarda para el usuario de Windows que lo corre: en IIS tienen que ser variables del
   sistema (`setx /M`, como administrador) y hay que reiniciar IIS; en desarrollo, reabrir Visual
   Studio. El puerto es 587 (STARTTLS): el 465 (SSL implícito) no lo soporta `SmtpClient`.

   **Sin mandar correos de verdad.** Un servicio de bandeja de prueba gratuito, como
   [Mailtrap](https://mailtrap.io) (Email Sandbox), recibe los correos y los muestra en su web sin
   entregarlos. Se usan las mismas variables con el servidor, puerto, usuario y contraseña que
   muestra el servicio.

   **Comprobarlo.** Con el webmaster, menú Seguridad → Configuración → Correo → **Enviar correo de
   prueba**: va a su propio email y la pantalla dice si salió o por qué falló.

**Producción.** Este repositorio no despliega: un push a `master` no publica nada. El sitio publicado
se actualiza desde el repositorio del servidor de despliegue, en este orden:

Todos los scripts son idempotentes: si el servidor ya tiene alguno aplicado, correrlo de nuevo no
cambia nada. Cada uno se corre con `sqlcmd -S <servidor> -I -b -i <script>` y, si falla, se
detiene sin seguir con los demás.

1. backup de la base de producción;
2. con la versión anterior todavía funcionando (sigue andando con la base migrada):
   `database/008_check_tipo_endoso.sql`, `database/009_seguridad_intentos_chatbot.sql` y
   `database/010_incidencias_recuperacion.sql`, en ese orden;
3. **parar la app** (`app_offline.htm`, como en "Publicar a mano"): desde acá la versión anterior
   ya no sirve. Guarda la configuración sin sellarla (011) y usa `Cliente.CantidadSiniestros`, que
   el 014 borra;
4. con la app parada, en este orden: `database/011_configuracion_dvh.sql`,
   `database/012_sesiones_activas.sql`, `database/013_doble_factor.sql`,
   `database/014_siniestros.sql`, `database/015_cuotas.sql`,
   `database/016_auditoria_cambios.sql`, `database/017_checks_poliza.sql` y
   `database/018_cambio_clave_obligatorio.sql`. Cada uno controla que esté el anterior (el 017 y el
   018 también se pueden correr con la app andando);
5. publicación de la versión nueva y arranque de la app (siembra los textos y las patentes
   nuevas);
6. **backup nuevo**: la pantalla de restore rechaza los backups anteriores al 014, 015 y 016
   porque no tienen las tablas que la app necesita;
7. el webmaster y quien tenga `ABM_USUARIO` dan de alta el doble factor en su próximo ingreso
   (013). El del webmaster se da de alta desde el propio servidor o con la clave de
   `INSURMASTER_2FA_CLAVE_EMERGENCIA`.

Si un script se detiene porque una tabla "no existe pero tiene DVV", alguien la borró por fuera de
la app: no seguir y revisarlo desde la verificación de integridad (lo explica cada script).

- La app se conecta con el usuario `insurmaster_app` (no `sa`), creado por
  `database/007_usuario_app_y_claves.sql`: `db_owner` de la base, `dbcreator` para el restore y
  lectura del historial de backups. No es sysadmin.
- Su cadena de conexión está en el secret `INSURMASTER_DB` del repositorio de despliegue. El deploy la carga como
  variable de entorno del app pool `InsurMaster`; sin el secret, el deploy se corta antes de
  tocar el sitio.

**Publicar a mano** (si el runner no está disponible), en el servidor, desde la raíz del repo:

```powershell
nuget restore CotizadorSeguros.sln
& "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe" `
  CotizadorSeguros.GUI\CotizadorSeguros.GUI.csproj /p:Configuration=Release /p:DeployOnBuild=true
Set-Content C:\inetpub\InsurMaster\app_offline.htm "Actualizando..."
robocopy CotizadorSeguros.GUI\obj\Release\Package\PackageTmp C:\inetpub\InsurMaster /MIR /XF app_offline.htm
Remove-Item C:\inetpub\InsurMaster\app_offline.htm
Import-Module WebAdministration; Restart-WebAppPool InsurMaster
```

Después ajustar en el `Web.config` publicado `compilation debug="false"` y la URL del servicio
RENAPER (lo hace el paso "Ajustar Web.config" del workflow).

### Parámetros y variables de entorno

**Variables de entorno** (en IIS, variables del sistema y reiniciar IIS; en desarrollo, reabrir
Visual Studio). Ninguna es obligatoria en desarrollo.

| Variable | Para qué | Si falta |
|---|---|---|
| `INSURMASTER_DB` | Cadena de conexión | `(localdb)\MSSQLLocalDB`, seguridad integrada |
| `INSURMASTER_RENAPER_URL` | URL del servicio de identidad | La de `Web.config` o el padrón simulado local |
| `INSURMASTER_CORREO_MODO` | `Smtp` o `Carpeta` | `Carpeta` en Debug, `Smtp` en Release |
| `INSURMASTER_CORREO_CARPETA` | Carpeta de los `.eml` en modo `Carpeta` | `App_Data/Correos` |
| `INSURMASTER_SMTP_HOST`, `_PUERTO`, `_USUARIO`, `_CLAVE`, `_SSL` | Servidor de correo | Puerto 587 y SSL `true`; sin servidor, el envío falla con un mensaje claro |
| `INSURMASTER_CORREO_REMITENTE` | Dirección del remitente | `no-responder@insurmaster.local` |
| `INSURMASTER_CLAVE_INICIAL` | Contraseña inicial de `webmaster` y `admin` en una base vacía, solo en Release (cumple la política; se cambia en el primer ingreso). Borrarla después del primer arranque | No se crea ningún usuario y queda avisado en la bitácora |
| `INSURMASTER_2FA_CLAVE_EMERGENCIA` | Alta del doble factor del webmaster fuera del servidor (20 caracteres o más) | Solo desde el propio servidor |
| `INSURMASTER_AES_LEGADO` | Leer clientes con el cifrado viejo de C# (migración del 006) | No hace falta en una base nueva |

**Parámetros de `Configuracion`.** El webmaster los cambia en Seguridad → Configuración. Si en la
tabla falta un valor, no es un número o está fuera de rango, se usa el valor por defecto.

| Clave | Qué controla | Por defecto | Rango |
|---|---|---|---|
| `SESION_MINUTOS` | Minutos sin actividad hasta cerrar la sesión | 20 | 5 a 240 |
| `LOGIN_INTENTOS_BLOQUEO` | Contraseñas incorrectas seguidas que bloquean la cuenta | 3 | 2 a 10 |
| `SEGURIDAD_IP_FALLOS` | Ingresos fallidos desde una IP que la bloquean | 10 | 2 a 1000 |
| `SEGURIDAD_IP_USUARIOS` | Usuarios distintos probados desde una IP que la bloquean | 3 | 1 a 100 |
| `SEGURIDAD_IP_VENTANA_MINUTOS` | Ventana en la que se cuentan los dos anteriores | 5 | 1 a 1440 |
| `SEGURIDAD_IP_BLOQUEO_MINUTOS` | Duración del bloqueo de una IP | 15 | 1 a 10080 |
| `RECUPERACION_MINUTOS` | Vigencia del enlace para restablecer la contraseña | 30 | 5 a 1440 |
| `SINIESTROS_ANIOS` | Años de siniestros que cuentan para la prima | 5 | 1 a 20 |
| `MORA_DIAS` | Días de atraso que suspenden la póliza | 30 | 1 a 365 |
| `ALERTAS_CORREO` | Correo a los webmasters por incidencias críticas (1 sí, 0 no) | 1 | 0 o 1 |
| `BACKUP_LOGIN_INTERVALO_MINUTOS` | Como máximo un backup automático al iniciar sesión cada tantos minutos. Se cambia en Backups, no en Configuración | 60 | 0 a 1440 (con 0, uno por minuto como mucho) |

### Usuarios iniciales

Las credenciales iniciales se entregan aparte.

---

## 10. Estructura del repositorio

```
insurmaster-daw/
├─ CotizadorSeguros.GUI/      # capa de presentación (WebForms)
├─ CotizadorSeguros.BO/       # lógica de negocio + patrones + seguridad
├─ CotizadorSeguros.DAL/      # acceso a datos (ADO.NET), cifrado, transacciones
├─ CotizadorSeguros.Entity/   # entidades de dominio
├─ CotizadorSeguros.Tests/    # pruebas (MSTest): unitarias y de integración sobre LocalDB
├─ database/                  # DDL, MASTER y COMPLETO; migraciones 005–018; jobs de backup (003)
│  └─ legacy/                 # migraciones viejas ya incluidas en el DDL (004)
├─ docs/                     # entregas: trabajo final, Clase 13-8 y proyecto de negocio
└─ CotizadorSeguros.sln
```

---

## 11. Autores

Equipo InsurMaster — Agustín Tamae Nakazato · Ignacio Garcia Gimenez · Valentina Morana
Materia: Metodologías y Desarrollos Web — Docente: Ing. Claudio Milio — UAI, 2026.
