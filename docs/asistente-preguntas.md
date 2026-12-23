# Asistente de ayuda: preguntas programadas

El asistente es la ventana **Ayuda** que se ve en todas las pantallas después de iniciar sesión. No usa servicios externos ni muestra datos de clientes o pólizas: contesta con textos fijos, en español o en inglés.

**Cómo elige la respuesta**

- Busca por **palabras clave**, sin distinguir mayúsculas, tildes ni signos, y descarta palabras sin valor ("como", "para", "the").
- Compara por **raíz de 5 letras**: "cotizo", "cotizar" y "cotización" valen lo mismo.
- Gana la respuesta con más palabras clave encontradas. En un empate, la más antigua.
- Si preguntan **qué es** o **qué significa** algo ("what is", "what does it mean"), suma la palabra clave `definicion`, que tienen las preguntas de conceptos. Así "¿qué es un endoso?" lo explica y "¿cómo hago un endoso?" da los pasos.
- **Filtra por rol:** si la respuesta exige una patente que el usuario no tiene, solo dice que la función no está disponible para su rol.
- Si no entiende, ofrece **3 preguntas** que ese usuario puede hacer.

**Cómo se cambian.** Quien tiene la patente `ABM_CHATBOT` (de fábrica, el Administrador) las edita en `ChatbotRespuestas.aspx` (menú Seguridad → Asistente de ayuda): palabras clave, patente, textos y si está activa. Esta tabla muestra las de fábrica (`BO/DatosSemilla.cs` y `BO/TraduccionesSemilla.cs`). Al iniciar, la aplicación agrega a la base las que falten, sin tocar las que ya están.

La columna **Roles** es la de las familias de fábrica. Una prueba (`ChatbotPreguntasTests`) falla si esta página y la semilla no coinciden.

## Cuántas ve cada rol

| Rol | Preguntas |
|-----|----------:|
| Operador | 44 |
| Supervisor | 51 |
| Administrador | 60 |
| Webmaster | 40 |
| **Total programadas** | **69** |

## Clientes y vehículos

| Código | Pregunta (español) | Pregunta (inglés) | Palabras clave | Patente | Roles |
|--------|--------------------|-------------------|----------------|---------|-------|
| `CLIENTE_ALTA` | ¿Cómo doy de alta un cliente? | How do I add a customer? | cliente, clientes, customer, customers | `ABM_CLIENTE` | Operador, Supervisor, Administrador |
| `CLIENTE_VALIDADO` | ¿Por qué un cliente queda sin validar? | Why is a customer not validated? | validar, validado, validacion, renaper, padron, dni, cliente, validate, registry, customer | `ABM_CLIENTE` | Operador, Supervisor, Administrador |
| `VEHICULO` | ¿Cómo agrego un vehículo a un cliente? | How do I add a vehicle to a customer? | vehiculo, auto, moto, cliente, vehicle, car, customer | `ABM_VEHICULO` | Operador, Supervisor, Administrador |
| `XML` | ¿Cómo importo o exporto clientes? | How do I import or export customers? | xml, importar, importo, exportar, exporto, cliente, import, export, customer | `ABM_CLIENTE` | Operador, Supervisor, Administrador |
| `VEHICULO_BAJA` | ¿Cómo doy de baja un vehículo? | How do I remove a vehicle? | baja, eliminar, elimino, borrar, borro, vehiculo, auto, moto, delete, remove, vehicle, car | `ABM_VEHICULO` | Operador, Supervisor, Administrador |
| `RENAPER_NO_ENCUENTRA` | ¿Qué hago si el RENAPER no encuentra el DNI? | What do I do if RENAPER cannot find the ID number? | renaper, dni, encuentra, encontrado, aparece, figura, documento, padron, find, found, id, document, registry | `ABM_CLIENTE` | Operador, Supervisor, Administrador |

## Cotizaciones

