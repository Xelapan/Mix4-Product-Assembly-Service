# Feature Specification: Aplicar el documento de consumo

**Feature Branch**: `004-aplicar-documento-consumo`

**Created**: 2026-10-27

**Status**: Draft

**Input**: User description: "Aplicar un documento de consumo en borrador: recálculo con la feature 001 y
revalidación de existencias; cuadre; egreso e ingreso Ensamble POS ligados como ensamble; recepción y
entrega al destino; observaciones «Documento {número} · {observación final}»; totales con 5 decimales;
bitácora de negativos; documento aplicado en solo lectura; sin duplicados por aplicaciones simultáneas;
seguridad por rol y bodega. Criterios con el documento 1052 y destino GTH."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` §«Regla de movimientos», §«Regla de
cuadre», §«Aclaraciones para escribir los movimientos», §«4 · Aplicación y movimientos» (04.03, 04.04, 04.06), §6 y el método `Aplicar` del código de
referencia. Si esta especificación lo contradice, el documento prevalece.

## Clarifications

### Session 2026-10-27

- Q: ¿Cómo se registra la recepción cuando el destino es una tienda? → A: Igual que cualquier destino:
  Recepción 50 y Entrega 51. No se registra ningún pedido; la trazabilidad del envío queda
  en el documento del módulo (números de recepción y entrega).
- Q: ¿Cómo va al egreso una materia prima que viene como normal y como gasto? → A: Son el mismo artículo
  (verificado: sandía de Los altos, IdItemMP 443). En el egreso van como una sola línea con la suma de
  cantidades (0.01657 + 0.01657 = 0.03314) al mismo costo. La vista previa conserva las dos líneas.
- Q: Si el borrador se creó otro día y se aplica hoy, ¿qué fecha llevan los movimientos? → A: La fecha
  y hora de Guatemala del momento de aplicar (la misma que la fecha de aplicación del documento); el
  documento conserva su fecha de creación.
- Q: ¿El destino debe ser obligatorio al aplicar? → A: Sí. Siempre hay egreso e ingreso Ensamble POS en
  la cafetería, y además la Entrega de Producto (egreso de los ítems en la cafetería) y la Recepción de
  Producto (ingreso en la bodega seleccionada). Un documento sin destino no se aplica. Decisión del
  usuario, ya reflejada en el documento de referencia (§«Entrega 51 / Recepción 50»).
- Q: Si entre la vista previa y la aplicación cambian costos, fórmulas o existencias, ¿qué hace el
  sistema? → A: Toma las fórmulas, costos y existencias del momento de aplicar. Si aplica, devuelve lo que
  se registró; si falta existencia, rechaza y devuelve las materias primas con faltante. La pantalla
  recalcula y las marca después (fuera de esta feature).
- Q: Cuando dos documentos distintos de la misma cafetería se aplican al mismo tiempo, ¿cómo se evita que
  ambos consuman la misma existencia? → A: Bloqueo de filas: dentro de la transacción se leen las
  existencias de los artículos involucrados con bloqueo de actualización retenido hasta el final
  (constitución XIII), siempre en el mismo orden (bodega, artículo). El segundo espera, revalida con el
  saldo nuevo y aplica o rechaza por faltante; documentos sin artículos en común no se esperan.
- Q: ¿Qué reglas debe cumplir el registro de los movimientos? → A: Según §«Aclaraciones para escribir los
  movimientos» del documento: costo 0.00000 es válido en ingreso, entrega y recepción (ítems sin fórmula
  con costo de catálogo 0); se rechaza cantidad ≤ 0. El usuario del movimiento es el Id de usuario de
  Mix3 de la sesión (identificador único, no entero). Los cuatro movimientos llevan «Documento {número} ·
  {observación final}»; el egreso no usa «Ensamble Ingreso: Movimiento No. …» del código actual.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Aplicar un documento con existencias suficientes (Priority: P1)

El cajero aplica un documento en borrador. El sistema recalcula, verifica existencias y cuadre, y en una
sola operación descuenta las materias primas, ingresa los ítems ensamblados, liga ambos movimientos como
un ensamble y deja el documento aplicado.

**Why this priority**: es el objetivo del módulo: que el consumo de la cafetería quede en el inventario.

**Independent Test**: aplicar el 1052 en Cafeteria Esperanza con destino GTH y verificar el egreso, el
ingreso, el ensamble, sus totales y las existencias de materias primas.

**Acceptance Scenarios**:

