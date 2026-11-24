# Feature Specification: Código de empleado del responsable (reemplaza al DPI)

**Feature Branch**: `012-codigo-empleado-responsable` | **Date**: 2026-11-19 | **Status**: Draft
**Input**: Reemplazar el DPI por el código de empleado del responsable. Ejemplo: el usuario Santos tiene código de empleado 7499; su DPI era 3203013700801 y deja de usarse. Mismo comportamiento que tenía el DPI (entidad de tipo 8 de alta, buscada por `Gen_Entidad.Codigo`, recortado, máximo 50 caracteres, responsable solo por nombre, el código nunca visible), con una diferencia: el responsable puede guardarse en el borrador antes de aplicar, desde otro modal, o enviarse al aplicar si no se guardó antes.
**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` (sección «Responsable por DPI»). Si esta spec lo contradice, el documento prevalece; al cerrar la feature se actualiza.

## Clarifications

### Session 2026-11-19

- Q: ¿Dónde está el código de empleado? → A: En `Gen_Entidad.Codigo` de la entidad de tipo 8 (empleado) de alta. El tipo 10 es el que usaba DPI y deja de usarse para esto.

- Q: ¿Qué pasa si el responsable guardado se da de baja antes de aplicar? → A: Al aplicar se vuelve a validar: si ya no es de alta, 422 y no se escribe nada; el borrador conserva el responsable guardado y se corrige guardando otro código (o quitándolo) y volviendo a aplicar.
- Q: ¿El modal puede quitar el responsable guardado? → A: Sí, mientras el ensamble sea borrador; enviar el código vacío o nulo lo deja sin responsable.
- Q: ¿En qué momento se puede pedir el responsable? → A: Al iniciar el ensamble (opcional al crear el borrador), en cualquier momento mientras sea borrador con un modal similar al de aplicar, o al aplicar si no se guardó antes.

## User Scenarios & Testing

### User Story 1 - Aplicar con el código de empleado (Priority: P1)

Al aplicar un EnsamblePOS, la persona escribe el código de empleado del responsable. El sistema lo busca entre las entidades de tipo 8 de alta; si existe, aplica y guarda al responsable en el ensamble. El front muestra quién es antes de confirmar.

**Why this priority**: bloquea la aplicación; hoy exige el DPI y ya no se usa.

**Independent Test**: aplicar un borrador sin responsable guardado con un código existente, con uno inexistente y con uno vacío.

**Acceptance Scenarios**:

1. **Given** un borrador listo sin responsable guardado, **When** se aplica con el código 7499 de un empleado de alta, **Then** se aplica, el responsable queda guardado y el detalle lo devuelve con su nombre.
2. **Given** un borrador sin responsable guardado, **When** se aplica con un código que no es de una entidad de tipo 8 de alta, **Then** 422 y no se escribe nada; sin código, 400 y no se escribe nada.
3. **Given** cualquier respuesta, listado, detalle, ticket, observación de los movimientos, registro o mensaje de error, **Then** el código de empleado nunca aparece; solo el nombre.

### User Story 2 - Guardar el responsable antes de aplicar (Priority: P1)

Desde otro modal sobre el borrador se escribe el código, se ve quién es y se guarda como responsable del ensamble, sin aplicarlo todavía.

**Independent Test**: guardar el responsable de un borrador, consultar el detalle y luego aplicar sin enviar código.

**Acceptance Scenarios**:

1. **Given** un borrador, **When** se guarda un código válido, **Then** el ensamble queda con ese responsable y el detalle muestra su nombre y `idResponsable`.
2. **Given** un borrador con responsable guardado, **When** se aplica sin enviar código, **Then** se aplica con el responsable guardado.
3. **Given** un borrador con responsable guardado, **When** se aplica enviando otro código válido, **Then** se aplica con el código enviado y ese pasa a ser el responsable del ensamble.
4. **Given** un borrador con responsable guardado, **When** se guarda un código inexistente, **Then** 422 y el responsable anterior no cambia.
5. **Given** un ensamble ya aplicado, **When** se intenta guardar o cambiar el responsable, **Then** se rechaza como regla de negocio (422).
6. **Given** un borrador sin responsable guardado y sin código al aplicar, **Then** 400 y no se escribe nada.
7. **Given** un borrador con responsable guardado, **When** se guarda el responsable vacío o nulo, **Then** queda sin responsable y el detalle no muestra nombre.
8. **Given** el inicio de un ensamble, **When** se crea el borrador con un código válido, **Then** nace con ese responsable; con un código inválido, 422 y no se crea nada; sin código, nace sin responsable.
9. **Given** un borrador cuyo responsable guardado se dio de baja, **When** se aplica sin enviar código, **Then** 422, no se escribe nada y el responsable guardado no cambia.

### User Story 3 - Consultar al empleado por su código (Priority: P2)

El modal consulta el código y muestra el nombre del empleado antes de guardar o aplicar.

**Acceptance Scenarios**:

1. **Given** un usuario con al menos una bodega de origen permitida, **When** consulta un código de empleado de alta, **Then** recibe su nombre; si no existe, 404.
2. **Given** el código con espacios a los lados, **Then** se recorta antes de buscar.

## Edge Cases

- Código repetido en varias entidades de tipo 8 de alta: se usa la de mayor `IdEntidad`.
- Entidad de tipo distinto de 8 (incluido el 10) o de baja: se rechaza.
- Código nulo, vacío o solo espacios: equivale a «sin código» (responsable nulo); al guardar quita al responsable, al aplicar usa el guardado. Con más de 50 caracteres: 400. Un código con texto que no corresponde a un empleado de alta: 422.
- Un DPI enviado como si fuera código no encuentra a nadie y se rechaza igual que cualquier código inexistente.
- Ensambles aplicados antes de esta feature: conservan su responsable; no se reescribe nada.
- Responsable guardado en un borrador y dado de baja después: al aplicar se vuelve a validar y, si ya no es de alta, 422.

## Requisitos

- **FR-001**: Aplicar MUST aceptar el código de empleado del responsable como texto libre recortado y rechazar sin escribir nada si no corresponde a una entidad de tipo 8 de alta. El DPI y el tipo 10 dejan de aceptarse.
- **FR-002**: Al aplicar MUST usarse el código enviado; si no se envía, el responsable ya guardado en el borrador; si no hay ninguno, 400 sin escribir nada. Un código enviado reemplaza al guardado.
- **FR-003**: El sistema MUST permitir guardar (y cambiar) el responsable de un borrador por su código, sin aplicarlo, y rechazar el cambio en un ensamble aplicado.
- **FR-004**: Solo se guarda el `IdEntidad` del responsable; el código de empleado no se almacena.
- **FR-005**: El código de empleado MUST NOT aparecer en listados, detalle, ticket, observaciones de los movimientos, registros ni mensajes de error; el responsable se muestra solo por nombre (y `idResponsable`).
- **FR-006**: La consulta del empleado MUST recibir el código en el cuerpo de un POST (no en la ruta) y devolver su nombre, solo a usuarios con al menos una bodega de origen permitida; 404 si no existe.
- **FR-007**: El detalle y el listado MUST mostrar el nombre del responsable también en borradores que ya lo tengan guardado.
- **FR-008**: Las mismas autorizaciones y reglas de bodega del ensamble aplican al guardar el responsable (bodega ajena: 404).
- **FR-009**: El responsable MUST poder indicarse al crear el borrador (opcional), guardarse o quitarse en cualquier momento mientras sea borrador, o enviarse al aplicar; guardar el código vacío o nulo quita al responsable.

## Key Entities

- **EnsamblePOS**: ya guarda el `IdEntidad` del responsable; ahora puede quedar asignado en borrador.
- **Responsable**: entidad de tipo 8 de alta identificada por su código de empleado; solo lectura.

## Success Criteria

- **SC-001**: El 100 % de las aplicaciones sin responsable guardado ni código válido se rechazan sin escribir ningún movimiento.
- **SC-002**: Un borrador con responsable guardado se aplica sin pedir el código otra vez.
- **SC-003**: Ninguna respuesta, ticket, observación de movimiento ni mensaje de error contiene el código de empleado.
- **SC-004**: Las cifras 90.27024 y 87.20401 no cambian.

## Assumptions

- El código de empleado es el `Codigo` de la entidad de tipo 8 de alta (`Gen_Entidad`); no se escribe en esa tabla.
- Se reutiliza la columna `IdResponsable` de `Pro_EnsambleCaf`; sin tablas, SPs ni dependencias nuevas.
- Se reemplaza el campo del DPI por el del código de empleado en el contrato; el front se actualiza a la vez (sin compatibilidad con `dpiResponsable`).
- Las observaciones de los movimientos ya llevan el nombre del responsable (nunca el código).
- Fuera de alcance: cambiar el responsable de un ensamble aplicado.
