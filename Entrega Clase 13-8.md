# InsurMaster — Entrega de los puntos de la Clase 13/8

Este documento cubre los pedidos de la clase del 13/8: qué se implementó, cómo funciona
y dónde está en el código. Al final hay una sección teórica (Scrum/XP y CORBA) y la
lista de correcciones pendientes del informe principal.

| Pedido de la clase | Estado | Dónde |
| --- | --- | --- |
| Observer para idiomas + ABM de idiomas | Hecho (entrega anterior) | `GUI/Idiomas.aspx`, README §7 |
| Web service SOAP (simulación RENAPER) | Hecho (entrega anterior) | `GUI/RenaperService.asmx`, README §6 |
| Permisos familia-patente: **testear** | Probado | §4 de este documento |
| XML: importación / exportación de una tabla | Hecho; el import ahora es todo-o-nada | `GUI/Clientes.aspx`, `BO/BO_Cliente.cs` |
| DVH/DVV en **todas** las tablas | Hecho | §2 |
| Encriptación de **todas** las tablas | Hecho (columnas sensibles de cada tabla) | §1 |
| Decrypt con SQL | Hecho | §1.3 |
| Filtros y paginación en todas las páginas | Hecho | §3 |
| Scrum/XP, CORBA | Teoría | §6 |

---

## 1. Cifrado con claves de SQL Server

### 1.1 Qué cambió

Antes, solo se cifraban los datos de `Cliente`, y el cifrado se hacía en C# (`CifradoAes`)
con una clave escrita en el código. SQL Server no conocía esa clave, así que **desde SQL
no había forma de leer los datos**.

Ahora el cifrado lo hace el motor, con la jerarquía de claves estándar de SQL Server:

```
Service Master Key (instancia)
  └─ Database Master Key        (protegida por contraseña y por la SMK)
       └─ Certificado CertInsurMaster
            └─ Clave simétrica ClaveInsurMaster (AES_256)
```

- **Escritura:** `ENCRYPTBYKEY(KEY_GUID('ClaveInsurMaster'), @valor)`, con la clave abierta en la misma conexión.
- **Lectura:** `DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, columna)`, que abre la clave sola a través del certificado.
- Toda la lógica está encapsulada en la DAL: `BaseDAL.Cifrar()`, `BaseDAL.Descifrar()` y `BaseDAL.ColumnaDescifrada()`. Las demás capas no se enteran de que el dato está cifrado.

### 1.2 Columnas cifradas

"Todas las tablas" se interpretó como: en cada tabla se cifran los datos sensibles o de
texto libre. No se cifran claves, importes ni fechas, porque eso rompería los filtros, los
totales, el cálculo de primas y las claves foráneas.

| Tabla | Columnas cifradas |
| --- | --- |
| Cliente | Dni, Nombre, Apellido, Email, Telefono, Direccion, CodigoPostal |
| Usuario | Email |
| Vehiculo | NumeroMotor, NumeroChasis |
| Producto, TipoCobertura, FactorRiesgo, Descuento | Descripcion |
| Poliza | MotivoCancelacion |
| PolizaVehiculo | MotivoBaja |
| PolizaVersion, EndosoPoliza | Motivo |
| EventoBitacora | Descripcion, IpAddress |

Las columnas cifradas son `VARBINARY(MAX)`.

**Búsquedas sobre datos cifrados.** `ENCRYPTBYKEY` no es determinista: el mismo DNI
cifrado dos veces da resultados distintos. Por eso no se compara cifrado contra cifrado,
sino que se descifra en el motor (`WHERE DECRYPTBYKEYAUTOCERT(...) = @Dni`). Con el volumen
de una cartera de clientes esto alcanza. La unicidad del DNI la controla `BO_Cliente`.

### 1.3 Descifrar desde SQL

Cualquier usuario con permiso sobre el certificado puede leer los datos en claro desde
SSMS:

```sql
-- Vista que ya devuelve los clientes descifrados
SELECT * FROM VW_ClienteCompleto;

-- O a mano, sobre cualquier columna cifrada
SELECT Id,
       CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, Dni))      AS Dni,
       CONVERT(NVARCHAR(MAX), DECRYPTBYKEYAUTOCERT(CERT_ID('CertInsurMaster'), NULL, Apellido)) AS Apellido,
       Dni AS DniCifrado
FROM Cliente;
```

### 1.4 Migración de la base existente

`database/006_cifrado_sql_y_dvh.sql` (idempotente) crea las claves, cifra en el motor las
columnas que estaban en texto plano y agrega `DVH` a las tablas que no lo tenían. Los
datos de `Cliente`, que estaban cifrados con la clave de C#, se renombran a `*_Legado`. Al
arrancar, la app (`DAL/MigracionCifrado.cs`) los descifra con la clave vieja, los re-cifra
con la del motor y borra las columnas legadas.

**Orden:** primero correr el script 006 y después levantar la app.

> Si la base se restaura en **otra instancia**, la Database Master Key hay que reabrirla
> con su contraseña y volver a protegerla con la Service Master Key de la nueva instancia
> (`OPEN MASTER KEY ...` + `ALTER MASTER KEY ADD ENCRYPTION BY SERVICE MASTER KEY`).

