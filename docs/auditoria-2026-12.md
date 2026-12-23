# Auditoría de InsurMaster — diciembre de 2026

Revisión hecha el 23/12/2026 sobre el commit `45e2dcc`. **Es solo un relevamiento: no se corrigió nada.**
Las rutas son relativas a la raíz del repositorio (`BO/` = `CotizadorSeguros.BO/`, y lo mismo con `DAL/`, `GUI/` y `Tests/`).
Este archivo no copia ningún secreto: dice qué es y dónde está.

## 1. Resumen

| Severidad | Cantidad | Hallazgos |
|---|---|---|
| Crítica | 0 | — |
| Alta | 3 | A-01, A-02, A-03 |
| Media | 8 | A-04 a A-11 |
| Baja | 11 | A-12 a A-22 |
| Mejora | 7 | A-23 a A-29 |

A-01 y A-02 pasan a ser **críticos** si esas contraseñas siguen vigentes en el servidor. Eso no se puede saber desde el repositorio.

## 2. Hallazgos

| ID | Área | Severidad | Dónde | Qué pasa | Por qué importa | Corrección propuesta |
|---|---|---|---|---|---|---|
| A-01 | Seguridad | Alta | `BO/DatosSemilla.cs:192-196`, `GUI/Global.asax.cs:21` | Las contraseñas de los cinco usuarios iniciales, incluidos `webmaster` y `admin`, están en el código. La semilla corre también en Release si la base está vacía y nada obliga a cambiarlas. | El repositorio es público. El doble factor cubre a `webmaster` y `admin`, pero no a `supervisor` ni a los operadores. | Cambiar ya las del servidor. En el código: generar contraseñas al azar o leerlas de una variable de entorno en Release, y pedir el cambio en el primer ingreso. Cambia el comportamiento. |
| A-02 | Secretos | Alta | Historial de git, ver la sección 6 | La contraseña de `sa`, con la dirección del servidor, quedó en commits ya publicados. También una clave AES anterior y una contraseña anterior de la master key. | Cualquiera puede leerlas aunque la versión actual no las tenga. | Confirmar que se cambiaron. Si no, cambiarlas y cerrar el puerto de SQL Server hacia afuera. |
| A-03 | Documentación | Alta | `README.md:413-425` | Los pasos de publicación en producción llegan hasta el script 011: faltan 012, 013, 014, 015 y 016. | Publicar siguiendo esa lista deja tablas faltantes y el sistema entra en mantenimiento. El 014 además exige parar la app. | Completar la lista con el orden, la parada de la app y el backup nuevo. |
| A-04 | Control de acceso | Media | `BO/BO_Producto.cs`, `BO_TipoCobertura.cs`, `BO_FactorRiesgo.cs`, `BO_Descuento.cs`, `BO_Idioma.cs`, `BO_Patente.cs`, `BO_Vehiculo.cs:42,70,137`, `BO_Cliente.cs` (`Alta`, `Modificar`, `Baja`), `BO_Cotizacion.cs:50,249`, `BO_Bitacora.cs:107,115` | Estas operaciones no exigen la patente en la BO: dependen solo de la página. El caso más sensible es `BO_Patente`, que edita permisos. | Hoy las páginas las protegen y no encontré forma de saltearlas. Falta la segunda barrera que el proyecto pide: una página o un endpoint nuevo sin control las dejaría abiertas. | `BO_Usuario.ExigirPatente` al comienzo de cada una, con pruebas. La semilla y los datos de demo necesitan un camino interno. |
| A-05 | Integridad | Media | `GUI/Global.asax.cs:112-116`, `BO/Ajax/EndpointAjax.cs` | El bloqueo por integridad comprometida se aplica solo a los `.aspx`. `Chatbot.ashx`, `Renaper.ashx` y `VehiculosCliente.ashx` siguen respondiendo. | Con la base alterada se siguen entregando datos, y las patentes que los protegen pueden ser lo alterado. | Rechazar con 503 en `EndpointAjax.Procesar` si `VerificadorIntegridad.Comprometido`. |
| A-06 | Dependencias | Media | `BO/packages.config`, `BO/CotizadorSeguros.BO.csproj:96` | `System.Security.Cryptography.Pkcs` 8.0.1 tiene dos avisos de denegación de servicio: CVE-2026-84008 (alta, 7.5) y CVE-2026-70162 (moderada, 5.9). | Los dos necesitan procesar firmas o mensajes CMS ajenos. El código no lo hace (llega por PDFsharp), así que no es explotable hoy. | Actualizar a 8.0.2 o posterior de la rama 8, con su `bindingRedirect`. |
| A-07 | Base de datos | Media | `database/007_usuario_app_y_claves.sql:49-54`, `database/CotizadorSeguros_MASTER.sql:997` | `insurmaster_app` es `db_owner` de la base y `dbcreator` del servidor. | Una falla en la app daría control total de la base y permitiría borrar o restaurar otras. El script lo explica, pero `README.md:188` lo llama "permisos mínimos". | Permisos de lectura y escritura para el uso diario y otra cuenta para migraciones y restore. Es un cambio de despliegue. |
| A-08 | Base de datos | Media | `database/CotizadorSeguros_DDL.sql`, tablas `Poliza` y `Cotizacion` | No hay `CHECK` para `Estado`, `FormaPago`, `EstadoPago`, primas negativas ni `FechaFin` anterior a `FechaInicio`. `Siniestro` y `Cuota` sí los tienen. | Un valor imposible cargado por SQL queda guardado; el DVH lo detecta después, pero la base no lo impide. | Script 017 idempotente con los `CHECK`, y los mismos en DDL, MASTER y COMPLETO. |
| A-09 | Rendimiento | Media | `GUI/Clientes.aspx.cs:62`, `GUI/Default.aspx.cs:169`, `GUI/Cotizar.aspx.cs:99`, `BO/BO_Cotizacion.cs:33` | Se leen y descifran todos los clientes para mostrar una página, contar, llenar un combo o poner el nombre en cada cotización. La grilla pagina en memoria. | El costo crece con la cantidad de clientes y se paga en cada postback. No medí tiempos. | Empezar por el conteo del tablero con `COUNT(*)`; después, paginar en SQL como ya hace `DAL_Bitacora`. |
| A-10 | Pruebas | Media | `BO/BO_Backup.cs`, `BO_Patente.cs`, `BO_Descuento.cs`, `BO_Idioma.cs`, `BO_Restore.cs` | Cobertura de 0 % en `BO_Backup`, `BO_Patente` y `BO_Descuento`; 11 % en `BO_Idioma` y `BO_Restore`. Productos, coberturas y factores están entre 4 % y 9 %. | `BO_Patente` administra los permisos: un error ahí no lo detecta ninguna prueba. | Pruebas de integración, empezando por `BO_Patente` (ciclos, familias de sistema, regla de WEBMASTER) y `BO_Backup`. |
| A-11 | Base de datos | Media | `Tests/Integracion/BaseDePrueba.cs:63` | Las pruebas arman la base solo con el DDL. Nada en el repositorio comprueba que DDL, MASTER, COMPLETO y los scripts den el mismo esquema. | Hoy coinciden (sección 3), pero una diferencia futura pasaría inadvertida. | Incorporar como prueba la comparación que se hizo para esta auditoría. |
| A-12 | Criptografía | Baja | `BO/Hashing.cs:21` | PBKDF2-HMAC-SHA256 con 100.000 iteraciones. OWASP recomienda 600.000. | Si se filtran los hashes, probar contraseñas cuesta seis veces menos que lo recomendado. | Subir a 600.000. El código ya detecta los hashes con menos iteraciones. El login tardará algo más. |
| A-13 | Sesión | Baja | `GUI/Web.config` (`sessionState`, comentario de las cookies) | La cookie `ASP.NET_SessionId` sale sin `Secure`. Está documentado. | Sola no alcanza para entrar: `IM_Auth`, que sí es `Secure` con https, también se exige. | `requireSSL` en `Web.Release.config`, si el sitio publicado usa solo https. |
| A-14 | Sesión | Baja | `GUI/SesionSeguridad.cs:137` | El token de sesión se compara con `string.Equals`. | El riesgo práctico es muy bajo: es aleatorio y cambia en cada login. El resto del código usa comparación en tiempo constante. | Usar la misma comparación. |
| A-15 | CSRF | Baja | `GUI/PaginaTraducible.cs` (`OnInit`) | `ViewStateUserKey` se asigna solo con sesión: login y recuperación de clave no lo tienen. | Otro sitio podría hacer que alguien inicie sesión con una cuenta ajena. `SameSite=Lax` no lo evita. | Token propio en esos formularios, sin depender del `SessionID`. |
| A-16 | Servicios | Baja | `GUI/RenaperService.asmx.cs` | El servicio responde sin sesión ni límite de pedidos. | Los datos son simulados. Si se conectara a un padrón real, sería una fuga. | Aceptar solo pedidos locales, o documentarlo como simulador. |
| A-17 | Base de datos | Baja | `database/CotizadorSeguros_DDL.sql` | 12 claves foráneas sin índice: `FamiliaHijo.HijoId`, `UsuarioComponente.ComponenteId`, `Cotizacion.ProductoId` y `TipoCoberturaId`, `CotizacionVehiculo.VehiculoId`, `CotizacionDescuento.DescuentoId`, `Poliza.ProductoId` y `TipoCoberturaId`, `PolizaVehiculo.VehiculoId`, `PolizaVersion.EndosoId` y `TipoCoberturaId`, `Siniestro.VehiculoId`. Otras 30 apuntan a `Usuario` y son de auditoría. | Los controles de baja (producto o vehículo con póliza en curso) recorren la tabla. | Índices solo en las que usan esos controles, sobre todo `PolizaVehiculo.VehiculoId` y `Poliza.ProductoId`. |
| A-18 | Base de datos | Baja | `database/008_check_tipo_endoso.sql` | El `CHECK` de `TipoEndoso` no está en el DDL ni en el MASTER: hay que correr el 008 aparte. El COMPLETO sí lo trae. | Es fácil olvidarlo. Las pruebas arman la base sin él; una prueba aparte corre el script. | Incluirlo en los dos scripts. El 008 es idempotente. |
| A-19 | Datos | Baja | `Entity/Poliza.cs:27`, `DAL/DAL_Poliza.cs:97` | No encontré código que pase `Poliza.EstadoPago` a otro valor que `PENDIENTE`, aunque se paguen todas las cuotas (M-04). | El dato guardado contradice a `Cuota`. No se muestra en pantalla. | Actualizarlo al pagar o quitarlo. Entra en el DVH de la póliza: hay que decidirlo. |
| A-20 | Código muerto | Baja | `BO/BO_Backup.cs:99`, `BO/CatalogoVehiculos.cs:55`, `DAL/DAL_Usuario.cs:223` | `HacerBackupAlIniciarSesion`, `ModelosDe` y `Existe` no se usan. `PermitirMensaje`, `ContarAbiertas` y `CamposDe` solo los usan las pruebas. | Confunde al leer. | Quitar los tres primeros. |
| A-21 | Dependencias | Baja | `BO/CotizadorSeguros.BO.csproj:34`, `DAL/CotizadorSeguros.DAL.csproj:34` | `BCrypt.Net-Next` no se usa en ningún archivo y `Newtonsoft.Json` no se usa en la DAL. | Paquetes para mantener sin motivo. | Quitar las dos referencias. |
| A-22 | Documentación | Baja | `README.md:188, 367, 463` y sección 9 | Faltan 7 parámetros de `Configuracion` con su valor por defecto (`SESION_MINUTOS`, `LOGIN_INTENTOS_BLOQUEO`, `RECUPERACION_MINUTOS` y los cuatro `SEGURIDAD_IP_*`). La estructura dice "migraciones 005–008". El ejemplo de conexión usa `TrustServerCertificate=True` sin avisar que no valida el certificado. | Quien instala no tiene la referencia completa. | Tabla única de parámetros y variables, y corregir esos textos. |
| A-23 | Seguridad web | Mejora | `GUI/Web.config` (CSP), `GUI/FactoresRiesgo.aspx:175,182` | La CSP no restringe `script-src` (documentado). Leaflet se carga desde unpkg, con `integrity`. | Con `script-src` habría otra barrera contra XSS. | Alojar Leaflet en el sitio y evaluar una CSP en modo informe. WebForms necesita scripts en línea. |
| A-24 | Calidad | Mejora | 28 archivos `GUI/*.aspx.cs`, por ejemplo `Bitacora.aspx.cs:59` | El método `Mensaje` está copiado en 28 páginas. | Un arreglo hay que repetirlo 28 veces. | Pasarlo a la clase base. |
| A-25 | Calidad | Mejora | `BO/` y `GUI/` | Los códigos de patente se repiten como texto: `ENDOSAR_POLIZA` 16 veces, `WEBMASTER` 15, `EMITIR_POLIZA` 10. | Un error de tipeo no lo detecta el compilador. | Una clase de constantes. |
| A-26 | Diseño | Mejora | `BackupRestore`, `ErrorPage`, `FactoresRiesgo`, `Familias`, `Mantenimiento`, `NoEncontrado`, `Polizas`, `Usuarios` (`.aspx`) | 14 atributos `style`. Dos llevan un color calculado del mapa; los otros son fijos. | Se apartan de la regla de usar `Site.css`. | Pasar los fijos a clases. |
| A-27 | Documentación | Mejora | `BO/` | Ningún tipo público de la BO (97) tiene comentario XML. Muchos tienen comentarios comunes. | Visual Studio no muestra ayuda al usarlos. | `/// <summary>` en las clases públicas. |
| A-28 | Dependencias | Mejora | `packages.config`, `GUI/Scripts` | Versiones atrasadas sin avisos conocidos (sección 5). No hay analizadores de código. | Mantenimiento. | Actualizar las menores y sumar `Microsoft.CodeAnalysis.NetAnalyzers`. |
| A-29 | Base de datos | Mejora | `database/CotizadorSeguros_DDL.sql`, tabla `Poliza` | `ClienteId` y `ProductoId` repiten los de `Cotizacion`. La cobertura también, pero esa cambia con los endosos. | Es una desnormalización razonable, pero no encontré el motivo escrito. | Un comentario en el DDL. |

