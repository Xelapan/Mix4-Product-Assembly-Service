# Research: Revisión del Ensamble POS por el área destino

## R1. Permiso de revisión

- **Decision**: roles del JWT de Mix4 Core (claim estándar `role`). La pantalla pasa a `INV_ensamblePos.vista` (acceso; lo valida el front, como hoy `OrdenPago`) y la revisión a `INV_ensamblePos.Validar`. El servicio exige `INV_ensamblePos.Validar` en «Por revisar», en su detalle y en validar y rechazar; sin él responde 403. El nombre se lee de configuración (`EnsamblePos:RolRevision`, por defecto `INV_ensamblePos.Validar`).
- **Rationale**: los roles ya viajan en el token y el front ya los usa; no requiere tablas ni llamadas nuevas.
- **Alternatives**: tabla propia de permisos (duplica la administración de Mix4 Core); revisar solo por bodega asignada, sin rol (la clarificación pide ambos).
- **Pendiente operativo**: crear los dos roles en Mix4 Core y asignarlos.

## R2. Destinos que revisa cada usuario

- **Decision (ajustada al implementar)**: los destinos asignados salen de `Gen_BusquedaBodegas` con `@TipoBusqueda = 4`, que ya devuelve las bodegas asignadas al usuario de los tipos 4, 5, 9, 13 y 15 (p. ej. GESTION TALENTO HUMANO, tipo 13), en `AutorizacionCafeteria.ObtenerDestinosAsignadosAsync`. No se filtra además con `Destinos:TiposEntidad`: el destino se valida al validar (422 con el motivo).
- **Rationale**: reutiliza la asignación existente (clarificación Q2: A).
- **Riesgo conocido**: el SP devuelve todas las bodegas de la empresa cuando el usuario no tiene ninguna asignada (comentario en `AutorizacionCafeteria`). Para la revisión se exige además el rol de R1, así que ese caso solo afecta a usuarios con el rol y sin asignaciones; se documenta para que se asignen bodegas a todo revisor. Ver R12: se corrige en el sistema de bodegas y usuarios, no en este servicio.

## R3. Visibilidad de un ensamble para el revisor

- **Decision**: el revisor **no** entra por el listado ni por el detalle normales, que siguen filtrando por bodega de origen. Tiene su propia tabla, «Por revisar» (`GET /pos/revision`): casi los mismos campos del listado, sin filtro de fechas, solo con los ensambles **En revisión** cuyo destino tiene asignado. Desde ahí abre `GET /pos/revision/{id}` (detalle + vista previa, solo lectura) y valida o rechaza. Cuando el ensamble sale de En revisión deja de ser visible para él.
- **Rationale**: es lo pedido (otra tabla, solo lo pendiente de su destino) y acota el acceso fuera de la bodega de origen a un solo camino, de solo lectura y solo en revisión.

## R4. Reutilizar la aplicación sin duplicarla

- **Decision**: la lógica del handler actual de Aplicar (revalidar responsable, validar destino, nombre del motivo, cálculo con existencias bloqueadas, `PlanAplicacion`, 5 movimientos, `Pro_Ensamble`, token de concurrencia) pasa a un servicio `AplicadorEnsamble` en `Features/EnsambleCafeteria/Comun/`. Recibe el agregado cargado y el `Guid` del usuario de los movimientos, y no lee `IUsuarioActual`. Lo usan el slice `ValidarEnsamblePos` (usuario = revisor) y el slice `AutoAplicarEnsamblesPos` (usuario = sistema). El slice `AplicarEnsamblePos` y su endpoint se retiran.
- **Rationale**: FR-003 (la cafetería ya no aplica) y una sola fuente de verdad para los 5 movimientos. La auto-aplicación no tiene contexto HTTP, por eso el usuario es un parámetro.
- **Alternatives**: mantener `POST /aplicar` solo para revisores (nombre confuso y validaciones distintas); duplicar el handler (descartado).

## R5. Auto-aplicación

- **Decision**: un `BackgroundService` (`AutoAplicacionWorker`, en el slice `AutoAplicarEnsamblesPos`) revisa cada `EnsamblePos:AutoAplicacion:IntervaloMinutos` (por defecto 5). En cada ciclo busca los En revisión con `FechaProximoIntento <= reloj.Ahora()`. Para cada uno abre un scope y envía `AutoAplicarEnsamblePosCommand(id)` (es `ICommand`, así que tiene transacción). El comando aplica con el usuario `EnsamblePos:UsuarioSistema` y marca `AplicadoAutomatico = true`.
  - Si hay faltantes, o falla otra regla (responsable dado de baja, configuración), la transacción se revierte y, en una operación aparte, `FechaProximoIntento` pasa a las 18:00 del día siguiente; ese `UPDATE` exige `Estado = EnRevision`, así que si otro lo validó o rechazó entre medio no pisa nada. Se registra el motivo en el log, sin el código de empleado.
  - Se reintenta sin límite (clarificación Q3).