| Código | Pregunta (español) | Pregunta (inglés) | Palabras clave | Patente | Roles |
|--------|--------------------|-------------------|----------------|---------|-------|
| `COTIZAR` | ¿Cómo hago una cotización? | How do I create a quote? | cotizar, cotizacion, presupuesto, prima, quote, premium | `COTIZAR` | Operador, Supervisor, Administrador |
| `ESTADOS_COTIZACION` | ¿Qué estados tiene una cotización? | What statuses can a quote have? | estado, estados, cotizacion, cotizaciones, activa, convertida, vencida, status, statuses, quote, quotes, converted, expired | todos | Todos |
| `COTIZACION_VALIDEZ` | ¿Cuánto tiempo vale una cotización? | How long is a quote valid? | tiempo, vale, validez, vence, vencen, dias, cotizacion, presupuesto, quote, valid, expire, days, long | todos | Todos |
| `VEHICULO_ASEGURADO` | ¿Por qué no puedo asegurar un vehículo que ya tiene póliza? | Why can't I insure a vehicle that already has a policy? | asegurar, asegurado, vehiculo, auto, poliza, otra, doble, insure, insured, already, vehicle, car, policy | todos | Todos |
| `EDAD_CLIENTE` | ¿Por qué no me deja cotizar por la edad del cliente? | Why can't I quote because of the customer's age? | edad, anos, cliente, joven, mayor, rango, cotizar, limite, age, old, young, customer, range, quote, limit | todos | Todos |
| `DESCUENTO_MAXIMO` | ¿Cuánto descuento se puede aplicar como máximo? | What is the maximum discount? | descuento, descuentos, maximo, tope, aplicar, acumular, discount, discounts, maximum, most, limit, apply | todos | Todos |
| `COTIZAR_SIN_VEHICULOS` | ¿Por qué no aparecen los vehículos del cliente al cotizar? | Why don't the customer's vehicles appear when quoting? | aparecen, aparece, vehiculos, autos, cotizar, cargados, elegir, falta, show, appear, vehicles, cars, quoting, missing | `COTIZAR` | Operador, Supervisor, Administrador |

## Pólizas y endosos

| Código | Pregunta (español) | Pregunta (inglés) | Palabras clave | Patente | Roles |
|--------|--------------------|-------------------|----------------|---------|-------|
| `EMITIR_POLIZA` | ¿Cómo emito una póliza? | How do I issue a policy? | emitir, emision, emito, poliza, issue, policy | `EMITIR_POLIZA` | Operador, Supervisor, Administrador |
| `ENDOSO` | ¿Cómo hago un endoso? | How do I make an endorsement? | endoso, endosar, cobertura, poliza, endorsement, endorse, coverage, policy | `ENDOSAR_POLIZA` | Supervisor, Administrador |
| `CANCELAR_POLIZA` | ¿Cómo cancelo una póliza? | How do I cancel a policy? | cancelar, cancelacion, anular, poliza, cancel, cancellation, policy | `ENDOSAR_POLIZA` | Supervisor, Administrador |
| `RENOVAR` | ¿Cómo renuevo una póliza? | How do I renew a policy? | renovar, renovacion, renuevo, poliza, renew, renewal, policy | `ENDOSAR_POLIZA` | Supervisor, Administrador |
| `SUSPENDER` | ¿Cómo suspendo o reactivo una póliza? | How do I suspend or reactivate a policy? | suspender, suspension, reactivar, poliza, suspend, reactivate, policy | `ENDOSAR_POLIZA` | Supervisor, Administrador |
| `PDF_POLIZA` | ¿Cómo descargo una póliza en PDF? | How do I download a policy as PDF? | pdf, descargar, imprimir, poliza, download, print, policy | `EMITIR_POLIZA` | Operador, Supervisor, Administrador |
| `ESTADOS_POLIZA` | ¿Qué estados tiene una póliza? | What statuses can a policy have? | estado, estados, poliza, polizas, vigente, suspendida, anulada, renovada, status, statuses, policy, policies, voided | todos | Todos |
| `FORMAS_PAGO` | ¿Qué formas de pago hay? | What payment options are there? | formas, forma, pago, paga, pagar, cuotas, contado, mensual, trimestral, semestral, payment, pay, methods, installments, monthly, quarterly | todos | Todos |
| `HISTORIAL_POLIZA` | ¿Cómo veo el historial de versiones de una póliza? | How do I see a policy's version history? | historial, historia, versiones, version, revision, revisiones, cambios, poliza, history, versions, changes, policy | `EMITIR_POLIZA` | Operador, Supervisor, Administrador |
| `DESHACER_ENDOSO` | ¿Cómo deshago el último endoso? | How do I undo the last endorsement? | deshacer, deshago, revertir, revierto, ultimo, endoso, equivoque, undo, revert, last, endorsement, mistake | `ENDOSAR_POLIZA` | Supervisor, Administrador |
| `FLOTA_VEHICULO` | ¿Cómo agrego o quito un vehículo de una póliza de flota? | How do I add or remove a vehicle from a fleet policy? | flota, sumar, sumo, quitar, quito, sacar, vehiculo, poliza, fleet, remove, vehicle, policy | `ENDOSAR_POLIZA` | Supervisor, Administrador |
| `SINIESTRO_DENUNCIAR` | ¿Cómo denuncio un siniestro? | How do I report a claim? | denunciar, denuncio, denuncia, siniestro, accidente, choque, choco, robo, robaron, granizo, cliente, auto, report, claim, accident, crash, theft, stolen, customer | `DENUNCIAR_SINIESTRO` | Operador, Supervisor, Administrador |
| `SINIESTRO_ESTADOS` | ¿Qué estados tiene un siniestro? | What statuses can a claim have? | estado, estados, siniestro, siniestros, denunciado, evaluacion, aprobado, rechazado, pagado, status, statuses, claim, claims, assessment, approved, rejected, paid | `DENUNCIAR_SINIESTRO` | Operador, Supervisor, Administrador |
| `CUOTA_PAGAR` | ¿Cómo registro el pago de una cuota? | How do I record an installment payment? | registrar, registro, cargar, cobrar, cobro, pago, pagos, pagar, cliente, cuota, cuotas, vencida, medio, efectivo, transferencia, record, payment, collect, installment, installments, overdue | `REGISTRAR_PAGO` | Operador, Supervisor, Administrador |
| `CUOTA_MORA` | ¿Qué pasa si no se paga una cuota? | What happens if an installment is not paid? | pasa, paga, pagan, pagar, pagos, cuota, cuotas, cliente, poliza, mora, deuda, debe, adeuda, atraso, atrasado, atrasada, impaga, impagas, suspendio, sola, happens, paid, unpaid, late, debt, arrears, automatically | todos | Todos |

