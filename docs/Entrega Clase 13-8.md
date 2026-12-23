# InsurMaster — Entrega de los puntos de la Clase 13/8

Este documento cubre los pedidos de la clase del 13/8: qué se implementó, cómo funciona
y dónde está en el código. Al final hay una sección teórica (Scrum/XP y CORBA) y la
lista de correcciones pendientes del informe principal.

> **Nota (23/12/2026):** este documento muestra el estado del 13/8 y no se actualiza. Desde entonces
> las correcciones de la sección 7 se aplicaron al informe, el CU-08 (siniestros) está implementado
> y los números cambiaron (por ejemplo, hoy son 35 tablas con DVH y DVV y 22 patentes). Los números
> vigentes están en `docs/estado-final.md`.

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
cifrado dos veces da resultados distintos. Por eso no se puede comparar cifrado contra
cifrado ni poner un `UNIQUE` sobre la columna `Dni`.

La búsqueda y la unicidad del DNI van por una columna aparte, `Cliente.DniHash`, con el
índice `UQ_Cliente_DniHash`:

```sql
-- dbo.fn_HashDni
HASHBYTES('SHA2_256', SIGNBYCERT(CERT_ID('CertInsurMaster'), @Dni))
```

- **Por qué la firma y no un SHA-256 simple:** un DNI tiene unos 10^8 valores posibles, así que un hash sin clave se revierte por fuerza bruta en minutos. La firma con el certificado es determinista (el mismo DNI da siempre el mismo hash), pero calcularla requiere la clave privada del certificado, que está protegida por la Database Master Key.
- **No agrega ninguna clave al código:** usa el mismo certificado del cifrado.
- **Búsqueda rápida:** `ObtenerPorDni` calcula el hash una vez y busca por el índice, en vez de descifrar todos los DNI de la tabla.
- **Si dos altas con el mismo DNI se cruzan,** la base rechaza la segunda y `BO_Cliente` la informa como "DNI ya registrado".
- **Protegido por la verificación de integridad:** `DniHash` no forma parte del DVH (se deriva del DNI), así que el verificador controla aparte que cada `DniHash` corresponda a su DNI. Si alguien lo cambiara a mano para que una búsqueda devuelva otro cliente, se detecta como una diferencia de integridad.
- **Consecuencia:** si se regenera el certificado `CertInsurMaster`, hay que recalcular `DniHash` de todos los clientes.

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

El 006 también crea la función `dbo.fn_HashDni` y agrega `Cliente.DniHash` vacía (`NULL`).
Después de migrar los clientes, la app la completa y controla que no haya DNI repetidos.
Si los hay, informa los Id de los clientes y no crea el índice (se reintenta en el próximo
arranque). Si no, pasa la columna a `NOT NULL` y crea el `UNIQUE`, que reemplaza al viejo
`UQ_Cliente_Dni`.

**Orden:** primero correr el script 006 y después levantar la app.

> Si la base se restaura en **otra instancia**, la Database Master Key hay que reabrirla
> con su contraseña y volver a protegerla con la Service Master Key de la nueva instancia
> (`OPEN MASTER KEY ...` + `ALTER MASTER KEY ADD ENCRYPTION BY SERVICE MASTER KEY`).

---

## 2. Dígitos verificadores (DVH / DVV) en todas las tablas

- **DVH (horizontal):** un hash SHA-256 de los campos de cada fila, guardado en la columna `DVH`. Si alguien modifica una fila por fuera de la aplicación, el DVH deja de coincidir.
- **DVV (vertical):** un SHA-256 de todos los DVH de la tabla, en orden de `Id`, guardado en la tabla `DigitoVerificador`. Detecta altas y bajas de filas hechas por fuera de la aplicación. En las tablas con DVH genérico el DVV es **encadenado**: `DVV = SHA-256(DVV anterior + DVH de la fila)`, recorriendo las filas en orden de `Id` (se guarda con el prefijo `v2:`). Así, agregar una fila actualiza el DVV en tiempo constante, sin releer la tabla.

Cobertura: **21 tablas**.

- 9 con un DVH armado en el BO (`VerificadorIntegridad`): Usuario, Cliente, Poliza, PolizaVersion, Cotizacion, Vehiculo, Componente, FamiliaHijo y UsuarioComponente.
- 12 con un DVH genérico por fila (`DAL/DigitoVerificadorFila.cs`), que hashea todas las columnas de la fila: Producto, TipoCobertura, FactorRiesgo, Descuento, CotizacionVehiculo, CotizacionDescuento, FactorRiesgoCliente, PolizaVehiculo, EndosoPoliza, EventoBitacora, Idioma y Traduccion.

Las columnas cifradas entran al DVH como su valor cifrado. Así, cualquier cambio sobre un
dato cifrado también se detecta.