## 3. Verificado y correcto

| Tema | Evidencia |
|---|---|
| Inyección SQL | Las concatenaciones de la DAL son nombres de tabla y columna o filtros internos; los valores van con `SqlParameter`. Backup y restore, que no aceptan la ruta como parámetro, usan `QUOTENAME` y duplican las comillas (`DAL_Backup.cs:36`, `DAL_Restore.cs:31`). |
| XSS | Los mensajes pasan por `HtmlEncode`. Los `innerHTML` con datos escapan el texto (`FactoresRiesgo.aspx`, `Familias.aspx`) y el JSON embebido usa `EscapeHtml` (`MapaZonas.cs:56`, `CatalogoVehiculos.cs:73`). |
| CSRF en los endpoints | Los tres `.ashx` exigen POST, `X-Requested-With` y mismo origen, además de sesión, patente y límite por minuto (`EndpointAjax.cs`). |
| Sesión | Token propio con generador criptográfico, nuevo en cada login; cookies `HttpOnly` y `SameSite=Lax`; sesión registrada en la base y controlada en cada pedido; salida por postback. |
| Encabezados | nosniff, X-Frame-Options, `frame-ancestors`, HSTS, Referrer-Policy y Permissions-Policy, sin versión de ASP.NET ni X-Powered-By. Leído en `Web.config`, no medido en el sitio publicado. |
| Errores | El detalle va al trace y a la bitácora; la pantalla muestra textos genéricos (`Global.asax.cs`, `MensajeError`). |
| Importación XML | DTD prohibido y sin resolver externos (`BO_Cliente.cs:271`). |
| Contraseñas | Sal por usuario, comparación en tiempo constante y verificación de relleno para no revelar qué usuarios existen (`Hashing.cs`). |
| Capas | La GUI no usa la DAL ni `SqlConnection`/`SqlCommand`; Entity no depende de otros proyectos. |
| Compilación | Recompilación completa sin advertencias (nivel 4). |
| `catch` vacíos | 14 en una línea. Casi todos explican el motivo; los de integridad y snapshot atrapan un error puntual. |
| Esquema de la base | DDL+008, MASTER+008, COMPLETO y una base anterior al 009 con los scripts 008 a 016 dan el mismo resultado: 642 elementos (columnas, valores por defecto, `CHECK`, claves, índices, vistas y funciones), 0 diferencias. En una instancia temporal, ya borrada. La base anterior estaba vacía y se le cargaron a mano tres dígitos verificadores iniciales. |
| Integridad | 36 tablas, 35 protegidas; la restante es la propia `DigitoVerificador`. Coincide con el README. |
| Pruebas | 392 de 392 pasan, repartidas en 15 procesos separados. Cada escenario vuelve la base a su estado inicial y no quedaron carpetas temporales. |
| Accesibilidad | Hay pruebas de etiquetas, botones de solo ícono y contraste 4,5:1 en modo claro y oscuro. Idioma en `<html>`, enlace para saltar al contenido y encabezados de tabla presentes. No encontré imágenes sin `alt`. |
| Diseño | Las reglas D-01 y D-02 y D-04 a D-07 tienen pruebas en `DisenoTests`. |
| `.gitignore` | Cubre bin, obj, .vs, `*.user`, `*.bak`, archivos de entorno y los correos de prueba. |