## Cuenta y seguridad

| Código | Pregunta (español) | Pregunta (inglés) | Palabras clave | Patente | Roles |
|--------|--------------------|-------------------|----------------|---------|-------|
| `SALUDO` | ¿Qué podés responder? | What can you answer? | hola, ayuda, asistente, responder, preguntar, hello, help, assistant, answer | todos | Todos |
| `CLAVE` | ¿Cómo cambio mi contraseña? | How do I change my password? | contrasena, clave, password | todos | Todos |
| `IDIOMA` | ¿Cómo cambio el idioma? | How do I change the language? | idioma, ingles, espanol, language, english, spanish | todos | Todos |
| `BLOQUEO` | Mi cuenta quedó bloqueada, ¿qué hago? | My account is locked, what do I do? | bloqueada, bloqueado, bloqueo, desbloquear, cuenta, locked, unlock, account | todos | Todos |
| `BUSCAR` | ¿Cómo busco o filtro en un listado? | How do I search or filter a list? | buscar, busco, filtrar, filtro, filtros, listado, lista, encontrar, limpiar, search, find, filter, list, clear | todos | Todos |
| `CLAVE_OLVIDADA` | Olvidé mi contraseña, ¿cómo la recupero? | I forgot my password, how do I recover it? | olvide, olvido, olvidada, olvidado, acuerdo, recuerdo, perdi, recuperar, recupero, restablecer, reset, contrasena, clave, password, forgot, forgotten, remember, recover, lost | todos | Todos |
| `CLAVE_REQUISITOS` | ¿Qué requisitos tiene que cumplir la contraseña? | What are the password requirements? | requisitos, requisito, cumplir, caracteres, largo, minimo, segura, contrasena, clave, requirements, rules, characters, length, strong, password | todos | Todos |
| `CLAVE_OBLIGATORIA` | ¿Por qué me pide cambiar la contraseña al entrar? | Why am I asked to change my password when I sign in? | pide, pidio, obliga, obligatorio, obligatoria, obligado, primer, primera, entrar, entro, ingresar, saltear, contrasena, clave, forced, mandatory, first, login, skip, asked, asks, password | todos | Todos |
| `MIS_SESIONES` | ¿Cómo veo y cierro mis sesiones? | How do I see and end my sessions? | mis, sesiones, sesion, abiertas, veo, demas, dispositivos, otra, computadora, sessions, my, open, see, devices, other, computer | todos | Todos |
| `SESION_CERRADA` | ¿Por qué se cerró mi sesión? | Why was my session closed? | sesion, cerro, cierra, cerrada, echo, saco, desconecto, expiro, solo, session, closed, ended, end, signed, logged, kicked, expired | todos | Todos |
| `MODO_OSCURO` | ¿Cómo activo el modo oscuro? | How do I turn on dark mode? | modo, oscuro, claro, tema, colores, noche, dark, light, mode, theme, night | todos | Todos |
| `REPORTAR_PROBLEMA` | ¿Cómo reporto un problema y veo cómo sigue? | How do I report a problem and follow it? | reportar, reporto, problema, error, falla, anda, funciona, sigue, seguimiento, report, problem, issue, bug, broken, works, follow | todos | Todos |
| `SISTEMA_NO_DISPONIBLE` | ¿Qué significa «sistema no disponible»? | What does “system not available” mean? | sistema, disponible, servicio, mantenimiento, caido, system, available, unavailable, service, maintenance, down | todos | Todos |
| `DOBLE_FACTOR` | ¿Cómo configuro el doble factor? | How do I set up two-step verification? | doble, factor, dos, pasos, verificacion, autenticacion, autenticador, qr, codigo, authenticator, two, step, verification, factor, authentication, code, set | todos | Todos |
| `DOBLE_FACTOR_PERDIDO` | Perdí el celular del doble factor, ¿qué hago? | I lost my two-step verification phone, what do I do? | perdi, perdido, robaron, celular, telefono, doble, factor, codigo, recuperacion, lost, stolen, phone, two, step, factor, verification | todos | Todos |