- **Rationale**: es .NET estándar, sin dependencias nuevas (constitución). Un ensamble por transacción evita que un faltante bloquee a los demás. El reloj inyectable permite probar el vencimiento.
- **Alternatives**: Hangfire o Quartz (dependencias nuevas, prohibidas); un job de SQL Agent (lógica fuera del servicio).

## R6. Concurrencia

- **Decision**: `Estado` ya es token de concurrencia. Validar, rechazar y auto-aplicar cargan el ensamble En revisión y cambian su estado. Si otro llegó primero, el `UPDATE ... WHERE Estado = 2` no afecta filas, se lanza `DbUpdateConcurrencyException` y la transacción se revierte, incluidos los movimientos ya insertados. Se reutiliza `ManejarConflictoConcurrenciaAsync`.
- **Rationale**: es el mismo mecanismo que ya evita la doble aplicación (FR-013).

## R7. Estado y reglas en el agregado

- **Decision**:
  - `EstadoEnsamblePos.EnRevision = 2`.
  - `AsegurarBorrador()` pasa a exigir `Estado == Borrador`: así bloquea la edición, el responsable y la eliminación en revisión sin tocar cada slice.
  - Métodos nuevos:
    - `EnviarARevision(calculo, idUsuario, idUsuarioMix4, fecha)`: valida lo de `VerificarAplicable` + responsable + `VerificarCalculo` sin faltantes, y fija `FechaProximoIntento` = 18:00 del día siguiente (R10).
    - `Rechazar(motivo, idUsuario, …, fecha)`.
    - `Aplicar(...)` ahora exige `EnRevision` y recibe quién y si es automático.
  - La regla «el creador no revisa» vive en el agregado: compara `IdUsuario` del creador con el revisor.
- **Rationale**: principio II (invariantes en el agregado).

## R8. Ticket y vista previa en revisión

- **Decision**: el ticket lleva una marca en todo estado distinto de Aplicado: `*** BORRADOR - SIN APLICAR ***` en Borrador y `*** EN REVISION - SIN APLICAR ***` En revisión. La vista previa de un En revisión se calcula sobre lo guardado e ignora el renglón sin guardar que pueda mandar el cliente.
- **Rationale**: FR-004 y FR-007.

## R9. Trazabilidad

- **Decision**: columnas en `Pro_EnsambleCaf`, sin tabla de historial.
  - `IdUsuario` y `Fecha` (creación) ya existen.
  - Envío y revisión guardan el GUID de Mix3 y el id de Mix4.
  - Al reenviar después de un rechazo se limpian los datos de revisión anteriores.
- **Rationale**: la spec pide el último envío y la última revisión (US4); un historial completo queda fuera de alcance.

## R10. Hora límite en lugar de 24 horas

- **Decision**: la hora límite se lee de la variable de entorno `EnsamblePos__AutoAplicacion__HoraLimite` (en configuración, `EnsamblePos:AutoAplicacion:HoraLimite`), en formato 24 h `HH:mm`, hora de Guatemala. Sin la variable vale `18:00`; un valor inválido (`6pm`, `25:00`) detiene el arranque con un mensaje claro, para que un error de configuración no pase desapercibido. Vence ese día a esa hora, el día siguiente al envío. Si el intento falla, el siguiente es a la misma hora del día siguiente, sin límite. El worker revisa cada `IntervaloMinutos`, así que aplica a esa hora más ese margen.
- **Rationale**: lo pide el negocio: se puede validar hasta las 6:00 p. m. del día siguiente, sin importar a qué hora se envió.

## R11. Conflictos, eliminados y cambios en revisión

- **Decision**: si validar o rechazar llega después de que otro resolvió el ensamble, se responde con el mismo código que hoy usa el conflicto de aplicar, con mensaje «ya fue validado / rechazado / aplicado automáticamente». Enviar un eliminado → 422; para el revisor un eliminado no existe (404). Si al validar el destino ya no es válido o un plato tiene error de configuración → 422 con el motivo; la auto-aplicación lo pospone. El usuario de la auto-aplicación se muestra como «Sistema».

## R12. Usuarios sin asignaciones

- **Decision**: sin cambios en este servicio. Si `Gen_BusquedaBodegas` devuelve todas las bodegas a un usuario sin asignaciones, se corrige en ese sistema y en la configuración de usuarios.
