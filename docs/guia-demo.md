# Guía para preparar la compu de la demo

Para alguien que clona el repositorio de cero en Windows y quiere dejar InsurMaster listo para presentar. **Este archivo no tiene contraseñas, claves ni cadenas de conexión:** el repositorio es público. Las credenciales de los usuarios iniciales se entregan aparte.

## 1. Requisitos

- **Windows 10 u 11.**
- **Visual Studio 2022 o posterior** con la carga de trabajo "Desarrollo de ASP.NET y web" (trae IIS Express y las plantillas de .NET Framework).
- **.NET Framework 4.8** (developer pack): viene con Windows actualizado y con Visual Studio.
- **SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`): viene con Visual Studio. Para comprobarlo: `sqllocaldb info` tiene que listar `MSSQLLocalDB`.
- **sqlcmd** o **SQL Server Management Studio**, para correr los scripts.
- **Git.**
- **cloudflared**, si se va a mostrar el sitio desde otra máquina o el celular.
- Un **celular con una app autenticadora** (Google Authenticator, Microsoft Authenticator u otra compatible con TOTP).

## 2. Clonar el repositorio

```powershell
git clone https://github.com/valentinamorana/insurmaster-daw.git
cd insurmaster-daw
```

Abrir `CotizadorSeguros.sln` con Visual Studio. Al compilar por primera vez restaura los paquetes NuGet solo; si no, clic derecho en la solución → "Restaurar paquetes NuGet".

## 3. La base de datos

### Opción A: base nueva para la demo (recomendada)

Un solo script crea la base `CotizadorSeguros` con el esquema completo, los `CHECK` y los datos de la semilla:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i database\InsurMaster_COMPLETO.sql
```

- Si ya existe una base `CotizadorSeguros`, **hace un backup, la borra y la recrea**. La ruta del backup se muestra al correrlo.
- **Al final muestra la contraseña de la master key, generada al azar.** Guardarla en un gestor de contraseñas: hace falta para restaurar esta base en otra instancia de SQL Server.
- Es para desarrollo y demo: se niega a correr sobre una base que tenga el usuario `insurmaster_app` (la de un servidor).

### Opción B: actualizar una base que ya existe

Hacer primero un backup. Después correr, en este orden, los scripts que falten. Todos son idempotentes: si alguno ya estaba aplicado, no cambia nada.

```powershell
$s = "(localdb)\MSSQLLocalDB"
sqlcmd -S $s -I -b -i database\008_check_tipo_endoso.sql
sqlcmd -S $s -I -b -i database\009_seguridad_intentos_chatbot.sql
sqlcmd -S $s -I -b -i database\010_incidencias_recuperacion.sql
# Con la app parada desde acá:
sqlcmd -S $s -I -b -i database\011_configuracion_dvh.sql
sqlcmd -S $s -I -b -i database\012_sesiones_activas.sql
sqlcmd -S $s -I -b -i database\013_doble_factor.sql
sqlcmd -S $s -I -b -i database\014_siniestros.sql
sqlcmd -S $s -I -b -i database\015_cuotas.sql
sqlcmd -S $s -I -b -i database\016_auditoria_cambios.sql
sqlcmd -S $s -I -b -i database\017_checks_poliza.sql
sqlcmd -S $s -I -b -i database\018_cambio_clave_obligatorio.sql
```

- Cada script controla que esté aplicado el anterior y, si falla, se detiene sin cambiar nada.
- Si uno se detiene porque una tabla "no existe pero tiene DVV", alguien la borró por fuera de la app: no seguir y revisar la verificación de integridad.
- Una base anterior al 005 necesita antes `005`, `006` y `007` (ver el README, sección 9).

## 4. Master key y certificado

**Con la opción A no hay nada que cargar:** la master key, el certificado `CertInsurMaster` y la clave `ClaveInsurMaster` (AES-256) quedan dentro de la base. La master key también queda protegida por la clave de servicio de la instancia, así que el motor la abre solo.

**Solo si se restaura un backup que viene de otra compu**, la instancia nueva no puede abrir la master key sola y los datos cifrados no se leen. Después del `RESTORE`, en SSMS:

```sql
USE CotizadorSeguros;
OPEN MASTER KEY DECRYPTION BY PASSWORD = '<la contraseña de la master key de esa base>';
ALTER MASTER KEY ADD ENCRYPTION BY SERVICE MASTER KEY;
CLOSE MASTER KEY;
```

La contraseña es la que mostró el script al crear esa base. El certificado no se carga aparte: viaja dentro del backup.

## 5. Variables de entorno

Ninguna es obligatoria para la demo en la propia compu. Se definen con `setx NOMBRE "valor"` y después hay que **reabrir Visual Studio**. Acá van solo los nombres: los valores no se escriben en ningún archivo del repositorio.

