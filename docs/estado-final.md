# InsurMaster — estado final

Relevado el 23/12/2026 sobre el commit `f541933` de `master`. Los números salen del código, de los scripts y de las pruebas, no de documentos anteriores. Cómo se obtuvo cada uno está al lado.

## 1. Totales

| Qué | Cuánto | De dónde sale |
|---|---:|---|
| Tablas | **36** | `CREATE TABLE` en `database/CotizadorSeguros_DDL.sql` |
| Tablas protegidas con DVH y DVV | **35** | Todas menos `DigitoVerificador`, que guarda los DVV. Lo controla `IntegridadTests.TablasProtegidas_SonLasSelladasMasLasDeDvhPropio` |
| Pruebas | **397, pasan las 397** | `dotnet test` sobre el commit `f541933`, 19 min, base LocalDB temporal |
| Páginas `.aspx` | **36** | `CotizadorSeguros.GUI/*.aspx` (incluye Login, Logout, ErrorPage y NoEncontrado) |
| Handlers `.ashx` | **3** | `Chatbot.ashx`, `Renaper.ashx`, `VehiculosCliente.ashx` |
| Otros puntos de entrada | 1 servicio `.asmx` y 1 control `.ascx` | `RenaperService.asmx` (padrón simulado), `CambiosRegistro.ascx` (historial de cambios) |
| Patentes | **22** | 15 de la semilla original + 7 agregadas después (`DatosSemilla.PatentesNuevas`), contadas en una base recién creada |
| Familias | **4** | Operador, Supervisor, Administrador y Webmaster |
| Preguntas del asistente | **69 programadas** | `docs/asistente-preguntas.md`, que la prueba `ChatbotPreguntasTests` compara con la semilla |
| Scripts de la base | **18** + 1 en `legacy/` | 15 migraciones (003, 005 a 018) y 3 de creación (`CotizadorSeguros_DDL.sql`, `CotizadorSeguros_MASTER.sql`, `InsurMaster_COMPLETO.sql`); `legacy/004` ya está incluido en el DDL |

**Preguntas del asistente por rol** (una pregunta sin patente la ven todos):

| Rol | Preguntas |
|---|---:|
| Operador | 44 |
| Supervisor | 51 |
| Administrador | 60 |
| Webmaster | 40 |

**Patentes de cada familia** (semilla):

| Familia | Patentes | Cuántas |
|---|---|---:|
| Operador | `ABM_CLIENTE`, `ABM_VEHICULO`, `COTIZAR`, `EMITIR_POLIZA`, `DENUNCIAR_SINIESTRO`, `REGISTRAR_PAGO` | 6 |
| Supervisor | las del Operador + `ENDOSAR_POLIZA`, `RESOLVER_SINIESTRO`, `VER_REPORTES` | 9 |
| Administrador | todas menos `WEBMASTER`, `BLOQUEAR_USUARIO` y `GESTIONAR_INCIDENCIAS` | 19 |
| Webmaster | `WEBMASTER`, `VER_BITACORA`, `BLOQUEAR_USUARIO`, `GESTIONAR_INCIDENCIAS` | 4 |

Usuarios de la semilla, **solo en Debug**: `webmaster`, `admin`, `supervisor`, `operador` y `operador2` (las contraseñas se entregan aparte). Tienen que cambiar la contraseña en el primer ingreso y, por ser de demo, lo pueden saltear. En Release la base vacía arranca solo con `webmaster` y `admin`, con la contraseña de la variable `INSURMASTER_CLAVE_INICIAL` y cambio obligatorio (auditoría A-01).

## 2. Funcionalidades nuevas desde el commit `19f3599`

