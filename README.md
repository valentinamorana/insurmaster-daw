# InsurMaster — Sistema de Gestión Digital de Productos de Seguros

> Trabajo Práctico Final — **Desarrollo y Arquitecturas Web** (UAI)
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
| Presentación | ASP.NET **WebForms** (.NET Framework 4.8), Master Page, Bootstrap |
| Servicios | **ASMX/SOAP** (servicio propio) consumido con **WCF** (referencia de servicio) |
| Negocio | C# (biblioteca de clases) |
| Acceso a datos | **ADO.NET puro** (`SqlConnection`/`SqlCommand`/`SqlDataAdapter`), sin ORM |
| Base de datos | **SQL Server** 2019+ |
| Seguridad | PBKDF2 (HMAC-SHA256), AES-256, SHA-256 (dígitos verificadores) |

---

## 3. Arquitectura por capas

Solución en **4 capas** (más la base de datos), cada una en su propio proyecto de Visual Studio:

```
CotizadorSeguros.GUI     → Presentación (páginas .aspx, Master Page, PaginaSegura)
CotizadorSeguros.BO      → Lógica de negocio (BO_*, patrones, seguridad)
CotizadorSeguros.DAL     → Acceso a datos (DAL_*, BaseDAL, cifrado, transacciones)
CotizadorSeguros.Entity  → Entidades de dominio (POCOs, enums, excepciones)
database/                → Scripts SQL (DDL consolidado + jobs de backup)
```

**Patrones de diseño** (en `CotizadorSeguros.BO`):

- **Strategy** — cálculo de descuentos (`Descuentos/ICalculadorDescuento` + estrategias + factory).
- **Command** — endosos de póliza (`Endosos/IPolizaCommand` + comandos + invoker con historial/undo).
- **Composite** — árbol de seguridad Usuario–Familia–Patente (`Entity/Componente`, `Familia`, `Patente`).
- **Builder** — construcción de entidades complejas (`Builders/`).
- **Observer** — multiidioma: `BO/SujetoIdioma` (`IObservable<Idioma>`) notifica a las páginas y al master (`GUI/PaginaTraducible`, `Site.Master`, `IObserver<Idioma>`) cuando cambia el idioma.
- Complementarios: **Factory** (`Factories/`), **Unit of Work** (`DAL/UnidadDeTrabajo`), **Template Method** (`DAL/BaseDAL`).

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
| **Encriptación** (hash de contraseñas + cifrado reversible) | `BO/Hashing.cs`, `DAL/CifradoAes.cs` · informe §1.7 |
| **Diagrama de clases** | `Entity/ClassDiagram1.cd` · informe §3.1 |
| **DER** (todas las tablas y relaciones) | `database/CotizadorSeguros_DDL.sql` · informe §3.2 |
| **Política de backup y restore** (RTO/RPO, full/diferencial/log) | `database/003_backup_jobs.sql`, `GUI/BackupRestore.aspx` · informe §1.10 |
| **Conectado / desconectado** (sin Entity Framework) | `DAL/BaseDAL` (using/pooling + DataTable + transacciones) · informe §1.11 |
| **Diagrama de casos de uso** | informe §3.3 |
| **Dígitos verificadores** (DVH/DVV de integridad de la BD) | `BO/VerificadorIntegridad.cs` · informe §1.13 |
| **Pantallas** (Login, Bitácora, gestión de BD, etc.) | `GUI/*.aspx` · informe §2.1 |

### 🔹 Segunda entrega (mejoras + devolución de la cátedra)

| Mejora | Implementación |
|--------|----------------|
| **Hashing PBKDF2** (HMAC-SHA256, 100.000 iteraciones, sal de 16 bytes) en reemplazo de SHA-256 simple | `BO/Hashing.cs` |
| **Cifrado reversible AES-256** (CBC + PKCS7) de datos sensibles del cliente | `DAL/CifradoAes.cs`, `DAL/DAL_Cliente.cs` |
| **Integridad DVH/DVV** + **lockdown**: si se manipula la BD por fuera, solo el Webmaster entra | `BO/VerificadorIntegridad.cs`, `GUI/Global.asax.cs` |
| **Pantalla de Mantenimiento**: al romperse el sistema, el Webmaster solo puede **restaurar** o **recalcular** (sin navegar) | `GUI/Mantenimiento.aspx(.cs)` |
| **Mensaje "sistema no disponible"** (no revela que es una inconsistencia de datos) | `BO/BO_Usuario.cs` |
| **Conexión encapsulada en la DAL** (no en Web.config) | `DAL/BaseDAL.cs` |
| **Filtros de bitácora** (usuario, módulo, tipo, severidad, fechas, paginación) | `DAL/DAL_Bitacora.cs` (`FiltroBitacora`) |
| **Versionado inmutable de pólizas** (`PolizaVersion`, append-only) | `Entity/PolizaVersion.cs`, `BO/BO_Poliza.cs` |
| **Casos de uso de seguridad/backup** documentados (CU-07/08/09) | informe §3.3 |
| **Servicio web SOAP** de consulta de identidad (RENAPER simulado), consumido desde el ABM de clientes | `GUI/RenaperService.asmx(.cs)`, `GUI/Connected Services/ServiceReference1` |
| **Multiidioma con patrón Observer** + ABM de idiomas y traducciones | `BO/SujetoIdioma.cs`, `BO/BO_Idioma.cs`, `GUI/PaginaTraducible.cs`, `GUI/Idiomas.aspx` · §7 |