---

## 2. Dígitos verificadores (DVH / DVV) en todas las tablas

- **DVH (horizontal):** un hash SHA-256 de los campos de cada fila, guardado en la columna `DVH`. Si alguien modifica una fila por fuera de la aplicación, el DVH deja de coincidir.
- **DVV (vertical):** un SHA-256 de todos los DVH de la tabla, en orden de `Id`, guardado en la tabla `DigitoVerificador`. Detecta altas y bajas de filas hechas por fuera de la aplicación.

Cobertura: **21 tablas**.

- 9 con un DVH armado en el BO (`VerificadorIntegridad`): Usuario, Cliente, Poliza, PolizaVersion, Cotizacion, Vehiculo, Componente, FamiliaHijo y UsuarioComponente.
- 12 con un DVH genérico por fila (`DAL/DigitoVerificadorFila.cs`), que hashea todas las columnas de la fila: Producto, TipoCobertura, FactorRiesgo, Descuento, CotizacionVehiculo, CotizacionDescuento, FactorRiesgoCliente, PolizaVehiculo, EndosoPoliza, EventoBitacora, Idioma y Traduccion.

Las columnas cifradas entran al DVH como su valor cifrado. Así, cualquier cambio sobre un
dato cifrado también se detecta.

Cada escritura (alta, modificación o baja) vuelve a sellar el DVH de la fila y el DVV de
la tabla. Al arrancar la app se verifican todas las tablas. Si hay diferencias, el sistema
entra en modo mantenimiento: solo el Webmaster puede entrar a `Mantenimiento.aspx`, donde
ve las diferencias y elige entre restaurar un backup o recalcular los dígitos.

---

## 3. Filtros y paginación

Todas las páginas de listado tienen una barra de filtros (texto libre más los combos que
corresponden, con botones Buscar y Limpiar) y paginación de `GridView`
(`AllowPaging`, `PageIndexChanging`). Al filtrar se vuelve a la página 1.

| Página | Filtros |
| --- | --- |
| Clientes | apellido / nombre / DNI / email, validado |
| Vehiculos | patente / marca / modelo, tipo |
| Usuarios | usuario / email, estado, familia |
| Polizas | número / cliente, estado, fechas |
| Cotizaciones | número / cliente, estado |
| Productos, Descuentos | texto, tipo |
| Coberturas | texto, categoría |
| FactoresRiesgo | texto (dentro de la solapa de cada tipo de factor) |
| Familias, Patentes | texto, origen (sistema / creadas por usuario) |
| Bitacora, Idiomas | ya tenían filtros y paginación |
| BackupRestore, PolizaDetalle, Mantenimiento | solo paginación |

Los botones por fila (Editar, Baja, etc.) usan el `Id` de la fila como `CommandArgument`
y no su posición en la grilla. Por eso siguen funcionando en cualquier página.

---

## 4. Prueba de familia-patente

Se probó con un programa de pruebas contra una base local:

1. Se crea la familia A con la patente `COTIZAR`.
2. Se crea la familia B, que contiene a la familia A y a la patente `ABM_CLIENTE`.
3. Un usuario con la familia B **hereda** `COTIZAR` (B → A → COTIZAR), tiene `ABM_CLIENTE` y **no** tiene `ABM_USUARIO`.
4. Intentar que A contenga a B (un **ciclo**) da una `ExcepcionNegocio`.
5. Si se saca `COTIZAR` de A, el usuario **pierde el permiso sin volver a loguearse**.

Además se recorrieron las pantallas con cada rol. Por ejemplo, el Webmaster solo accede a
Backup y Bitácora, y el resto de las páginas lo redirige a Inicio.

---

## 5. Otros arreglos de esta entrega

- **Import XML todo-o-nada:** antes, si fallaba el cliente 5 de 10, los 4 primeros quedaban grabados. Ahora el import corre dentro de una `UnidadDeTrabajo` (transacción): o entran todos o no entra ninguno.
- **Vehiculos.aspx:** la página fallaba siempre, porque al markup le faltaban controles que el code-behind usaba (`HfClienteId`, `LblCliente`, `HfVehId`). Ya funciona.

---

## 6. Marco teórico

### 6.1 Scrum

Scrum es un marco ágil para desarrollar productos en iteraciones cortas, de duración fija,
llamadas **sprints** (habitualmente de 1 a 4 semanas).

- **Roles:** *Product Owner* (prioriza el *Product Backlog* y representa al negocio), *Scrum Master* (facilita el proceso y remueve impedimentos) y *Developers* (el equipo que construye el incremento).
- **Eventos:** *Sprint Planning* (qué se hace en el sprint y cómo), *Daily Scrum* (sincronización diaria de 15 minutos), *Sprint Review* (se muestra el incremento a los interesados) y *Sprint Retrospective* (se mejora la forma de trabajar).
- **Artefactos:** *Product Backlog*, *Sprint Backlog* e *Incremento*, que tiene que cumplir la *Definition of Done*.