Cada escritura (alta, modificación o baja) vuelve a sellar el DVH de la fila y el DVV de
la tabla. Al arrancar la app se verifican todas las tablas. Si hay diferencias, el sistema
entra en modo mantenimiento: solo el Webmaster puede entrar a `Mantenimiento.aspx`, donde
ve las diferencias y elige entre restaurar un backup o recalcular los dígitos.

**Concurrencia.** Cada escritura en una tabla con DVH genérico (la fila, su DVH y el DVV
de la tabla) es una sola transacción, serializada por tabla con `sp_getapplock`: el lock
se toma antes de escribir y se libera en el commit (`BaseDAL.EscribirSellado`). El
verificador lee las filas y el DVV en una transacción **snapshot**: una foto de lo ya
confirmado, que no frena a las escrituras (si la base no tiene snapshot habilitado, usa el
mismo lock en modo compartido). Antes, un login
podía caer justo entre el `INSERT` y el sellado de una fila de la bitácora, ver la fila
sin DVH y rechazar el ingreso con "El sistema no está disponible" (lo reprodujimos).
Ahora el login espera a que termine la escritura. El lock por tabla también evita
deadlocks entre dos transacciones que escriben en la misma tabla.

**Verificación en el login.** La verificación completa recorre todas las tablas y crece
con la bitácora: con 30.000 eventos, un login tardaba unos 6,5 s, porque además la
verificación se hacía dos veces por login. Ahora el login y el dashboard reutilizan la
última verificación si tiene menos de 60 segundos; si llegan varios logins juntos,
comparten una sola. El arranque, `Mantenimiento.aspx` y el recálculo del webmaster siguen
verificando todo. Las escrituras de la app mantienen los dígitos al día, así que lo único
que se demora es detectar una manipulación hecha por fuera de la app: como mucho 60 s.
Si alguna tabla no se pudo verificar (por un error de la base o porque el lock tardó
demasiado), ese resultado no se reutiliza y el próximo login vuelve a verificar.

Medido sobre la base de prueba con 30.000 eventos:

| Operación | Antes | Ahora |
| --- | --- | --- |
| Login | ~6,5 s | ~1,7 s |
| Escribir un evento en la bitácora | ~570 ms (recalculaba el DVV leyendo la tabla entera) | ~19 ms (DVV encadenado) |
| Verificación con una escritura en curso | esperaba a la escritura (~5 s) | 0,6 s (snapshot) |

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

Arreglos que salieron de una auditoría del código:

- **DNI duplicado al modificar:** al editar un cliente se podía poner el DNI de otro. Ahora se controla, igual que en el alta.
- **Import XML y DVV:** si fallaba el recálculo del DVV durante el import, el error se ignoraba y los clientes se grababan con el DVV desactualizado. Ahora el error deshace el import completo.
- **Migración de clientes legados:** si un dato viejo no se puede descifrar, el error dice qué cliente y qué campo fallaron, la migración se deshace entera (las columnas `*_Legado` quedan intactas para corregir el dato) y la app arranca igual en vez de caerse.
- **`VW_PolizaActiva`:** es un `SELECT p.*` y, después de que el 006 recrea una columna de `Poliza`, devolvía columnas corridas. El 006 ahora la refresca con `sp_refreshview`.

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
| 1.1.5, 1.12.1, 2.4.2 | 3 roles y 11 permisos; usuario admin/admin123 | **4 familias** (Operador, Supervisor, Administrador, **Webmaster**) y **15 patentes** (se suman ABM_FAMILIA, ABM_PATENTE, ABM_IDIOMA y WEBMASTER). Usuarios sembrados: webmaster, admin, supervisor y operador |
| 1.2.3, 1.6.2, 2.1 | MapaRiesgo.aspx | **No existe.** Sacarla y agregar: Cotizaciones, Familias, Patentes, Idiomas, BackupRestore y Mantenimiento |
| 1.12.5 | CU-08 Reporte de Siniestro | **No está implementado.** Sacarlo o marcarlo como trabajo futuro |
| 1.10.1, 1.10.5 | "Scripts de backup no incluidos" | Están en `database/003_backup_jobs.sql`, y la pantalla es `BackupRestore.aspx` |
| 1.6.4, 1.6.6, 1.9.1 | 16 tablas; lista de DAL vieja | Agregar PolizaVersion, DigitoVerificador, Idioma y Traduccion, y las DAL nuevas (Patente, DigitoVerificador, Backup, Restore, Idioma, Traduccion, UnidadDeTrabajo) |
| 2.4.1 | Cadena de conexión en Web.config | Está encapsulada en `BaseDAL` (pedido de la cátedra) |
| — | — | Faltan secciones de **multiidioma (Observer)**, **servicio web RENAPER**, **XML import/export** y **CI/CD** (están en el README §6–§8) |
| README §4 | Cita `../informe/Historial_de_Revision.md` | Ese archivo no está en el repo |