1. **Given** el 1052 en borrador en Cafeteria Esperanza con destino GTH, **When** se aplica, **Then** se
   crean un egreso Ensamble POS de 14 líneas con costo total 90.27025 y precio total 20.53600, y un
   ingreso Ensamble POS de 10 líneas con costo total 90.27024 y precio total 400.00000, ligados en un
   ensamble.
2. **Given** el mismo caso, **When** se revisan las existencias de la cafetería, **Then** cada materia
   prima bajó lo indicado por el documento (p. ej. Pan Q0.50 de 50.00000 a 26.00000, pechuga de 2.90000 a
   1.68140).
3. **Given** el mismo caso, **When** se revisa el documento, **Then** queda Aplicado, con fecha de
   aplicación y los números del egreso, el ingreso y el ensamble, y en solo lectura.
4. **Given** el mismo caso, **When** se revisan las observaciones de los movimientos, **Then** dicen
   «Documento 1052 · Consumo Personal - Almuerzo personal turno mañana» (o «Documento 1052» si la
   observación final está vacía).
5. **Given** el mismo caso, **When** se revisan las líneas del ingreso, **Then** los ítems con fórmula
   llevan su costo formulado (Pollo 9.19548, Chuleta 8.99391, …) y precio de catálogo; los sin fórmula,
   costo y precio de catálogo.

---

### User Story 2 - Enviar los ítems a la bodega destino (Priority: P1)

Además del egreso y el ingreso, siempre se registra la entrega desde la cafetería y la recepción en el
destino con las mismas líneas del ingreso. El destino es obligatorio.

**Why this priority**: es como los ítems llegan a quien los consume (04.06).

**Independent Test**: aplicar el 1052 con destino GTH y verificar los cuatro movimientos y las
existencias en ambas bodegas.

**Acceptance Scenarios**:

1. **Given** el 1052 con destino GTH, **When** se aplica, **Then** además del egreso y el ingreso se
   crean una Recepción de Producto en GTH (origen Cafeteria Esperanza) y una Entrega de Producto en
   Cafeteria Esperanza (destino GTH), cada una de 10 líneas con costo total 90.27024 y precio total
   400.00000, con las mismas cantidades, precios y costos del ingreso.
2. **Given** el mismo caso, **When** se revisan existencias, **Then** en Cafeteria Esperanza los 10
   ítems quedan en 0.00000 (ingreso + entrega) y en GTH suben su cantidad.
3. **Given** un destino que es una tienda, **When** se aplica, **Then** el flujo es el mismo
   (Recepción y Entrega) y no se registra ningún pedido; el documento guarda los números de recepción y
   entrega.
4. **Given** un documento sin destino, **When** se aplica, **Then** se rechaza («El documento debe tener
   un destino») y no se escribe nada.

---

### User Story 3 - No aplicar cuando no se puede (Priority: P1)

Con cualquier faltante, error de configuración o descuadre, el sistema rechaza la aplicación y no escribe
nada.

**Why this priority**: un consumo aplicado sin existencias o con costos erróneos descuadra el inventario.

**Independent Test**: aplicar el 1052 en Cafeteria Parque Central y verificar que no hay cambios.

**Acceptance Scenarios**:

1. **Given** el 1052 en Cafeteria Parque Central, **When** se aplica, **Then** se rechaza con «faltan
   24.00000 Pan Q0.50» (la respuesta lista Pan Q0.50: requerido 24.00000, existencia 0.00000, faltante
   24.00000) y no se crea ningún movimiento, no cambia ninguna existencia y el documento sigue
   en borrador.
2. **Given** un documento con un ítem en error de configuración o con un cuadre fallido, **When** se
   aplica, **Then** se rechaza con su motivo y no se escribe nada.
3. **Given** un documento sin renglones, **When** se aplica, **Then** se rechaza.

---

### User Story 4 - Aplicación única aun con solicitudes simultáneas (Priority: P1)

Si el mismo documento se aplica dos veces (seguidas o al mismo tiempo), solo una aplicación tiene efecto.

**Why this priority**: duplicar movimientos descuadra existencias y costos.

**Independent Test**: aplicar dos veces en paralelo y verificar un solo juego de movimientos.

**Acceptance Scenarios**:

1. **Given** un documento aplicado, **When** se aplica de nuevo, **Then** se rechaza («El documento ya fue
   aplicado») sin escribir nada.
2. **Given** dos solicitudes simultáneas de aplicar el mismo documento, **When** terminan, **Then** una
   tiene éxito y la otra se rechaza; existe un solo egreso, un solo ingreso y un solo ensamble.
3. **Given** dos documentos distintos de la misma cafetería que consumen la misma materia prima,
   **When** se aplican al mismo tiempo, **Then** las existencias finales reflejan ambos consumos y ninguno
   se aplica si la suma deja faltante en la revalidación.