| Funcionalidad | Qué hace | Quién (patente) | Pantalla |
|---|---|---|---|
| RF-01 Bloqueo manual | Bloquear y desbloquear usuarios e IP, con motivo y registro en la bitácora | Webmaster (`BLOQUEAR_USUARIO`) | Seguridad de usuarios |
| RF-02 Intentos de login | Registro de cada intento (IP cifrada), con filtros y exportación a PDF | Webmaster (`BLOQUEAR_USUARIO`) | Seguridad de usuarios |
| RF-03 Actividad sospechosa | Bloquea una IP con muchos fallos o muchos usuarios probados; avisa si el usuario tiene forma de inyección SQL | Automático; lo ve el Webmaster | Bitácora, tablero, Seguridad de usuarios |
| RF-04 Asistente de ayuda | Responde preguntas por palabras clave, según el rol, en español e inglés | Todos; lo administra quien tiene `ABM_CHATBOT` (Administrador) | Botón Ayuda; Asistente de ayuda |
| RF-05 RENAPER desacoplado | Consulta de identidad por una interfaz, con un padrón simulado coherente con la demo | Quien tiene `ABM_CLIENTE` | Clientes |
| AJAX | Consulta del DNI sin recargar la página y vehículos del cliente al cotizar | `ABM_CLIENTE` y `COTIZAR` | Clientes, Cotizar |
| RF-06 Incidencias | Se abren solas (integridad, bloqueo de IP, inyección, restore, errores) y los usuarios reportan problemas | Las gestiona el Webmaster (`GESTIONAR_INCIDENCIAS`); reportar, cualquiera | Incidencias, Reportar un problema |
| RF-07 Recuperar contraseña | Link por correo, de un solo uso, que vence | Cualquiera, sin sesión | Recuperar contraseña, Restablecer contraseña |
| RF-08 Reportes | Conversión de cotizaciones, primas, pólizas por vencer, mora y seguridad; Excel (CSV) y PDF | `VER_REPORTES` (Administrador, Supervisor); seguridad, Webmaster | Reportes |
| RF-09 Accesibilidad y configuración | Modo oscuro, contraste, etiquetas, foco visible; parámetros del sistema | Todos; la configuración, el Webmaster (`WEBMASTER`) | Menú de usuario; Configuración |
| RF-10 Traducciones | Todo texto en español e inglés; fechas, números y moneda según el idioma | Todos | Todas |
| D-01 a D-07 | Estados separados de las acciones, columnas que no cortan datos, confirmación antes de acciones peligrosas, botones uniformes, tablero del Webmaster | Todos | Todas |
| M-06 Sesiones activas | Ver las sesiones abiertas y cerrarlas | El Webmaster las de todos; cada usuario, las suyas | Seguridad de usuarios, Mis sesiones |
| M-02 Doble factor | Código TOTP de una app autenticadora después de la contraseña; 8 códigos de recuperación | Obligatorio con `WEBMASTER` o `ABM_USUARIO` (webmaster y admin) | Doble factor; reinicio en Seguridad de usuarios |
| M-01 Siniestros | Denuncia, evaluación, aprobación o rechazo y pago, con historial; cuentan para la prima | Denuncian `DENUNCIAR_SINIESTRO` (Operador, Supervisor, Administrador); resuelven `RESOLVER_SINIESTRO` (Supervisor, Administrador) | Detalle de póliza, Siniestros |
| M-04 Cuotas y mora | Cuotas según la forma de pago, registro de pagos y suspensión automática por mora | `REGISTRAR_PAGO` (Operador, Supervisor, Administrador) | Detalle de póliza, Cuotas vencidas, Reportes |
| M-05 Historial de cambios | Valor anterior y nuevo, cifrados, de cada campo cambiado | Cada ABM ve el de lo suyo; el Webmaster, todo | Pestaña "Historial de cambios" de cada diálogo; Historial de cambios |
| M-03 Alertas por correo | Correo a los webmasters cuando se abre una incidencia crítica | Webmasters con email | (correo) |
| M-07 Correo real | SMTP por variables de entorno y botón de correo de prueba | Webmaster | Configuración |
| Auditoría A-04 | La BO repite el control de patentes de cada pantalla | Todos | (sin cambios visibles) |
| Auditoría A-05 | Con la integridad comprometida, las consultas AJAX también se rechazan | Todos | Lleva a Mantenimiento |

## 3. Datos de demo

