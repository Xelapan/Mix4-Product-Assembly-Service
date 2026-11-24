# Feature Specification: Eliminar documento de consumo en borrador

**Feature Branch**: `006-eliminar-documento-borrador`

**Created**: 2026-10-28

**Status**: Draft

**Input**: User description: "Eliminar documento de consumo en borrador. Borrado lógico con fecha de baja (nula = activo).
Solo borradores activos; aplicado o ya eliminado se rechaza. Permiso por bodega del documento; la regla «solo quien lo
creó» queda definida pero desactivada. Un documento eliminado no aparece en el listado y responde «no encontrado» en
todas las demás operaciones. El front muestra el botón Eliminar en el listado y en la edición, solo en borradores."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` no define la eliminación de documentos (02.05 solo cubre
editar y quitar renglones de un borrador). Esta regla viene del usuario; para todo lo demás (estados, seguridad §6,
fecha de Guatemala) el documento prevalece.

## Clarifications

### Session 2026-10-28

- Q: ¿Al eliminar se guarda quién lo eliminó? → A: Solo el id de usuario de Mix4 de la sesión (además de la fecha).
- Q: ¿Los eliminados se pueden consultar con un filtro? → A: No; desaparecen del todo de las consultas.
- Q: ¿Cómo se activa la regla «solo quien lo creó»? → A: Con una clave en la configuración del servicio
  (appsettings), sin recompilar; por defecto desactivada.
- Q: ¿Qué responde eliminar un documento ya eliminado? → A: «No encontrado» (404); un aplicado sigue siendo regla de
  negocio (422).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Eliminar un borrador (Priority: P1)

El cajero o supervisor de cafetería que capturó un documento por error, o que ya no lo va a aplicar, lo elimina desde
el listado o desde la edición del documento. El documento deja de aparecer y no se puede seguir editando ni aplicar.

**Why this priority**: hoy un borrador equivocado queda para siempre en el listado y se puede aplicar por error.

**Independent Test**: crear un borrador con renglones en una bodega asignada, eliminarlo y comprobar que tiene fecha
de baja, que ya no aparece en el listado y que sus renglones siguen guardados sin cambios.

**Acceptance Scenarios**:

1. **Given** un borrador activo de una bodega asignada al usuario, **When** lo elimina, **Then** la operación se
   confirma, el documento queda con la fecha y hora de Guatemala de la baja y deja de aparecer en el listado.
2. **Given** un documento eliminado, **When** se pide su detalle, sus materias primas, cambiar su encabezado, agregar,
   editar o quitar renglones, su vista previa o aplicarlo, **Then** se responde «no encontrado».
3. **Given** un borrador eliminado, **When** se revisan los movimientos de inventario, las existencias y las tablas del
   legado, **Then** no cambió nada.

---

### User Story 2 - Rechazos (Priority: P1)

Solo se eliminan borradores activos de las bodegas del usuario.

**Acceptance Scenarios**:

1. **Given** un documento aplicado, **When** se intenta eliminar, **Then** se rechaza como regla de negocio
   no cumplida y el documento queda exactamente igual (sin fecha de baja).
2. **Given** un documento ya eliminado, **When** se intenta eliminar otra vez, **Then** se responde «no encontrado»
   y la fecha de baja original no cambia.
3. **Given** un documento de una bodega no asignada al usuario, **When** lo intenta eliminar, **Then** se responde
   «no encontrado» y el documento no cambia.
4. **Given** un usuario sin sesión válida, **When** intenta eliminar, **Then** se rechaza.

---

### User Story 3 - Regla del creador, desactivada (Priority: P2)

Existe la regla «solo quien creó el documento puede eliminarlo», apagada por defecto, para activarla más adelante sin
cambiar el código.

**Acceptance Scenarios**:

1. **Given** la regla desactivada, **When** un usuario con la bodega elimina un borrador creado por otro usuario,
   **Then** se elimina.
2. **Given** la regla activada, **When** un usuario con la bodega elimina un borrador creado por otro usuario,
   **Then** se rechaza por falta de permiso y el documento no cambia.
3. **Given** la regla activada, **When** el creador elimina su borrador, **Then** se elimina.

---

### Edge Cases