## 4. Control de acceso por página

"Solo página" significa que falta el control en la BO (A-04).

| Página o endpoint | Requisito en la página | Control en la BO |
|---|---|---|
| BackupRestore | WEBMASTER | Sí, webmaster verificado; la lista de backups no |
| Bitacora | VER_BITACORA | **Solo página** |
| CambiarClave, MisSesiones, ReportarProblema | Sesión | Sobre el propio usuario |
| ChatbotRespuestas | ABM_CHATBOT | Sí |
| Clientes | ABM_CLIENTE | Parcial: `Guardar` y la consulta de identidad sí; `Baja` y lecturas no |
| Coberturas | ABM_COBERTURA | **Solo página** |
| Configuracion | WEBMASTER | Sí |
| Cotizaciones, Cotizar | COTIZAR | **Solo página**, salvo la aprobación especial |
| CuotasVencidas | REGISTRAR_PAGO | Sí |
| Default | Sesión, y patente por panel | Según el dato |
| Descuentos | ABM_DESCUENTO | **Solo página** |
| FactoresRiesgo | ABM_FACTOR | **Solo página** |
| Familias | ABM_FAMILIA | **Solo página**; la regla de WEBMASTER sí está en la BO |
| HistorialCambios | WEBMASTER | Sí |
| Idiomas | ABM_IDIOMA | **Solo página** |
| Incidencias | GESTIONAR_INCIDENCIAS | Sí |
| Mantenimiento | Sesión; acciones solo webmaster | Sí |
| Patentes | ABM_PATENTE | **Solo página** |
| Polizas, PolizaDetalle | EMITIR_POLIZA o ENDOSAR_POLIZA | Sí al emitir y endosar; lecturas no |
| Productos | ABM_PRODUCTO | **Solo página** |
| Reportes | VER_REPORTES o GESTIONAR_INCIDENCIAS | Sí |
| SeguridadUsuarios | BLOQUEAR_USUARIO | Sí |
| Siniestros | Denunciar o resolver siniestros | Sí |
| Usuarios | ABM_USUARIO | Sí al escribir; lecturas no |
| Vehiculos | ABM_VEHICULO | **Solo página** |
| Login, DobleFactor, RecuperarClave, RestablecerClave, ErrorPage, NoEncontrado, Logout | Públicas; Logout solo redirige | No corresponde |
| Chatbot.ashx | Sesión | No corresponde: solo textos fijos |
| Renaper.ashx | ABM_CLIENTE | Sí |
| VehiculosCliente.ashx | COTIZAR | Sí |
| RenaperService.asmx | **Ninguno** (A-16) | No tiene |