## Administración

| Código | Pregunta (español) | Pregunta (inglés) | Palabras clave | Patente | Roles |
|--------|--------------------|-------------------|----------------|---------|-------|
| `BITACORA` | ¿Dónde veo la bitácora? | Where do I see the audit log? | bitacora, auditoria, eventos, log, audit | `VER_BITACORA` | Administrador, Webmaster |
| `USUARIO_ALTA` | ¿Cómo creo un usuario? | How do I create a user? | usuario, usuarios, user, users | `ABM_USUARIO` | Administrador |
| `PERMISOS` | ¿Cómo asigno permisos? | How do I assign permissions? | permiso, patente, familia, rol, roles, asignar, asigno, permission, role, family, assign | `ABM_FAMILIA` | Administrador |
| `DESCUENTO` | ¿Cómo cargo un descuento? | How do I add a discount? | descuento, promocion, discount, promotion | `ABM_DESCUENTO` | Administrador |
| `ASISTENTE_EDITAR` | ¿Cómo edito una respuesta del asistente? | How do I edit an assistant answer? | editar, edito, modificar, cambiar, respuesta, respuestas, asistente, chatbot, edit, answer, assistant, modify | `ABM_CHATBOT` | Administrador |
| `PRODUCTO_ALTA` | ¿Cómo cargo un producto? | How do I add a product? | producto, cargar, cargo, crear, nuevo, alta, agregar, product, add, create, new | `ABM_PRODUCTO` | Administrador |
| `COBERTURA_ALTA` | ¿Cómo cargo una cobertura? | How do I add a coverage type? | cobertura, cargar, cargo, crear, nueva, nuevo, alta, agregar, coverage, add, create, new, type | `ABM_COBERTURA` | Administrador |
| `FACTOR_ALTA` | ¿Cómo cargo un factor de riesgo? | How do I add a risk factor? | factor, riesgo, cargar, cargo, crear, nuevo, alta, agregar, multiplicador, risk, add, create, new, multiplier | `ABM_FACTOR` | Administrador |
| `REPORTES` | ¿Cómo veo los reportes y los exporto a Excel o PDF? | How do I see the reports and export them to Excel or PDF? | reportes, informes, exportar, exporto, excel, csv, pdf, conversion, estadisticas, reports, export, statistics | `VER_REPORTES` | Supervisor, Administrador |
| `IDIOMA_ALTA` | ¿Cómo agrego un idioma o una traducción? | How do I add a language or a translation? | idioma, agregar, agrego, nuevo, traduccion, traducciones, traducir, traduzco, language, add, new, translation, translate | `ABM_IDIOMA` | Administrador |

## Webmaster