- Dos usuarios eliminan el mismo borrador al mismo tiempo: gana el primero; el otro recibe «no encontrado» y la fecha
  de baja se escribe una sola vez.
- Un usuario aplica y otro elimina el mismo borrador al mismo tiempo: gana la primera operación; la segunda no tiene
  efecto y responde con error («no encontrado» si ganó eliminar, regla de negocio «ya fue aplicado» si ganó aplicar).
  Nunca queda un documento aplicado y eliminado a la vez.
- Documentos creados antes de esta feature: quedan activos (sin fecha de baja).
- Borrador sin renglones: se puede eliminar igual.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El sistema MUST permitir eliminar un documento de consumo en estado borrador y activo, marcándolo con la
  fecha y hora de Guatemala de la baja (borrado lógico) y guardando el id de usuario de Mix4 de la sesión que lo
  eliminó (nunca del cliente; vacío si la sesión no lo trae). Un documento sin fecha de baja está activo.
- **FR-002**: Eliminar MUST NOT borrar físicamente el documento ni sus renglones u opciones, y MUST NOT modificar
  movimientos de inventario, existencias ni ninguna tabla del legado.
- **FR-003**: El sistema MUST rechazar, como regla de negocio no cumplida, la eliminación de un documento aplicado,
  sin modificarlo.
- **FR-004**: El sistema MUST tratar un documento eliminado como inexistente en todas las operaciones: listado (no
  aparece), detalle, materias primas descargadas, cambio de encabezado, agregar/editar/quitar renglones, vista previa,
  aplicar y eliminar de nuevo («no encontrado»). No existe filtro ni consulta para ver documentos eliminados.
- **FR-005**: El sistema MUST exigir sesión válida y tratar como inexistente un documento de una bodega no asignada al
  usuario (mismo criterio que el resto de operaciones).
- **FR-006**: El sistema MUST incluir la regla «solo quien creó el documento puede eliminarlo», desactivada por
  defecto y activable con una clave de la configuración del servicio (appsettings) sin recompilar; activada, rechaza por falta de permiso a quien no lo creó
  (comparando el id de usuario de Mix3 de la sesión con el del documento).
- **FR-007**: Eliminar y aplicar el mismo documento al mismo tiempo MUST dejar un único resultado válido: o aplicado
  sin baja, o eliminado sin movimientos.
- **FR-008**: El servicio MUST indicar en el listado y el detalle el estado del documento para que el cliente muestre
  la acción Eliminar solo en borradores (ya lo hace; no cambia la forma de las respuestas).

### Key Entities

- **Documento de consumo** (002/004/005): gana la fecha de baja (vacía = activo) y el id de usuario de Mix4 que lo
  eliminó.
- **Usuario de la sesión**: id de Mix3 (para la regla del creador), id de Mix4 (quién eliminó) y bodegas asignadas.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El 100 % de los borradores eliminados quedan con fecha de baja y no aparecen en el listado.
- **SC-002**: El 100 % de los intentos de eliminar un documento aplicado, ya eliminado o de una bodega ajena se
  rechazan sin cambiar ningún dato.
- **SC-003**: Tras eliminar un borrador, ninguna otra operación sobre ese documento tiene efecto (0 escrituras).
- **SC-004**: Cero cambios en movimientos de inventario, existencias o tablas del legado por eliminar documentos.
- **SC-005**: El usuario elimina un borrador desde el listado o la edición en menos de 10 segundos, con confirmación.

## Assumptions

- La fecha de baja es la hora de Guatemala del servidor, igual que la fecha de creación y la de aplicación.
- Quién eliminó se guarda solo con el id de Mix4 (Clarifications); el id de Mix3 de quien elimina no se guarda.
- Con la regla del creador activada, se compara el id de Mix3 de la sesión con el id de Mix3 guardado al crear.
- Las tablas `Pro_EnsambleCaf*` son del microservicio; agregar la fecha de baja no toca el legado.
- El botón Eliminar del listado y de la edición lo implementa el front (Mix4Front, sesión ensamble-front); esta feature
  solo define el comportamiento del servicio y el contrato que el front consume.
- La documentación del documento de referencia no se cambia en esta feature.