**Acceso por id en la dirección.** `PolizaDetalle.aspx?id=` muestra cualquier póliza a quien tenga la patente. El sistema no asigna pólizas a usuarios, así que es el comportamiento esperado.

## 5. Dependencias

Consultadas el 23/12/2026 en NuGet, npm y OSV.

| Paquete | Versión | Última | Avisos |
|---|---|---|---|
| System.Security.Cryptography.Pkcs | 8.0.1 | 11.0.1 | **2 (A-06), corregidos en 8.0.2** |
| BCrypt.Net-Next | 4.0.3 | 4.2.1 | Ninguno; sin uso (A-21) |
| Newtonsoft.Json | 13.0.3 | 13.0.4 | Ninguno |
| PDFsharp | 6.2.4 | 6.5.1 | Ninguno |
| QRCoder | 1.10.0 | 1.10.0 | Ninguno |
| Microsoft.Extensions.Logging.Abstractions | 8.0.3 | 11.0.1 | Ninguno; atrasado en versión mayor |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 | 11.0.1 | Ninguno; atrasado en versión mayor |
| Microsoft.Bcl.AsyncInterfaces | 8.0.0 | 11.0.1 | Ninguno; atrasado en versión mayor |
| System.Runtime.CompilerServices.Unsafe | 4.5.3 | 6.1.2 | Ninguno; atrasado en versión mayor |
| System.Memory / Buffers / Numerics.Vectors / Tasks.Extensions | 4.5.5 / 4.5.1 / 4.5.0 / 4.5.4 | 4.6.3 / 4.6.1 / 4.6.1 / 4.6.3 | Ninguno |
| Microsoft.Web.Infrastructure | 2.0.0 | 2.0.1 | Ninguno |
| Web.Optimization / WebGrease / Antlr | 1.1.3 / 1.6.0 / 3.5.0.2 | Las mismas | Ninguno |
| Microsoft.NET.Test.Sdk, MSTest (pruebas) | 17.12.0, 3.6.4 | 18.13.0, 4.5.3 | Ninguno; atrasados en versión mayor |
| Bootstrap / Leaflet (archivos) | 5.3.3 / 1.9.4 | 5.3.9 / 1.9.4 | Ninguno en OSV |