Con la base recién creada (`InsurMaster_COMPLETO.sql` o la semilla) hay 3 clientes y 2 pólizas. En **Debug**, al arrancar la app se cargan además 22 clientes con historia de varios meses y la póliza en mora (`DatosDemoHistoricos`). En Release no se cargan.

Las fechas de pólizas, cotizaciones y cuotas son **relativas al día de la carga**. La edad es la de hoy, 23/12/2026.

### Clientes (26)

| Cliente | DNI | Nacimiento | Edad | Zona |
|---|---|---|---:|---|
| Juan Perez | 31163703 | 15/03/1991 | 35 | CABA |
| María Gonzalez | 37843948 | 20/07/1998 | 28 | GBA |
| Carlos Rodriguez | 20622679 | 05/11/1971 | 55 | INTERIOR |
| Lucía Ferreyra | 33704440 | 11/02/1994 | 32 | CABA |
| Martín Aguirre | 28377109 | 23/06/1987 | 39 | CABA |
| Sofía Benítez | 38731598 | 04/10/1999 | 27 | CABA |
| Federico Castro | 24313359 | 30/01/1979 | 47 | CABA |
| Valeria Domínguez | 18872392 | 17/05/1968 | 58 | CABA |
| Gonzalo Herrera | 40855667 | 09/08/2001 | 25 | CABA |
| Carla Medina | 27535914 | 02/12/1985 | 41 | CABA |
| Diego Acosta | 23004037 | 14/03/1976 | 50 | GBA |
| Romina Ruiz | 31313072 | 28/07/1991 | 35 | GBA |
| Pablo Molina | 26667559 | 06/11/1983 | 43 | GBA |
| Agustina Ortiz | 37173562 | 19/04/1997 | 29 | GBA |
| Sergio Navarro | 16949263 | 25/09/1964 | 62 | GBA |
| Florencia Godoy | 29235570 | 08/01/1989 | 37 | GBA |
| Emiliano Rojas | 41319855 | 30/06/2002 | 24 | GBA |
| Daniela Vera | 25626364 | 13/02/1981 | 45 | INTERIOR |
| Ramiro Paz | 21094487 | 21/08/1972 | 54 | INTERIOR |
| Julieta Sosa | 35388370 | 27/11/1995 | 31 | INTERIOR |
| Nicolás Peralta | 27939827 | 02/04/1986 | 40 | INTERIOR |
| Mariela Quiroga | 13862498 | 15/10/1958 | 68 | INTERIOR |
| Luis Ibarra | 22512441 | 19/12/1975 | 51 | RURAL |
| Laura Cabrera | 30442686 | 07/03/1990 | 36 | RURAL |
| Carlos Moreno | 19357781 | 11/07/1969 | 57 | RURAL |
| Nicolás Paredes | 35128846 | 12/09/1990 | 36 | CABA |

Los tres primeros son de la semilla; Nicolás Paredes es el de la póliza en mora. Todos quedan validados contra el padrón simulado.

### Pólizas (49), cotizaciones (82) y vehículos (47)

Contadas en una base temporal con la demo completa cargada:

| Estado | Pólizas |
|---|---:|
| Vigente | 34 |
| Vigente en la base, pero con la vigencia terminada (se muestra como vencida) | 8 |
| Suspendida | 3 |
| Cancelada | 2 |
| Renovada | 2 |

Formas de pago: 15 mensuales, 12 de contado, 10 anuales, 7 semestrales y 5 trimestrales. Hay 56 endosos.

Para mostrar:

- **Juan Perez**: la flota (Corolla y EcoSport), Terceros Completos Plata, de contado, vigente.
- **María Gonzalez**: el Gol, Todo Riesgo Plata, mensual, vigente, con el siniestro rechazado.
- **Suspendidas**: Sofía Benítez, Laura Cabrera y Nicolás Paredes (por mora).
- **Canceladas**: Sergio Navarro y Julieta Sosa. **Renovadas**: Carlos Moreno y Lucía Ferreyra.

### Siniestros (20)