| Código | Pregunta (español) | Pregunta (inglés) | Palabras clave | Patente | Roles |
|--------|--------------------|-------------------|----------------|---------|-------|
| `BACKUP` | ¿Cómo hago un backup? | How do I make a backup? | backup, respaldo, copia, restaurar, restore | `WEBMASTER` | Webmaster |
| `USUARIO_BLOQUEAR` | ¿Cómo bloqueo o desbloqueo un usuario? | How do I lock or unlock a user? | bloquear, bloqueo, desbloquear, desbloqueo, usuario, usuarios, lock, unlock, block, user | `BLOQUEAR_USUARIO` | Webmaster |
| `INTENTOS_LOGIN` | ¿Dónde veo los intentos de login? | Where do I see the sign-in attempts? | intentos, intento, login, ingresos, fallidos, accesos, sign, attempts, failed, logins | `BLOQUEAR_USUARIO` | Webmaster |
| `IP_LEVANTAR` | ¿Cómo levanto el bloqueo de una IP? | How do I lift an IP block? | ip, ips, levantar, levanto, desbloquear, bloqueo, bloqueada, direccion, lift, block, blocked, address | `BLOQUEAR_USUARIO` | Webmaster |
| `INCIDENCIA_GESTIONAR` | ¿Cómo gestiono una incidencia? | How do I handle an incident? | incidencia, incidencias, gestionar, gestiono, asignar, resolver, incident, incidents, manage, handle, resolve | `GESTIONAR_INCIDENCIAS` | Webmaster |
| `BACKUP_RESTAURAR` | ¿Cómo restauro un backup y qué se pierde? | How do I restore a backup and what is lost? | restaurar, restauro, restauracion, recuperar, backup, copia, pierde, perder, restore, lose, lost, recover | `WEBMASTER` | Webmaster |
| `INTEGRIDAD` | ¿Qué hago si el sistema detecta un cambio en la integridad? | What do I do if the system detects an integrity change? | integridad, detecta, detecto, cambio, diferencia, diferencias, adulterado, digito, verificador, recalcular, integrity, detects, change, difference, tampered, check, digits, recalculate | `WEBMASTER` | Webmaster |
| `CONFIGURACION` | ¿Cómo cambio la configuración de seguridad? | How do I change the security settings? | configuracion, configurar, parametros, valores, minutos, umbral, seguridad, settings, configure, parameters, values, minutes, security | `WEBMASTER` | Webmaster |
| `CORREO_PRUEBA` | ¿Cómo envío un correo de prueba? | How do I send a test email? | enviar, envio, correo, correos, mail, mails, email, prueba, probar, smtp, send, test, server, servidor | `WEBMASTER` | Webmaster |

## Conceptos del seguro

| Código | Pregunta (español) | Pregunta (inglés) | Palabras clave | Patente | Roles |
|--------|--------------------|-------------------|----------------|---------|-------|
| `QUE_ES_POLIZA` | ¿Qué es una póliza? | What is a policy? | definicion, poliza, contrato, policy, contract | todos | Todos |
| `QUE_ES_PRIMA` | ¿Qué es la prima? | What is the premium? | definicion, prima, precio, costo, premium, price, cost | todos | Todos |
| `QUE_ES_ENDOSO` | ¿Qué es un endoso? | What is an endorsement? | definicion, endoso, endosos, modificacion, endorsement | todos | Todos |
| `COBERTURAS` | ¿Qué cubre cada cobertura? | What does each coverage include? | cubre, cubren, coberturas, basica, rc, terceros, completos, plata, oro, todo, riesgo, premium, cover, coverage, coverages, each, include, includes, incluye, basic, third, party, silver, gold, risks | todos | Todos |
| `FACTORES_PRECIO` | ¿Qué factores cambian el precio? | Which factors change the price? | factores, factor, cambian, cambia, depende, precio, depends, influye, caro, sube, factors, change, affect, price, expensive | todos | Todos |
| `PRODUCTOS` | ¿Qué productos hay? | What products are available? | productos, ofrecen, disponibles, tipos, seguros, products, available, offer, insurance | todos | Todos |
| `VIGENCIA` | ¿Qué es la vigencia y cuánto puede durar? | What is the term and how long can it last? | definicion, vigencia, dura, durar, duracion, plazo, meses, term, last, long, months, duration | todos | Todos |