## 6. Secretos en el historial de git

Se revisaron los 81 commits de todas las ramas locales y remotas con patrones de contraseñas, tokens conocidos y claves privadas. Es una búsqueda por patrones: no garantiza que no haya otra cosa. **No se reescribió el historial.**

| Qué es | Dónde entró | Dónde se quitó | ¿Sigue vigente? |
|---|---|---|---|
| Contraseña de `sa` con la dirección del servidor (`Web.config`, `DAL/App.config`, `BaseDAL.cs`) | `ab90868`, `0ab95b9` | `c54f732`, `5dc2ee6` | **No se puede saber desde acá.** La versión actual no la usa. |
| Clave AES del cifrado anterior (`DAL/CifradoAes.cs`) | `0ab95b9` | `5dc2ee6` | Solo sirve para datos o backups con el cifrado viejo. `README.md:361` dice que está en el historial. |
| Contraseña anterior de la master key (`006` y DDL) | `87b144a` | `5dc2ee6` | El 007 la cambia. Falta confirmar que se corrió en el servidor. |
| Contraseñas de los usuarios iniciales | `DatosSemilla.cs`; la de `admin`, también en `Login.aspx` de `ab90868` | **Siguen en el código** | Vigentes en toda base nueva (A-01). |

No se encontraron tokens de GitHub, AWS, Google ni Slack, claves privadas, ni archivos `.env`, `.bak` o `.pfx`.