- **El rechazado de María** (`SIN-…-002`): granizo, "Abolladuras en el techo y el capot por granizo.", estimado en $ 450.000, sobre su póliza y el Gol. Pasó por En evaluación ("Se pidió el peritaje del vehículo.") y quedó Rechazado ("El peritaje indica que los golpes son anteriores a la póliza.").
- Los otros 19 son históricos aprobados, sin póliza ni vehículo, "Migrado del valor manual": los que antes se cargaban a mano como cantidad.

### Póliza en mora

Nicolás Paredes (DNI 35128846), Volkswagen Polo AF417KD, mensual, emitida 75 días antes de la carga. La primera cuota está paga y hay **dos vencidas**, de 45 y 14 días aproximadamente. Por superar `MORA_DIAS` (30) está **Suspendida** por mora. Al registrar el pago de las vencidas en Cuotas vencidas o en el detalle de la póliza, se reactiva sola con el endoso Activar.

## 4. Demo de alteración

**El UPDATE** (en SSMS, sobre la base de la demo):

```sql
UPDATE Siniestro SET Estado = N'Aprobado' WHERE Estado = N'Rechazado' AND EsHistorico = 0;
```

Cambia una fila: el siniestro rechazado de María pasa a Aprobado sin pasar por la aplicación. Si se aceptara, contaría para el factor de antecedentes de su próxima cotización.

**Quién lo detecta.** La verificación de integridad se reutiliza 60 s y se refresca en el próximo pedido de una página, así que lo detecta en menos de un minuto. Encuentra dos diferencias: el **DVH de la fila `Siniestro #2`** y el **DVV de la tabla `Siniestro`**. Comprobado en una base temporal.

**Qué muestra.**

- Cualquier usuario con sesión es llevado a **Mantenimiento** ("Sistema en mantenimiento"); las consultas AJAX responden 503.
- El webmaster ve la tabla "Qué se detectó" (dónde y qué pasó) y las dos salidas: **Recalcular dígito verificador** y **Restaurar desde backup**.
- Se abre una **incidencia de Integridad** con un evento **Crítico** en la bitácora, y se manda la alerta por correo a los webmasters (M-03) si el correo está configurado.

**Cómo se vuelve atrás.**

- **Restaurar** un backup anterior al cambio (recomendado): vuelve el dato al valor original. Mientras la integridad está comprometida no se hacen backups automáticos, así que no se pisan los puntos de restauración. Conviene hacer un backup manual antes de la demo.
- **Recalcular**: acepta los datos actuales como correctos. El siniestro queda Aprobado y se vuelven a sellar las tablas.
- Para repetir la demo sin restaurar: `UPDATE Siniestro SET Estado = N'Rechazado' WHERE Estado = N'Aprobado' AND EsHistorico = 0;`. La verificación vuelve a dar 0 diferencias (comprobado). La incidencia queda abierta hasta que el webmaster la cierre.

## 5. Seguridad, resumida

Valores por defecto del código. Los de `Configuracion` los puede cambiar el webmaster dentro de un rango.

