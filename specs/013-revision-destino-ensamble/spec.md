# Feature Specification: Revisión del Ensamble POS por el área destino

**Feature Branch**: `013-revision-destino-ensamble` | **Date**: 2026-11-24 | **Status**: Draft
**Input**: Hoy la cafetería crea el Ensamble POS y lo aplica ella misma. Ahora el área destino (la que recibe los platos, p. ej. GESTION TALENTO HUMANO) debe revisarlo y validarlo; al validarlo se aplica con los 5 movimientos de siempre (egreso, ingreso, entrega, recepción y motivo). Si el destino no responde hasta las 6:00 p. m. del día siguiente al envío, el ensamble se aplica solo.
**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md`. Si esta spec lo contradice, el documento prevalece; al cerrar la feature se actualiza.

## Clarifications

### Session 2026-11-24

- Q: En la auto-aplicación no hay quien valide; ¿qué usuario queda en los movimientos? → A: Un usuario de sistema fijo, `22D87BDD-B966-4883-92C5-F8B1348EDB10`; el ensamble queda marcado como aplicado automáticamente.
- Q: ¿Cómo se sabe qué destinos revisa cada usuario? → A: Por las bodegas asignadas al usuario (la misma asignación que hoy se usa para las cafeterías), y además debe tener el permiso de revisión.
- Q: Si nunca hay existencia, ¿hasta cuándo se reintenta? → A: Sin límite, hasta que se aplique o hasta que el destino lo rechace (la hora de cada intento se precisa abajo: 6:00 p. m. del día siguiente).

- Q: ¿Cuál es el plazo para validar? → A: Hasta las 6:00 p. m. del día siguiente al envío (hora de Guatemala, configurable). Si nadie lo resuelve, se auto-aplica a esa hora; si falta existencia, se reintenta a las 6:00 p. m. del día siguiente, sin límite. Ejemplos: enviado lunes 9:00 a. m. o lunes 11:00 p. m. → martes 6:00 p. m.
- Q: ¿Cómo se llama la acción del revisor? → A: «Validar» (botón, operación y documentos), igual que el rol `INV_ensamblePos.Validar`.
- Q: ¿Qué nombre se muestra cuando se auto-aplica? → A: «Sistema».
- Q: ¿Qué pasa si dos acciones coinciden (validar, rechazar, auto-aplicar)? → A: Cuenta la que llegó primero; las demás se rechazan sin duplicar movimientos ni pisar el resultado.

## User Scenarios & Testing

### User Story 1 - La cafetería envía el ensamble a revisión (Priority: P1)

La cafetería arma el borrador como hoy (platos, motivo, destino, observaciones y responsable). En lugar de aplicarlo, lo envía a revisión del área destino. Desde ese momento no puede cambiarlo, pero sí imprimir su ticket para entregar los platos.

**Why this priority**: sin el envío no existe el flujo de revisión; reemplaza a «Aplicar» para la cafetería.

**Independent Test**: enviar un borrador completo, uno incompleto y uno con faltantes; intentar editarlo después de enviado.

**Acceptance Scenarios**:

1. **Given** un borrador con al menos un renglón, motivo, destino y responsable de alta, sin errores de configuración ni descuadre, **When** la cafetería lo envía a revisión, **Then** queda «En revisión» y se registra quién lo envió y cuándo.
2. **Given** un borrador que cumple todo pero con faltantes de existencia, **When** se envía, **Then** el envío procede (la existencia no se exige para enviar).
3. **Given** un borrador sin renglones, sin motivo, sin destino, sin responsable, con responsable dado de baja, con error de configuración o con descuadre, **When** se intenta enviar, **Then** se rechaza con el motivo y el ensamble sigue en borrador.
4. **Given** un ensamble en revisión, **When** la cafetería intenta cambiar el encabezado, los renglones o el responsable, o eliminarlo, **Then** se rechaza.
5. **Given** un ensamble en revisión, **When** la cafetería imprime su ticket, **Then** sale el ticket sin aplicar (como el de borrador).
6. **Given** cualquier borrador, **When** la cafetería intenta aplicarlo directamente, **Then** se rechaza: la cafetería ya no aplica.

### User Story 2 - El destino revisa y valida o rechaza (Priority: P1)

Un usuario del área destino, con el permiso de revisión, ve en una pestaña «Por revisar» todos los ensambles en revisión dirigidos a sus destinos, sin depender de fechas. Abre uno, ve toda su información y lo valida (se aplica) o lo rechaza con un motivo.

**Why this priority**: es el control que pide el negocio; sin él nada se aplica salvo por la auto-aplicación.

**Independent Test**: con un ensamble en revisión dirigido al destino del revisor, validarlo con y sin existencia suficiente y rechazarlo con y sin motivo.

**Acceptance Scenarios**:

1. **Given** un revisor con el permiso y ensambles en revisión de sus destinos creados en cualquier fecha, **When** abre «Por revisar», **Then** los ve todos, sin filtro de fechas, y ninguno de otros destinos.
2. **Given** un ensamble en revisión, **When** el revisor lo abre, **Then** ve el encabezado, los renglones con opciones, la vista previa con faltantes, el responsable (solo el nombre) y las observaciones, sin poder editar nada.
3. **Given** un ensamble en revisión con existencia suficiente en la cafetería, **When** el revisor lo valida, **Then** se aplica con los 5 movimientos, el usuario de los movimientos es el revisor y se registra quién validó y cuándo.
4. **Given** un ensamble en revisión con faltantes en la cafetería, **When** el revisor intenta validarlo, **Then** no se aplica, se le muestran los faltantes y el ensamble sigue en revisión.
5. **Given** un ensamble en revisión, **When** el revisor lo rechaza con un motivo, **Then** vuelve a borrador, se registra quién rechazó, cuándo y el motivo, y la cafetería ve el motivo en el borrador.
6. **Given** un rechazo sin motivo, **Then** se rechaza la acción y el ensamble sigue en revisión.
7. **Given** un ensamble creado por el mismo usuario que intenta revisarlo, **When** intenta validarlo o rechazarlo, **Then** se rechaza.
8. **Given** un usuario sin el permiso de revisión, o un ensamble de un destino que no le corresponde, **When** intenta validarlo o rechazarlo, **Then** se rechaza.
9. **Given** un revisor sin otras funciones, **Then** no puede crear, editar ni eliminar ensambles; trabaja en su propia tabla «Por revisar», con casi los mismos campos del listado, y no ve el listado de la cafetería.

### User Story 3 - Auto-aplicación a las 6:00 p. m. del día siguiente (Priority: P2)

Si nadie del destino valida ni rechaza un ensamble hasta las 6:00 p. m. del día siguiente al envío, el sistema lo aplica solo a esa hora. Si en ese momento falta existencia en la cafetería, no lo aplica y lo vuelve a intentar a las 6:00 p. m. del día siguiente.

**Why this priority**: evita que los ensambles queden detenidos si el destino no responde.

**Independent Test**: simular el paso del tiempo con un ensamble en revisión con y sin existencia suficiente.

**Acceptance Scenarios**:

1. **Given** un ensamble en revisión cuya hora límite (6:00 p. m. del día siguiente al envío) ya llegó y con existencia suficiente, **Then** se aplica con los 5 movimientos a nombre del usuario de sistema, queda marcado como aplicado automáticamente y se registra cuándo.
2. **Given** un ensamble en revisión vencido pero con faltantes, **Then** no se aplica, sigue en revisión y el siguiente intento queda a las 6:00 p. m. del día siguiente; se reintenta sin límite hasta aplicarse o ser rechazado.
3. **Given** un ensamble que el revisor valida o rechaza al mismo tiempo que vence, **Then** se aplica una sola vez (o queda rechazado) y nunca se generan movimientos dos veces.
4. **Given** un ensamble rechazado y vuelto a enviar, **Then** la hora límite se calcula desde el nuevo envío.

### User Story 4 - Trazabilidad del ensamble (Priority: P3)

En el detalle se ve quién creó el ensamble y cuándo, quién lo envió a revisión y cuándo, quién lo validó o rechazó, cuándo y con qué motivo, y si se aplicó automáticamente.

**Acceptance Scenarios**:

1. **Given** un ensamble aplicado por validación, **Then** el detalle muestra creador, envío y validación con usuario y fecha.
2. **Given** un ensamble rechazado y luego corregido, **Then** el detalle muestra el último rechazo (usuario, fecha y motivo) mientras siga en borrador.
3. **Given** un ensamble auto-aplicado, **Then** el detalle indica que se aplicó automáticamente y cuándo.

## Edge Cases

- El responsable guardado se da de baja mientras el ensamble está en revisión: no se puede validar ni auto-aplicar; el revisor debe rechazarlo para que la cafetería indique otro. La auto-aplicación lo vuelve a intentar a las 6:00 p. m. del día siguiente.
- El destino del ensamble deja de estar disponible o la configuración de un plato cambia mientras está en revisión: validar responde con el motivo y no aplica nada; la auto-aplicación lo pospone a las 6:00 p. m. del día siguiente; el revisor puede rechazarlo.
- Borradores creados antes de esta feature: siguen como borradores y deben enviarse a revisión; ya no se aplican directamente.
- Ensambles aplicados antes de esta feature: no cambian y no tienen datos de revisión.
- El código de empleado del responsable nunca aparece; solo su nombre.
- Ensamble eliminado: no puede enviarse ni revisarse.

## Requirements

- **FR-001**: Los estados MUST ser Borrador → En revisión → Aplicado; rechazar devuelve a Borrador.
- **FR-002**: Enviar a revisión MUST exigir lo mismo que hoy exige aplicar (al menos un renglón, motivo, destino, responsable de alta, sin errores de configuración ni descuadre), excepto la existencia.
- **FR-003**: La cafetería MUST NOT poder aplicar un ensamble directamente.
- **FR-004**: Un ensamble en revisión MUST NOT poder editarse (encabezado, renglones, responsable) ni eliminarse; su ticket sin aplicar MUST poder imprimirse.
- **FR-005**: Validar y rechazar MUST requerir el permiso de revisión (`INV_ensamblePos.Validar`, distinto del de la pantalla, `INV_ensamblePos.vista`) y que el destino del ensamble sea una bodega asignada al usuario (la misma asignación que hoy se usa para las cafeterías).
- **FR-006**: El revisor MUST tener una vista «Por revisar» con todos los ensambles en revisión de sus destinos, en una tabla propia con casi los mismos campos del listado y sin filtro de fechas; un ensamble deja de verse ahí al salir de En revisión.
- **FR-007**: El revisor MUST ver toda la información del ensamble (encabezado, renglones con opciones, vista previa con faltantes, responsable por nombre y observaciones) sin poder editarla.
- **FR-008**: Validar MUST aplicar el ensamble con los 5 movimientos, con el revisor como usuario de los movimientos; con faltantes MUST NOT aplicar nada, MUST informar los faltantes y el ensamble sigue en revisión.
- **FR-009**: Rechazar MUST exigir un motivo, devolver el ensamble a Borrador y dejar el motivo visible para la cafetería.
- **FR-010**: Quien creó el ensamble MUST NOT poder validarlo ni rechazarlo.
- **FR-011**: Un ensamble en revisión sin respuesta hasta la hora límite (6:00 p. m. del día siguiente a su envío, hora de Guatemala, configurable) MUST aplicarse automáticamente a esa hora a nombre de un usuario de sistema fijo (`22D87BDD-B966-4883-92C5-F8B1348EDB10`).
- **FR-012**: Si al auto-aplicar hay faltantes, MUST NOT aplicarse y MUST reintentarse a las 6:00 p. m. del día siguiente, sin límite, hasta aplicarse o ser rechazado.
- **FR-013**: Un ensamble MUST aplicarse una sola vez aunque coincidan la validación, el rechazo y la auto-aplicación.
- **FR-014**: MUST registrarse quién creó y cuándo; quién envió a revisión y cuándo; quién validó o rechazó, cuándo y el motivo del rechazo; y si se aplicó automáticamente y cuándo.
- **FR-015**: El responsable MUST seguir indicándose al crear o durante el borrador, y MUST volver a validarse (empleado de alta) al validar y al auto-aplicar.

## Key Entities

- **EnsamblePOS**: suma el estado «En revisión» y los datos de envío, revisión (validación o rechazo con motivo) y auto-aplicación.
- **Revisor**: usuario con permiso de revisión y con la bodega destino asignada.
- **Usuario de sistema**: usuario fijo a cuyo nombre quedan los movimientos de una auto-aplicación; en pantalla se muestra como «Sistema».

## Success Criteria

- **SC-001**: El 100 % de los ensambles aplicados después de esta feature pasaron por validación del destino o por auto-aplicación.
- **SC-002**: Ningún ensamble genera movimientos más de una vez.
- **SC-003**: Un revisor ve todos sus pendientes en una sola vista, sin ajustar fechas.
- **SC-004**: Ningún ensamble en revisión pasa su hora límite sin un intento de aplicación (con el margen del intervalo de revisión del servicio).
- **SC-005**: Las cifras 90.27024 y 87.20401 no cambian.

## Assumptions

- Las reglas de cálculo y los 5 movimientos de aplicar no cambian; solo cambia quién y cuándo los dispara.
- La pantalla es la misma para ambos roles; el permiso define qué columnas, pestañas y acciones ve cada uno. El cambio de pantalla lo hace el front a partir del contrato de esta feature.
- El motivo de rechazo es texto libre con un máximo de 500 caracteres.
- Si `Gen_BusquedaBodegas` devuelve todas las bodegas a un usuario sin asignaciones, se corrige en ese sistema y en la configuración de usuarios, no en este servicio.
- El usuario de sistema existe en MIX; su identificador se guarda en configuración para poder cambiarlo sin tocar el código.
- Fuera de alcance: notificaciones por correo o mensaje, validar varios ensambles a la vez y cambiar un ensamble ya aplicado.