> El detalle de la evolución entre entregas está en `../informe/Historial_de_Revision.md`.

---

## 5. Seguridad — resumen

- **Contraseñas:** hash **PBKDF2** (irreversible) con sal por usuario; mínimo 8 caracteres con
  mayúscula, minúscula, número y carácter especial; **3 intentos** fallidos → bloqueo; desbloqueo
  solo por Administrador/Webmaster.
- **Datos sensibles del cliente:** cifrado **AES-256** reversible (DNI/CP determinista para
  búsquedas; nombre, email, etc. con IV aleatorio).
- **Integridad:** **DVH** (SHA-256 por fila) y **DVV** (SHA-256 por tabla) detectan manipulación
  directa de la BD; el sistema entra en modo mantenimiento. Cubre también el árbol de seguridad
  (`Componente`, `FamiliaHijo`, `UsuarioComponente`), así un `INSERT` a mano no regala permisos.
- **Acceso:** autorización **server-side** por patentes (Composite) en `PaginaSegura` — no alcanza
  con conocer la URL. Los cambios del ABM impactan en la sesión abierta, sin re-login.
- **Auditoría:** toda operación significativa queda en la **bitácora** (`EventoBitacora`).
- **SQL Injection:** todo el acceso usa `SqlParameter` (sin concatenación).

---

## 6. Servicio web — consulta de identidad

La aplicación publica un **servicio web SOAP** (`RenaperService.asmx`) que **simula la consulta de
identidad del RENAPER**: no se conecta a ningún organismo real, pero expone el mismo contrato que
tendría una integración productiva y se consume como tal.

| | |
|---|---|
| Endpoint | `http://localhost:54680/RenaperService.asmx` (WSDL en `?wsdl`) |
| Operación | `ConsultarPersona(dni)` → `PersonaRenaper` |
| Respuesta | `Encontrada`, `Dni`, `Nombre`, `Apellido`, `FechaNacimiento`, `Sexo`, `Nacionalidad`, `Fallecido`, `Mensaje` |
| Consumo | referencia de servicio en `Connected Services/ServiceReference1` (proxy WCF `RenaperServiceSoapClient`) |

**Uso en el sistema.** En el alta y edición de clientes, el botón **Consultar RENAPER** trae los
datos de identidad del documento y completa nombre, apellido y fecha de nacimiento. El resultado
define el campo `Validado` del cliente, que es el que después habilita cotizar: una identidad sin
registro en el padrón, o con el titular fallecido, deja al cliente sin validar.

**Padrón simulado.** Los documentos de los clientes sembrados (`304567899`, `201112222`,
`278883337`) devuelven sus datos reales. Cualquier otro documento de 7 a 9 dígitos devuelve datos
derivados del propio número (la misma consulta siempre responde lo mismo); los múltiplos de 100
figuran como **fallecidos** y los documentos fuera de ese rango, como **no encontrados**.

---

## 7. Multiidioma — patrón Observer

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

## 8. Puesta en marcha

1. **Base de datos:** ejecutar `database/CotizadorSeguros_DDL.sql` en SQL Server (crea la base
   `CotizadorSeguros` y todas las tablas). Opcional: `database/003_backup_jobs.sql` para los jobs
   de respaldo (SQL Server Agent). Sobre una base existente, correr `database/005_idioma_traduccion.sql`
   (crea `Idioma` y `Traduccion`; los datos los siembra la app).
2. **Cadena de conexión:** definida en `CotizadorSeguros.DAL/BaseDAL.cs`. Ajustar al servidor local.
3. **Compilar y ejecutar** `CotizadorSeguros.sln` con Visual Studio (IIS Express). Al primer
   arranque, `Global.asax` siembra los datos iniciales con `DatosSemilla.Inicializar()` (solo si la
   base está vacía).

### Usuarios sembrados (demo)

| Usuario | Contraseña | Rol |
|---------|-----------|-----|
| `webmaster` | `DemoWebmaster#26` | Webmaster (backup/restore, integridad) |
| `admin` | `DemoAdmin#26` | Administrador (usuarios, catálogos, bitácora) |
| `supervisor` | `DemoSupervisor#26` | Supervisor (operaciones + endosos) |
| `operador` / `operador2` | `DemoOperador#26` | Operador (clientes, vehículos, cotizar, emitir) |

---

## 9. Estructura del repositorio

```
insurmaster-daw/
├─ CotizadorSeguros.GUI/      # capa de presentación (WebForms)
├─ CotizadorSeguros.BO/       # lógica de negocio + patrones + seguridad
├─ CotizadorSeguros.DAL/      # acceso a datos (ADO.NET), cifrado, transacciones
├─ CotizadorSeguros.Entity/   # entidades de dominio
├─ database/                  # DDL consolidado + jobs de backup
└─ CotizadorSeguros.sln
```

---

## 10. Autores

Equipo InsurMaster — Agustín Tamae Nakazato · Ignacio Garcia Gimenez · Valentina Morana
Materia: Desarrollo y Arquitecturas Web — Docente: Ing. Claudio Milio — UAI, 2026.
