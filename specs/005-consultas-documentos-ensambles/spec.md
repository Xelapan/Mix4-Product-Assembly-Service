# Feature Specification: Consultas de documentos de consumo

**Feature Branch**: `005-consultas-documentos-ensambles`

**Created**: 2026-10-27

**Status**: Draft

**Input**: User description: "Consultas de documentos de consumo: listado con filtros por fechas, parámetros,
filtros por columna y paginación; detalle con renglones y opciones y, en otra vista, las materias primas
descargadas; montos con 5 decimales; seguridad por rol y bodega. Criterios con el documento 1052 del
26/10/2026."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` §«5 · Consulta» (05.01, 05.02, 05.03, 04.05)
y §«6 · Seguridad». Si esta especificación lo contradice, el documento prevalece, salvo lo indicado por el
usuario en Clarifications.

## Clarifications

### Session 2026-10-27

- Q: ¿Qué guarda el documento del usuario? → A: Los ids de usuario de Mix3 y de Mix4 (de la sesión).
- Q: ¿Qué muestra la columna «Usuario» del listado? → A: El nombre de usuario de Mix3, buscado en el
  catálogo de usuarios de Mix3 con el id de Mix3 guardado (como «cajero.esperanza» en el documento).
- Q: ¿Cuántas vistas hay? → A: Una sola vista de consulta: el listado de documentos con fecha de inicio y
  fecha de fin, parámetros, filtros por columna y paginación. Solo muestra documentos de las bodegas
  asignadas al usuario. No hay vista aparte de «ensambles del día» ni ensambles de otros procesos.
- Q: ¿El listado se pagina? → A: Sí; 20 por página por defecto, tamaño variable por parámetro.
- Q: ¿Hay rango de fechas máximo? → A: No; se reciben fecha de inicio y fecha de fin por parámetro.
- Q: ¿De qué bodegas? → A: Una, varias o todas las bodegas asignadas al usuario, por parámetro (sin bodega =
  todas las asignadas). Documentos en cualquier estado (borrador o aplicado) según el filtro de estado.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Listado de documentos de consumo (Priority: P1)

El cajero o supervisor de cafetería indica la fecha de inicio y la de fin, opcionalmente una o varias de
sus bodegas y filtros por cualquier columna, y ve página por página los documentos con su usuario, motivo,
destino, renglones, costo, estado y los movimientos que generaron.

**Why this priority**: es la consulta principal (05.01, 04.05).

**Independent Test**: con los documentos 1048, 1052 y 1057 del 26/10/2026 en Cafeteria Esperanza, el
listado los devuelve con las columnas del documento.

**Acceptance Scenarios**:

1. **Given** Cafeteria Esperanza del 26/10/2026 al 26/10/2026, **When** se consulta, **Then** aparece el
   1052 con fecha 26/10 12:40, el nombre de usuario de Mix3, motivo Consumo Personal, enviado a GTH, 3
   renglones, costo 90.27024, estado Aplicado y movimientos 23: 20000201 · 22: 20000202 · 50/51:
   20000203/04.
2. **Given** el mismo filtro, **When** se consulta, **Then** el 1057 aparece en Borrador, sin costo ni
   movimientos, y el 1048 aparece aplicado con sus movimientos.
3. **Given** un filtro por cualquier columna (estado, usuario, motivo, destino, renglones, costo, número de
   documento o de movimiento), **When** se consulta, **Then** solo aparecen los documentos que lo cumplen.
4. **Given** más documentos que el tamaño de página, **When** se pide una página, **Then** se devuelven
   solo esos documentos y el total de los que cumplen el filtro.

---

### User Story 2 - Detalle de un documento (Priority: P1)

Al abrir un documento del listado se ven sus renglones con las opciones elegidas y, en otra pestaña, las
materias primas que se descargaron.

**Why this priority**: permite revisar qué se consumió y cuánto costó (05.02, 05.03).

**Independent Test**: abrir el 1052 y verificar los 3 renglones con opciones y las 14 materias primas.

**Acceptance Scenarios**:

1. **Given** el 1052 aplicado, **When** se abre el detalle, **Then** se ven sus 3 renglones (Pollo a la
   Plancha × 4, Pollo a la Plancha × 2, Chuleta × 2) con las opciones elegidas de cada uno.
2. **Given** el 1052 aplicado, **When** se abre la pestaña de materias primas descargadas, **Then** se ven
   las 14 líneas del egreso 20000201 con cantidad, costo y monto, y el total 90.27025.
3. **Given** un documento en borrador, **When** se abre la pestaña de materias primas, **Then** se indica
   que aún no hay materias primas descargadas.

---

### User Story 3 - Seguridad (Priority: P1)

Solo usuarios con sesión válida consultan, y solo documentos de las bodegas asignadas a ellos.

**Acceptance Scenarios**:

1. **Given** un usuario sin sesión, **When** consulta, **Then** se rechaza.
2. **Given** una bodega no asignada al usuario en el filtro, **When** consulta el listado, **Then** se
   rechaza.