---

### User Story 5 - Seguridad (Priority: P1)

Solo usuarios con sesión válida y sobre documentos de sus bodegas permitidas pueden aplicar.

**Acceptance Scenarios**:

1. **Given** un usuario sin sesión, **When** aplica, **Then** se rechaza.
2. **Given** un documento de una bodega no permitida para el usuario, **When** lo aplica, **Then** recibe
   «no encontrado» y no se escribe nada.

---

### Edge Cases

- Una materia prima viene como normal y como gasto en el cálculo (sandía de Los altos en el 1053): en el
  egreso es una sola línea con la suma de cantidades (0.03314) al mismo costo; su monto es
  A5(0.03314 × 18.94743) = 0.62792.
- Una existencia queda negativa al aplicar (posible en ítems por la entrega o por redondeo): se registra
  en la bitácora de existencias negativas con el movimiento, el artículo, la bodega y el saldo.
- El artículo no tiene fila de existencia en la bodega: se crea con la cantidad del movimiento.
- El destino no existe, deja de estar dado de alta, ya no es un tipo permitido o es la misma cafetería al
  aplicar: se rechaza.
- Un ítem sin fórmula con costo de catálogo 0.00000 (los 4 del 1052): su línea en ingreso, entrega y
  recepción va con costo 0.00000 y no se rechaza.
- Falla cualquier escritura a mitad de la aplicación: no queda nada escrito (todo o nada).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Al aplicar, el sistema MUST recalcular el documento con el cálculo de la feature 001 y
  revalidar existencias dentro de la misma operación de escritura, de forma que nadie más pueda cambiar
  esas existencias hasta terminar. Las existencias de todos los artículos que el documento mueve (en la
  cafetería y en el destino) MUST bloquearse al leerlas, en orden de bodega y artículo; otra aplicación
  que comparta artículos espera y revalida con el saldo resultante.
- **FR-002**: Con cualquier faltante, ítem en error de configuración o cuadre fallido, el sistema MUST
  rechazar la aplicación con sus motivos y MUST NOT escribir nada.
- **FR-003**: El sistema MUST crear un egreso Ensamble POS en la cafetería con todas las materias primas
  consolidadas (cantidad, costo y precio de catálogo) y descontar sus existencias. Las líneas normal y
  gasto de un mismo artículo MUST registrarse como una sola línea con la suma de cantidades al mismo
  costo (un artículo por línea del egreso).
- **FR-004**: El sistema MUST crear un ingreso Ensamble POS en la cafetería con todos los ítems (con
  fórmula a costo formulado, sin fórmula a costo de catálogo; precio de catálogo) y sumar sus
  existencias.
- **FR-005**: El egreso y el ingreso MUST quedar ligados como un ensamble.
- **FR-006**: El destino MUST ser obligatorio: un documento sin destino se rechaza sin escribir nada. El
  sistema MUST crear una Recepción de Producto en el destino (origen: la cafetería) y una Entrega de
  Producto en la cafetería (destino: el destino), con las mismas líneas, cantidades, precios y costos del
  ingreso, moviendo existencias en ambas bodegas. El flujo es el mismo para cualquier tipo de destino,
  incluidas las tiendas; no se registra ningún pedido.
- **FR-007**: La observación de los cuatro movimientos (egreso, ingreso, recepción y entrega) MUST ser
  «Documento {número} · {observación final}», o «Documento {número}» si la observación final está vacía.
  El egreso MUST NOT usar el texto «Ensamble Ingreso: Movimiento No. …» del sistema actual.
- **FR-008**: Los totales de costo y precio de cada movimiento MUST ser la suma de los montos de sus líneas
  redondeados a 5 decimales en cada paso.
- **FR-009**: Si una existencia queda negativa, el sistema MUST registrarla en la bitácora de existencias
  negativas.
- **FR-010**: Al terminar, el documento MUST quedar Aplicado con la fecha de aplicación (hora de
  Guatemala) y los números de egreso, ingreso, ensamble, recepción y entrega. Todos los
  movimientos MUST llevar esa misma fecha de aplicación, aunque el borrador sea de otro día; la fecha de
  creación del documento no cambia.
- **FR-011**: Una aplicación MUST ocurrir una sola vez: un documento ya aplicado, o una segunda solicitud
  concurrente, se rechaza sin escribir nada.
- **FR-012**: Todo lo anterior MUST ocurrir en una sola operación atómica: o se escribe todo o nada.
- **FR-013**: El sistema MUST exigir sesión válida y tratar como inexistente un documento cuya bodega no
  está permitida para el usuario; MUST revalidar el destino (dado de alta y tipo permitido).