| Tema | Qué hay |
|---|---|
| Cifrado | Datos personales y sensibles cifrados en el motor (del cliente: DNI, nombre, apellido, email, teléfono, dirección y código postal; email de los usuarios; motor y chasis de los vehículos; IP y usuario escrito en los intentos de login; motivos y comentarios) con `ENCRYPTBYKEY`: clave simétrica AES-256, protegida por el certificado `CertInsurMaster` y la master key. La contraseña de la master key no está en el repositorio: se pasa a los scripts con `DMK_PASSWORD` |
| Hashes de contraseña | PBKDF2-HMAC-SHA256, 100.000 iteraciones, sal aleatoria de 16 bytes y hash de 32 bytes, comparación en tiempo constante. Los hashes viejos se actualizan en el próximo ingreso |
| Política de contraseñas | De 8 a 128 caracteres, con mayúscula, minúscula, número y carácter especial |
| Bloqueo de cuenta | 3 contraseñas incorrectas seguidas (`LOGIN_INTENTOS_BLOQUEO`, de 2 a 10). Desbloqueo por el webmaster |
| Bloqueo de IP | 10 fallos o 3 usuarios distintos desde una IP en 5 minutos la bloquean 15 minutos (`SEGURIDAD_IP_*`) |
| Doble factor | TOTP (RFC 6238): 6 dígitos, período de 30 s, se acepta un período de desfase, cada código sirve una vez. 8 códigos de recuperación de un solo uso. Obligatorio con `WEBMASTER` o `ABM_USUARIO` |
| Sesiones | Se cierran tras 20 minutos sin actividad (`SESION_MINUTOS`). Token propio aleatorio de 32 bytes, nuevo en cada ingreso; cookies `HttpOnly` y `SameSite=Lax`. En la base solo el hash del token; el webmaster puede cerrar cualquier sesión |
| Recuperación de contraseña | Link de un solo uso, vence en 30 minutos (`RECUPERACION_MINUTOS`), como mucho 3 pedidos por hora, misma respuesta exista o no el usuario |
| Permisos | Patentes y familias (Composite), controladas en la página y otra vez en la BO |
| Integridad | DVH por fila y DVV por tabla (SHA-256) en 35 tablas; con una diferencia el sistema entra en mantenimiento |
| Backups | Manual; al iniciar sesión, como mucho uno cada 60 minutos (`BACKUP_LOGIN_INTERVALO_MINUTOS`); programado si el último tiene 24 h o más (revisa cada hora); 7 archivos rotativos, uno por día de la semana. No se hacen automáticos con la integridad comprometida |
| Bitácora | Toda operación significativa, con severidad; la exportación a PDF también queda registrada |

## 6. Pendientes y limitaciones conocidas

- **Usuarios de demo en una base que ya existía** (A-01): el 018 no marca a los usuarios que ya estaban. Si una base que se actualizó tiene todavía las contraseñas de demo, hay que cambiarlas. Las contraseñas de demo siguen en `DatosSemilla.cs`, pero solo se compilan en Debug.
- **Secretos viejos en el historial de git** (A-02): la contraseña de `sa`, una clave AES anterior y una contraseña anterior de la master key. Desde el repositorio no se puede saber si siguen vigentes.
- **El usuario de la app es `db_owner` y `dbcreator`** (A-07), porque la app hace el restore. No son permisos mínimos.
- **PBKDF2 con 100.000 iteraciones**, contra las 600.000 que recomienda OWASP (A-12): subirlas lleva el login a unos 2 s y el alta del doble factor a unos 15 s.
- **El RENAPER es simulado**: `RenaperService.asmx` devuelve datos de prueba y responde sin sesión, así que solo atiende pedidos de la propia compu; por el túnel o desde otra máquina da 403 (A-16). Conectar un padrón real exigiría autenticación y límite de pedidos.
- **Rendimiento**: los listados de clientes se descifran completos y se paginan en memoria (A-09). No se midió con muchos datos.
- **Pruebas de la GUI**: las páginas se revisan leyendo su texto, no ejecutándolas. Según la medición de la auditoría (sección 7, hecha antes de las correcciones), las pruebas cubren el 2,3 % de las líneas de la GUI. `BO_Backup` no tenía ninguna línea cubierta; `BO_Patente` y `BO_Descuento` tampoco, y ahora las pruebas de permisos (A-04) pasan por sus altas, modificaciones y bajas, pero no se volvió a medir.
- **Una prueba intermitente**: `M05_LosValoresQuedanCifrados_YSellados` falló una vez y pasó en las dos corridas siguientes. No se encontró la causa.
- **Los datos de demo históricos** solo se cargan en Debug.
- **El doble factor del webmaster** solo se da de alta desde el propio servidor o con la clave de emergencia.
- **El correo** necesita un servidor SMTP configurado por variables de entorno. Sin eso, en Debug los correos quedan como `.eml` en `App_Data/Correos`.
- **M-08** no está hecho: espera el visto bueno de Ignacio y Agus.
- El detalle de cada hallazgo y lo que queda está en `docs/auditoria-2026-12.md`, sección 9.