3. **Given** un documento de una bodega no asignada, **When** abre su detalle o sus materias primas,
   **Then** recibe «no encontrado».

---

### Edge Cases

- Fecha de inicio mayor que la de fin: se rechaza como dato inválido.
- Rango sin documentos: página vacía con total 0, sin error.
- Documento creado antes de guardar el id de Mix4: se muestra sin ese id.
- Usuario de Mix3 que ya no está en el catálogo: se muestra su id en lugar del nombre.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El sistema MUST listar los documentos de consumo de una, varias o todas las bodegas asignadas
  al usuario (parámetro opcional de bodegas; sin él, todas las asignadas) entre una fecha de inicio y una
  fecha de fin recibidas por parámetro (por la fecha del documento, ambas inclusive, sin rango máximo).
- **FR-002**: Cada columna del listado MUST poder filtrarse por parámetro opcional: número de documento,
  estado (Borrador, Aplicado), usuario (id de Mix3 o de Mix4), motivo, destino, cantidad de renglones,
  costo y número de movimiento.
- **FR-003**: El listado MUST paginarse: página y tamaño por parámetro, 20 por página por defecto, ordenado
  por fecha descendente, y MUST devolver el total de documentos que cumplen el filtro.
- **FR-004**: Cada fila MUST mostrar número, bodega, fecha y hora, usuario (nombre de Mix3 y los ids de Mix3
  y Mix4), motivo, destino, cantidad de renglones, costo, estado y los números de los movimientos 23, 22,
  50 y 51 si existen.
- **FR-005**: El costo de un documento aplicado MUST ser el costo total de su ingreso Ensamble POS (en el
  1052, 90.27024); un borrador no muestra costo ni movimientos.
- **FR-006**: El detalle MUST mostrar el encabezado del documento y sus renglones con plato, cantidad y
  opciones elegidas.
- **FR-007**: La pestaña de materias primas descargadas MUST mostrar las líneas del egreso del documento
  (artículo, cantidad, costo, monto) y su total; para un borrador indica que no hay descarga.
- **FR-008**: Todas las cantidades, costos, montos y totales MUST mostrarse con 5 decimales.
- **FR-009**: El sistema MUST exigir sesión válida en todas las consultas, rechazar la consulta si alguna
  de las bodegas recibidas no está asignada al usuario y tratar como inexistente un documento de una bodega
  no asignada.
- **FR-010**: Las consultas MUST NOT escribir nada.
- **FR-011**: Al crear un documento, el sistema MUST guardar, además del id de usuario de Mix3, el id de
  usuario de Mix4 tomado de la sesión (nunca del cliente). Los documentos creados antes de este cambio
  quedan sin id de Mix4.

### Key Entities

- **Documento de consumo** (002/004): número, bodega, fecha, ids de usuario de Mix3 y Mix4, motivo,
  destino, estado, renglones y números de movimientos.
- **Renglón** (002): plato, cantidad y opciones elegidas.
- **Movimiento de inventario**: egreso 23 (materias primas descargadas) e ingreso 22 (costo del documento).
- **Usuario de Mix3**: id y nombre de usuario, solo lectura.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El listado del 26/10/2026 en Cafeteria Esperanza devuelve el 1052 con todas las columnas del
  documento de referencia (usuario, Consumo Personal, GTH, 3, 90.27024, Aplicado, 23/22/50/51).
- **SC-002**: El detalle del 1052 muestra 3 renglones con opciones y 14 materias primas por 90.27025.
- **SC-003**: El 100 % de las consultas con bodega no asignada o sin sesión se rechazan, y ninguna consulta
  modifica datos.
- **SC-004**: Una página del listado de un mes de una bodega responde en menos de 2 segundos.

## Assumptions

- El rango de fechas se aplica sobre la fecha del documento (creación), como la columna «Fecha» del
  documento de referencia.
- El tamaño de página tiene un tope de 100 para proteger al servidor; un tamaño menor que 1 o mayor que 100
  se rechaza como dato inválido.
- Motivo y destino se filtran por id; costo y renglones por rango (mínimo/máximo).
- El catálogo de usuarios de Mix3 (tabla y columnas) se identifica en el plan; se lee solo para el nombre.
- «Rol de cafetería» equivale a sesión válida emitida por Mix4 Core (decisión de la 002 y constitución XI).
- Las bodegas asignadas son las que devuelve `Gen_BusquedaBodegas`; un usuario sin asignaciones ve todas
  las cafeterías (comportamiento del SP aceptado en la 004).
- El id de usuario de Mix4 es el claim `nameidentifier` del token de Mix4 Core (numérico). Si falta, el
  documento se guarda sin él; si no es numérico, se rechaza. Cambia la creación del documento de la 002
  (aprobado; aviso a Gemini).
- La sección «Ensambles realizados en el día» (05.04) se quitó del documento de referencia: el usuario
  indicó que solo hay una vista de consulta.
- Los documentos 1048 y 1057 solo ilustran el listado (dato ficticio del documento).