- **FR-014**: Los tipos de movimiento (Ensamble POS ingreso y egreso, Recepción y Entrega de Producto)
  MUST tomarse de la configuración del sistema; el usuario no los elige.
- **FR-015**: Al aplicar con éxito, la respuesta MUST incluir lo registrado: números de egreso, ingreso,
  ensamble, recepción y entrega, sus totales de costo y precio, y la fecha de aplicación. Al rechazar por
  faltante, la respuesta MUST listar cada materia prima con faltante (artículo, requerido, existencia y
  faltante); no incluye una vista previa completa, que la pantalla vuelve a pedir por su cuenta.
- **FR-016**: Cada línea de movimiento MUST tener cantidad mayor que 0; un costo o precio de 0.00000 MUST
  aceptarse (ítems sin fórmula con costo de catálogo 0).
- **FR-017**: El usuario de cada movimiento MUST ser el Id de usuario de Mix3 de la sesión (identificador
  único, el mismo que guarda el documento), nunca un valor enviado por el cliente.

### Key Entities

- **Movimiento de inventario**: tipo, bodega, entidad relacionada, fecha, usuario, observación, totales de
  costo y precio; tiene líneas (artículo, cantidad, precio, costo).
- **Ensamble**: liga un egreso y un ingreso Ensamble POS.
- **Existencia**: cantidad de un artículo en una bodega.
- **Bitácora de existencias negativas**: movimiento, artículo, bodega, saldo y fecha.
- **Documento de consumo** (002): pasa de borrador a aplicado y guarda los números de sus movimientos.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El 1052 con destino GTH produce exactamente: egreso 14 líneas / 90.27025 / 20.53600;
  ingreso, recepción y entrega 10 líneas / 90.27024 / 400.00000 cada uno; un ensamble.
- **SC-002**: Las existencias finales de Cafeteria Esperanza coinciden con la tabla «Existencias» del
  documento de referencia (columna «Después») y los 10 ítems quedan en 0.00000; en GTH los 10 ítems suben
  su cantidad.
- **SC-003**: El 100 % de las aplicaciones rechazadas (faltante, error de configuración, descuadre,
  sin destino, documento aplicado, seguridad) dejan la base de datos sin cambios.
- **SC-004**: En 100 aplicaciones concurrentes del mismo documento, exactamente una tiene éxito.
- **SC-005**: Aplicar un documento de hasta 20 renglones toma menos de 3 segundos.

## Assumptions

- Los tipos de movimiento son 23 (Ensamble POS Egreso), 22 (Ensamble POS Ingreso), 50 (Recepción de
  Producto) y 51 (Entrega de Producto), tomados de la configuración.
- La entrega (51) se registra directamente junto con la recepción (50), como el método `Aplicar` y el SQL
  del documento; el documento también menciona que el sistema actual crea la 51 como contraparte de la
  50, pero este servicio no usa ese componente.
- Las fórmulas, costos y existencias son los vigentes al aplicar; si cambiaron desde la vista previa, manda
  el recálculo al aplicar y no se compara con lo que vio el cliente.
- El precio del egreso es el precio de catálogo de cada materia prima (tocino 19.00000, Pan Q0.50
  0.50000, cebolla 3.50000, arroz 5.00000, el resto 0.00000, en el 1052).
- Las existencias se leen con bloqueo dentro de la operación (constitución XIII), aunque el código de
  referencia no lo muestra. No hay reintento automático: si la base de datos cancela una aplicación por
  interbloqueo, se devuelve error y nada queda escrito.
- El destino obligatorio se exige al aplicar; la captura (002) puede seguir guardando borradores sin
  destino, que no se podrán aplicar hasta que lo tengan (documento de referencia §«Entrega 51 /
  Recepción 50»).
- Al unir normal y gasto en el egreso, el total del egreso se calcula sobre sus líneas; puede diferir
  del total de materias primas del cálculo en el último decimal por redondeo (en el 1053 no difiere:
  0.31396 + 0.31396 = 0.62792).
- En las pruebas, la Limonada cardamomo usa el precio sintético 3.00000 de la 001 (decisión del usuario): el
  precio total del ingreso, la recepción y la entrega del 1052 es 418.00000 en las pruebas y 400.00000 en el
  documento (Limonada a 0.00000). Costos y egreso no cambian.
- Un usuario sin bodegas asignadas ve todas las cafeterías, porque así responde `Gen_BusquedaBodegas`
  (comportamiento del SP de Mix3, aceptado por el usuario); la 004 no lo restringe.