## 7. Cobertura de pruebas

Medida con el recolector gratuito de Microsoft (`dotnet test --collect "Code Coverage;Format=cobertura"`), uniendo los 15 procesos.

| Proyecto | Líneas cubiertas |
|---|---|
| BO | 76,4 % (7.899 de 10.340) |
| DAL | 80,8 % (3.671 de 4.545) |
| Entity | 95,1 % (615 de 647) |
| GUI | 2,3 % (121 de 5.311): las páginas se revisan leyendo su texto, no ejecutándolas |

Sin ninguna línea cubierta en la BO, entre los archivos de 15 líneas o más: `BO_Backup`, `BO_Patente`, `BO_Descuento`, `BackupProgramado`, `CatalogoVehiculos`, `Duplicados`, `GeneradorPdfBitacora`, `GeneradorPdfPoliza` y `VehiculoBuilder`.

## 8. Lo que no se verificó

- El sitio publicado: encabezados reales, certificado, permisos de SQL Server y vigencia de las contraseñas.
- La accesibilidad en un navegador: recorrido con teclado y lector de pantalla.
- Tiempos de respuesta con muchos datos y tamaño real del ViewState.
- Cómo se comportan las pruebas cerca de la medianoche: 50 líneas usan la fecha actual.
- La tercera forma normal tabla por tabla: solo se revisaron las tablas principales.