| Variable | Para qué | Si no se define |
|---|---|---|
| `INSURMASTER_DB` | Cadena de conexión a otra base u otro servidor | Usa la base `CotizadorSeguros` de LocalDB con seguridad integrada |
| `INSURMASTER_CORREO_MODO` | `Smtp` para mandar correos de verdad, `Carpeta` para guardarlos como archivo | En Debug, `Carpeta`: los correos quedan como `.eml` en `CotizadorSeguros.GUI\App_Data\Correos` |
| `INSURMASTER_CORREO_CARPETA` | Otra carpeta para los `.eml` | `App_Data\Correos` |
| `INSURMASTER_SMTP_HOST`, `INSURMASTER_SMTP_PUERTO`, `INSURMASTER_SMTP_USUARIO`, `INSURMASTER_SMTP_CLAVE`, `INSURMASTER_SMTP_SSL` | Servidor de correo, solo con el modo `Smtp` | Puerto 587 y SSL activado; sin servidor el envío falla con un mensaje claro |
| `INSURMASTER_CORREO_REMITENTE` | Dirección que aparece como remitente | `no-responder@insurmaster.local` |
| `INSURMASTER_CLAVE_INICIAL` | Solo en Release: contraseña inicial de `webmaster` y `admin` en una base vacía | En Release no se crea ningún usuario. En Debug no se usa: se crean los cinco usuarios de demo |
| `INSURMASTER_2FA_CLAVE_EMERGENCIA` | Dar de alta el doble factor del webmaster desde otra máquina (20 caracteres o más). Borrarla después de usarla | El alta del webmaster solo se acepta desde la propia compu |
| `INSURMASTER_RENAPER_URL` | URL de otro servicio de identidad | El padrón simulado local |
| `INSURMASTER_AES_LEGADO` | Leer clientes con el cifrado viejo de C# (bases muy anteriores) | No hace falta en una base nueva |

Para la demo alcanza con no definir ninguna. Para mostrar un correo real, definir el modo `Smtp`, las cinco `INSURMASTER_SMTP_*` y el remitente.

## 6. Levantar la app

1. En Visual Studio, configuración **Debug** (en Release no se cargan los datos de demo históricos).
2. Proyecto de inicio: `CotizadorSeguros.GUI`. Ejecutar con IIS Express (F5 o Ctrl+F5). Abre `http://localhost:54680/`.
3. El primer arranque tarda más: completa la semilla, carga los 22 clientes de demo con varios meses de historia, el siniestro rechazado de María y la póliza en mora, y verifica la integridad.
4. **Cambio de contraseña en el primer ingreso.** Los usuarios que crea `InsurMaster_COMPLETO.sql` o la semilla de la app tienen que cambiar su contraseña la primera vez que entran (después del doble factor, si lo tienen). En Debug aparece además el botón **Saltear (solo demo)**: deja la contraseña como está y no lo vuelve a pedir. Una base actualizada con el 018 (opción B) no se lo pide a los usuarios que ya tenía.

## 7. Dar de alta el doble factor

El doble factor es obligatorio para `webmaster` y `admin`.

1. Entrar con `webmaster` **desde la propia compu** (`http://localhost:54680/`, no por el túnel). Después de la contraseña aparece un QR.
2. Escanearlo con la app autenticadora del celular y escribir el código de 6 dígitos.
3. La pantalla muestra **8 códigos de recuperación, una sola vez**. Guardarlos: sirven si se pierde el celular.
4. Repetir con `admin`. El de `admin` también se puede hacer por el túnel.

Si se pierde el celular, el webmaster reinicia el doble factor de otro usuario desde Seguridad de usuarios. El suyo propio se recupera con un código de recuperación.

## 8. Túnel de Cloudflare (para mostrar desde otra máquina)

IIS Express solo atiende `localhost`, así que el túnel tiene que presentarse con ese nombre de host:

```powershell
cloudflared tunnel --url http://localhost:54680 --http-host-header localhost:54680
```

- Muestra una dirección `https://….trycloudflare.com`: es la que se abre en el proyector o el celular. Cambia cada vez que se corre. Si el equipo tiene un túnel con nombre propio, usar ese (`cloudflared tunnel run <nombre>`).
- El servicio RENAPER simulado (`RenaperService.asmx`) no se puede abrir por el túnel: da 403. La app lo usa igual, porque lo consulta desde la propia compu. Para mostrar el WSDL, abrirlo en `http://localhost:54680/RenaperService.asmx`.
- Para que los links de los correos (recuperar contraseña, alertas) apunten al túnel, poner esa dirección en `UrlPublica` del `Web.config` de la compu de la demo, **sin commitearla**.
- La app toma la IP real del visitante del encabezado `CF-Connecting-IP`, solo cuando el pedido llega desde la propia compu (el túnel). El bloqueo por IP afecta al visitante, no a todos.
- Dejar la ventana de `cloudflared` abierta durante toda la demo.

## 9. Backup inicial

Con todo listo y antes de tocar nada para la demo:

1. Entrar con `webmaster`.
2. Seguridad → **Backup** → **Ejecutar backup**. Queda un archivo `manual_…bak` que nunca se pisa.
3. Anotar la fecha y la hora: es el punto al que se vuelve después de la demo de alteración.

## 10. Checklist antes de presentar

1. [ ] La app arranca en **Debug** y el tablero muestra los datos de demo (26 clientes).
2. [ ] `webmaster` y `admin` entran con contraseña y código del celular; los códigos de recuperación están guardados.
3. [ ] La verificación de integridad está en cero: nadie es llevado a Mantenimiento y el tablero del webmaster no muestra diferencias.
4. [ ] Hay un **backup manual** hecho después del primer arranque.
5. [ ] El túnel responde desde el celular, con datos móviles y no con el wifi de la compu.
6. [ ] Se ve la póliza en mora de **Nicolás Paredes** (Suspendida, dos cuotas vencidas) en **Cuotas** (Cuotas vencidas).
7. [ ] Se ve el siniestro **Rechazado** de **María Gonzalez** en Siniestros.
8. [ ] SSMS está abierto, conectado a `(localdb)\MSSQLLocalDB`, con el `UPDATE` de la demo de alteración listo (ver `docs/estado-final.md`, sección 4).
9. [ ] El correo funciona: Configuración → **Enviar correo de prueba** (o, en modo `Carpeta`, aparece el `.eml`).
10. [ ] El cambio de idioma (español e inglés) y el modo oscuro andan, y el asistente de ayuda responde.