### 6.2 XP (Extreme Programming)

XP es una metodología ágil centrada en las prácticas de ingeniería. Sus valores son
comunicación, simplicidad, retroalimentación, coraje y respeto. Sus prácticas principales
son: programación de a pares, desarrollo guiado por pruebas (TDD), integración continua,
entregas pequeñas y frecuentes, diseño simple, refactorización, propiedad colectiva del
código, estándares de codificación y ritmo sostenible.

Scrum y XP se complementan. Scrum organiza el **trabajo** (qué y cuándo) y XP define
**cómo** se construye el software.

**En InsurMaster** se ven prácticas de XP:

- **Integración continua:** cada push a `master` compila y despliega en IIS (`.github/workflows/deploy.yml`).
- **Entregas pequeñas:** commits acotados por funcionalidad.
- **Estándares de codificación:** las convenciones del informe §1.3.
- **Propiedad colectiva del código:** una rama por integrante sobre el mismo repositorio.

> *A completar por el equipo:* cómo se organizaron las iteraciones (duración, reparto
> del backlog entre integrantes, reuniones).

### 6.3 CORBA

**CORBA** (*Common Object Request Broker Architecture*) es un estándar del OMG de los años
90 para invocar objetos remotos entre lenguajes y plataformas distintas.

- **IDL** (*Interface Definition Language*): la interfaz del objeto remoto se define en un lenguaje neutral. A partir de ella se generan el *stub* (lado cliente) y el *skeleton* (lado servidor) para cada lenguaje.
- **ORB** (*Object Request Broker*): el intermediario que localiza el objeto, serializa la llamada (*marshalling*) y la transporta.
- **IIOP:** el protocolo binario que usan los ORB para comunicarse sobre TCP/IP.

Hoy está **en desuso**, por su complejidad, porque los protocolos binarios tienen
problemas para atravesar firewalls y porque el acoplamiento entre cliente y servidor es
fuerte. Lo reemplazaron los servicios web: primero **SOAP** (XML sobre HTTP, contrato
WSDL) y después **REST**/JSON y gRPC.

**Relación con el TP:** el servicio RENAPER (`RenaperService.asmx`) cumple el mismo rol que
un objeto CORBA remoto, pero con SOAP. El **WSDL** equivale al IDL, la *Service Reference*
generada en Visual Studio equivale al *stub*, y HTTP + XML reemplazan al ORB + IIOP.

---

## 7. Correcciones pendientes del informe principal

El informe quedó desactualizado respecto del código. Hay que corregir:

| Sección | Dice | Debe decir |
| --- | --- | --- |
| 1.1.2, 1.4.1, 1.4.4, 1.5, 1.7, 2.2.1 | BCrypt (work factor 10), contraseña mínima de 6 caracteres | **PBKDF2** (`Rfc2898DeriveBytes`, HMAC-SHA256, 100.000 iteraciones, sal de 16 bytes, hash de 32 bytes, comparación en tiempo constante; `BO/Hashing.cs`) con política de complejidad (`BO_Usuario.ValidarPoliticaPassword`) |
| 1.7 | Solo hash de contraseñas | Agregar el cifrado reversible de columnas con claves de SQL Server (§1 de este documento) |
| 1.13 | Módulo 11 sobre DNI, "no implementado" | **DVH/DVV con SHA-256 en 21 tablas** (§2 de este documento) |
| 1.1.5, 1.12.1, 2.4.2 | 3 roles y 11 permisos; usuario admin/demoadmin-26 | **4 familias** (Operador, Supervisor, Administrador, **Webmaster**) y **15 patentes** (se suman ABM_FAMILIA, ABM_PATENTE, ABM_IDIOMA y WEBMASTER). Usuarios sembrados: webmaster, admin, supervisor y operador |
| 1.2.3, 1.6.2, 2.1 | MapaRiesgo.aspx | **No existe.** Sacarla y agregar: Cotizaciones, Familias, Patentes, Idiomas, BackupRestore y Mantenimiento |
| 1.12.5 | CU-08 Reporte de Siniestro | **No está implementado.** Sacarlo o marcarlo como trabajo futuro |
| 1.10.1, 1.10.5 | "Scripts de backup no incluidos" | Están en `database/003_backup_jobs.sql`, y la pantalla es `BackupRestore.aspx` |
| 1.6.4, 1.6.6, 1.9.1 | 16 tablas; lista de DAL vieja | Agregar PolizaVersion, DigitoVerificador, Idioma y Traduccion, y las DAL nuevas (Patente, DigitoVerificador, Backup, Restore, Idioma, Traduccion, UnidadDeTrabajo) |
| 2.4.1 | Cadena de conexión en Web.config | Está encapsulada en `BaseDAL` (pedido de la cátedra) |
| — | — | Faltan secciones de **multiidioma (Observer)**, **servicio web RENAPER**, **XML import/export** y **CI/CD** (están en el README §6–§8) |
| README §4 | Cita `../informe/Historial_de_Revision.md` | Ese archivo no está en el repo |
