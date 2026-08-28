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

## 6. Puesta en marcha

1. **Base de datos:** ejecutar `database/CotizadorSeguros_DDL.sql` en SQL Server (crea la base
   `CotizadorSeguros` y todas las tablas). Opcional: `database/003_backup_jobs.sql` para los jobs
   de respaldo (SQL Server Agent).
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

## 7. Estructura del repositorio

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

## 8. Autores

Equipo InsurMaster — Agustín Tamae Nakazato · Ignacio Garcia Gimenez · Valentina Morana
Materia: Desarrollo y Arquitecturas Web — Docente: Ing. Claudio Milio — UAI, 2026.