## 9. Estado de las correcciones (23/12/2026)

Corregidos sobre el commit `c743c12`:

| ID | Qué se hizo |
|---|---|
| A-03 | `README.md`, "Producción": scripts 008 a 016 en orden, cuáles corren con la versión anterior funcionando y cuáles con la app parada, backup nuevo y alta del doble factor. |
| A-04 | `ExigirPatente` en la BO en Producto, TipoCobertura, FactorRiesgo, Descuento, Idioma (también traducciones), Patente (familias con `ABM_FAMILIA`, patentes con `ABM_PATENTE`), Vehiculo, Cliente (`Alta`, `Modificar`, `Baja`, `ImportarXml`), Cotizacion (`Cotizar`, `CambiarEstado`) y Bitacora (`Listar`, `ExportarPdfUltimosDias`). La semilla y los datos de demo usan `AltaSinControlDePermiso` y `CotizarSinControlDePermiso` (`internal`); los indicadores del tablero, `BO_Bitacora.ListarSinControlDePermiso`. Pruebas en `Tests/Integracion/PermisosBoTests.cs`. |
| A-05 | `EndpointAjax.Procesar` responde 503 con la integridad comprometida, antes de mirar la patente. `renaper.js` y `vehiculos-cliente.js` hacen el postback, que lleva a Mantenimiento. Texto `AJAX_ERR_MANTENIMIENTO`. Prueba en `AjaxTests`. |
| A-06 | `System.Security.Cryptography.Pkcs` 8.0.2 (ensamblado 8.0.0.2), con los `bindingRedirect` de `BO/app.config` y `GUI/Web.config`. |
| A-14 | El token de sesión se compara con `Hashing.IgualesEnTiempoConstante`, ahora pública. |
| A-18 | El `CHECK` de `TipoEndoso` está en el DDL y el MASTER. El 008 queda para las bases existentes. |
| A-20 | Quitados `HacerBackupAlIniciarSesion`, `CatalogoVehiculos.ModelosDe` y `DAL_Usuario.Existe`. |
| A-21 | Quitadas las referencias a `BCrypt.Net-Next` (BO) y `Newtonsoft.Json` (DAL). |
| A-22 | `README.md`: tabla de variables de entorno y de parámetros de `Configuracion` con valor por defecto y rango; "permisos mínimos" corregido; aviso de `TrustServerCertificate`; estructura con las migraciones 005–016. |

Pendientes, porque necesitan una decisión o algo fuera del repositorio:

| ID | Por qué no se corrigió |
|---|---|
| A-01, A-02 | Cambiar las contraseñas del servidor y decidir cómo se crean las iniciales (al azar, por variable de entorno, cambio obligatorio en el primer ingreso). |
| A-07 | Cambio de despliegue: otra cuenta para migraciones y restore. |
| A-08, A-19 | Los `CHECK` de `Poliza` necesitan saber qué valores admite `EstadoPago`, y eso depende de si se actualiza al pagar o se quita (A-19). Van en un script 017. |
| A-12 | 600.000 iteraciones tardan unos 1,9 s por hash en el equipo de desarrollo (100.000, unos 0,3 s). Los 8 códigos de recuperación del doble factor usan el mismo hash: el alta y el uso de un código pasarían a unos 15 s. Conviene decidir antes si esos códigos, que son aleatorios, siguen con PBKDF2. |
| A-13, A-15, A-16 | Dependen de cómo se publica el sitio (solo https, servicio RENAPER real o simulado). |
| A-09, A-10, A-11, A-17, A-23 a A-29 | Mejoras más grandes, sin urgencia. |
