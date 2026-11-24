# Feature Specification: Cálculo de materias primas y costos del documento de consumo

**Feature Branch**: `001-calculo-materias-primas`

**Created**: 2026-10-26

**Status**: Draft

**Input**: User description: "Cálculo de materias primas y costos de un documento de consumo de
cafetería: ítems a ensamblar por renglón y opción, materias primas de fórmulas autorizadas,
consolidación, costo unitario formulado, regla de 5 decimales, cuadre con tolerancia, validación de
existencias y bloqueo por faltantes. Casos: documento 1052 en Cafetería Esperanza y en Cafetería
Parque Central, documento 1053 y redondeo del aceite de la Chuleta."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md`, secciones «Regla de 5 decimales»,
«Regla de cuadre», «1 · Configuración real», «Vista previa de materias primas» y «3 · Cálculo de
materias primas». Si esta especificación lo contradice, el documento prevalece.

## Clarifications

### Session 2026-10-26

- Q: ¿Cuántas opciones se pueden elegir de cada tipo de opción en un renglón? → A: Cero o una por
  tipo (selector que empieza en «(ninguna)», 02.06); un mismo artículo elegido en dos tipos distintos
  se suma. (Regla trasladada a la feature 002 en la sesión siguiente.)
- Q: ¿La vista previa durante la captura (02.07, 02.08) entra en esta feature? → A: No; es la
  próxima feature. Este cálculo debe poder reutilizarse tal cual por ella.

### Session 2026-10-26 (post-análisis)

- Q: ¿Qué recibe el cálculo? → A: Una lista de ítems (artículo, cantidad) ya armada, que suma por
  artículo. La conversión de renglón a ítems (plato + opciones elegidas × cantidad) y la regla de una
  opción por tipo pertenecen a la feature 002.
- Q: ¿Quién valida rol y bodega? → A: Las features 002, 003, 004 y 005, que exponen endpoints; esta
  feature no expone endpoints.
- Q: ¿Cuándo un ítem es «sin fórmula»? → A: Cuando no conserva ningún insumo después de omitir líneas
  en cantidad 0 e insumos sin control de existencias, aunque tenga fórmula autorizada.
- Q: ¿De dónde salen precio y costo de cada ítem? → A: Precio siempre de catálogo; costo formulado si
  tiene insumos, de catálogo si no.
- Q: ¿Qué pasa si un artículo tiene más de una fórmula autorizada? → A: El ítem se marca como error de
  configuración y el documento no es aplicable; nunca se suman líneas de dos fórmulas.
- Q: ¿Cómo se mide SC-006? → A: Manualmente contra la BD `MIXJulio`, fuera de la integración continua.
- Q: ¿Qué hace el resultado con un ítem con error de configuración y con el resto del documento? →
  A: El ítem aparece marcado, sin insumos, costo 0.00000 y precio de catálogo; no aporta materias
  primas ni entra al cuadre ni a la validación de existencias. El resto se calcula normal y el
  veredicto es no aplicable con el motivo «el artículo {Nombre} tiene {N} fórmulas autorizadas».
- Q: ¿Qué pasa si un insumo de la fórmula no indica si controla existencias (sin tipo de artículo)? →
  A: El ítem se marca como error de configuración, igual que la fórmula múltiple, con el motivo
  «el artículo {Nombre} tiene el insumo {Insumo} sin tipo de artículo».

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Calcular ítems, materias primas y costos (Priority: P1)

A partir de los ítems de un documento de consumo (cada plato fuerte y cada opción servida con su
cantidad, ya armados por la captura) y su bodega, el sistema entrega el cálculo completo: los ítems a
ensamblar con su cantidad, costo unitario y precio, las materias primas consolidadas con cantidad,
costo y monto, y los totales, todo con 5 decimales.

**Why this priority**: es el núcleo del módulo; la captura, la vista previa, la aplicación y la
consulta dependen de este cálculo.

**Independent Test**: se calcula la lista de ítems del documento 1052 de Cafetería Esperanza con las
fórmulas, costos y existencias del documento de referencia y se compara cada cifra.

**Acceptance Scenarios**:

1. **Given** la lista de ítems del documento 1052 de Cafetería Esperanza, tal como la arma la captura
   a partir de R1 Pollo a la Plancha × 4 con Porción ensalada mixta, Limonada cardamomo y Pan con ajo;
   R2 Pollo a la Plancha × 2 con Porción ensalada mixta, Jugo Papaya y Pan sin mantequilla;
   R3 Chuleta Cerdo Salsa Champiñón × 2 con Arroz, Ensalada mixta, Limonada cardamomo, Pan con ajo y
   Pan con mantequilla,
   **When** se calcula,
   **Then** resultan 10 ítems sumados por artículo: 6 con fórmula (Pollo a la Plancha 6, Chuleta 2,
   Porción ensalada mixta 6, Arroz 2, Limonada cardamomo 6, Pan con ajo 6) y 4 sin fórmula
   (Jugo Papaya 2, Pan sin mantequilla 2, Ensalada mixta 2, Pan con mantequilla 2).
2. **Given** el mismo documento, **When** se calcula, **Then** los costos unitarios formulados son:
   Pollo a la Plancha 9.19548, Chuleta 8.99391, Limonada cardamomo 1.76470,
   Porción ensalada mixta 0.53285, Pan con ajo 0.40656 y Arroz 0.44244.
3. **Given** el mismo documento, **When** se calcula, **Then** se consolidan en 14 materias primas con
   las cantidades, costos y montos de la tabla «Materias primas consolidadas y existencias» del
   documento de referencia (p. ej. Pan Q0.50 24.00000 = 12.00000 del Pollo + 12.00000 del Pan con ajo)
   y el total de materias primas es 90.27025.
4. **Given** el mismo documento, **When** se calcula, **Then** los ítems sin fórmula entran a su costo
   y precio de catálogo (0.00000 en este caso) y no aportan materias primas, y todos los ítems llevan
   su precio de catálogo.
5. **Given** la fórmula de la Chuleta para 2 unidades, **When** el sistema de formulación entrega
   0.004976 galones de aceite girasol, **Then** la cantidad se registra como 0.00498.

---

### User Story 2 - Validar existencias y bloquear documentos con faltantes (Priority: P1)

Con el cálculo hecho, el sistema compara cada materia prima consolidada contra la existencia de la
bodega del documento e indica qué falta y cuánto. Con cualquier faltante, el documento no se puede
aplicar.

**Why this priority**: aplicar sin existencias deja el inventario en negativo; impedirlo es tan
crítico como calcular bien.

**Independent Test**: se calcula el documento 1052 en Cafetería Parque Central y el 1053 en
Cafetería Esperanza y se verifica el faltante exacto y el veredicto «no aplicable».

**Acceptance Scenarios**:

1. **Given** el documento 1052 en Cafetería Esperanza, **When** se validan existencias, **Then** las
   14 materias primas alcanzan y el documento es aplicable.
2. **Given** el documento 1052 en Cafetería Parque Central (existencia de Pan Q0.50 = 0.00000),
   **When** se validan existencias, **Then** el resultado indica «faltan 24.00000 Pan Q0.50», las
   otras 13 materias primas alcanzan y el documento no es aplicable.
3. **Given** la lista de ítems del documento 1053 de Cafetería Esperanza (Típico × 3, Los altos × 2,
   Cordon Bleu × 2 con las opciones de la sección «Vista previa» del documento de referencia),
   **When** se calcula, **Then** resultan 13 ítems con fórmula y 2 sin fórmula (Huevos revueltos,
   Pan sin mantequilla), 23 líneas de materias primas incluyendo «sandía» y «sandía (Gasto)», total
   87.20401 y un único faltante: frijol colorado, faltan 3.62525 (requerido 0.37500, existencia
   −3.25025).

---

### User Story 3 - Verificar el cuadre del cálculo (Priority: P2)

El sistema comprueba que el total de materias primas coincide con la suma de los montos de los ítems
con fórmula, con una tolerancia de 0.00001 por ítem con fórmula. Si no cuadra, el cálculo se
considera erróneo y el documento no se puede aplicar.

**Why this priority**: protege contra errores de cálculo que pasarían desapercibidos; depende de
que el cálculo (P1) exista.

**Independent Test**: se calcula el documento 1052 y se verifica la diferencia y la tolerancia.

**Acceptance Scenarios**:

1. **Given** el documento 1052, **When** se verifica el cuadre, **Then** materias primas 90.27025,
   ítems con fórmula 90.27024, diferencia 0.00001, tolerancia 0.00006 (6 ítems) y cuadra.
2. **Given** el documento 1053, **When** se verifica el cuadre, **Then** materias primas 87.20401,
   ítems con fórmula 87.20404 (cifra derivada; la suma del detalle por ítem publicada es 87.20402),
   diferencia 0.00003, tolerancia 0.00013 (13 ítems con fórmula) y cuadra.
3. **Given** un cálculo cuya diferencia formulada supera la tolerancia, **When** se verifica,
   **Then** se reporta un error de cálculo y el documento no es aplicable.
4. **Given** ítems sin fórmula con costo de catálogo mayor que cero, **When** se verifica el cuadre,
   **Then** su monto no entra en la comparación.

---

### Edge Cases

- El mismo artículo aparece varias veces en la lista de ítems: se suma en un único ítem
  (p. ej. Café Termo 5.00000 = 3 + 2 en el documento 1053).
- Dos artículos con nombre parecido son ítems distintos si son artículos distintos (Porción ensalada
  mixta, con fórmula, y Ensalada mixta, sin fórmula, en el documento 1052).
- La fórmula entrega líneas con cantidad 0.00000 (p. ej. ajo, Pan Q0.50 de Los altos, pr sandía
  decoración): se omiten.
- La fórmula incluye insumos sin control de existencias (p. ej. `01BATCH`, agua): se omiten por
  completo, sin cantidad, monto ni validación.
- Todas las líneas de la fórmula de un ítem se omiten: el ítem queda «sin fórmula» y entra a costo y
  precio de catálogo, fuera del cuadre.
- Un artículo tiene más de una fórmula autorizada: el ítem se marca como error de configuración (sin
  insumos, costo 0.00000, fuera del cuadre y de existencias), el resto se calcula y el documento no es
  aplicable.
- Un insumo no indica si controla existencias (artículo sin tipo): el ítem se marca como error de
  configuración y el documento no es aplicable (FR-016).
- La misma materia prima viene como normal y como gasto: son dos líneas distintas en el resultado,
  pero la existencia se compara contra la suma de ambas y el faltante se informa una sola vez.
- La existencia es negativa: el faltante es cantidad requerida − existencia (frijol colorado:
  0.37500 − (−3.25025) = 3.62525).
- Un artículo sin registro de existencia en la bodega: se considera existencia 0.00000.
- Un ítem sin fórmula con costo de catálogo distinto de cero: entra con ese costo; el total de ítems
  queda por encima del de materias primas sin afectar el cuadre.
- Lista de ítems vacía, o ítem con cantidad cero o negativa: se rechaza antes de calcular.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El sistema MUST recibir una lista de ítems (artículo, cantidad) ya armada y sumar las
  cantidades por artículo. La conversión de renglón a ítems no forma parte de esta feature (002).
- **FR-003**: Para cada ítem con fórmula autorizada, el sistema MUST obtener sus materias primas para
  la cantidad total del ítem tal como las entrega el sistema de formulación existente, que ya resuelve
  rendimiento y conversión de unidades; el cálculo MUST NOT reimplementar ese escalado.
- **FR-004**: El sistema MUST omitir las líneas de fórmula con cantidad 0 y los insumos sin control de
  existencias.
- **FR-005**: Un ítem es «sin fórmula» si no conserva ningún insumo después de aplicar FR-004, aunque
  tenga fórmula autorizada. MUST entrar al resultado a su costo y precio de catálogo, sin materias
  primas y fuera del cuadre.
- **FR-006**: El sistema MUST aplicar la regla de 5 decimales, redondeando en cada paso con la mitad
  alejándose del cero:
  1. cantidad de cada insumo entregada por la fórmula → 5 decimales;
  2. monto de cada insumo = redondeo(cantidad × costo);
  3. costo unitario formulado = redondeo(Σ montos de sus insumos ÷ cantidad del ítem);
  4. monto de cada ítem = redondeo(cantidad × costo unitario);
  5. cantidad consolidada = suma de cantidades ya redondeadas; su monto = redondeo(cantidad × costo).
- **FR-007**: El sistema MUST consolidar las materias primas repetidas en una línea por artículo y por
  condición de gasto: un mismo artículo que viene como normal y como gasto produce dos líneas.
- **FR-008**: El sistema MUST entregar también el detalle por ítem: cada ítem con sus materias primas,
  cantidad, costo, monto y costo unitario; los ítems sin fórmula aparecen con 0 materias primas.
- **FR-009**: El sistema MUST validar la existencia de cada materia prima en la bodega indicada,
  comparando la suma de las líneas normal y gasto del mismo artículo, e informar por cada una que no
  alcance el artículo y el faltante = cantidad requerida − existencia (la existencia puede ser
  negativa; sin registro cuenta como 0).
- **FR-010**: El sistema MUST verificar el cuadre: |total de materias primas − Σ montos de ítems con
  fórmula| ≤ 0.00001 × número de ítems con fórmula. Los ítems sin fórmula quedan fuera del cuadre.
  Si no cuadra, MUST reportarse como error de cálculo.
- **FR-011**: El documento MUST considerarse no aplicable si hay cualquier faltante, si el cuadre
  falla o si algún ítem tiene error de configuración (FR-015, FR-016); el veredicto MUST incluir los motivos.
- **FR-012**: El cálculo MUST ser determinista y no modificar existencias, costos ni el documento.
- **FR-014**: El precio de todo ítem MUST ser su precio de catálogo. El costo unitario MUST ser el
  formulado si el ítem conserva insumos, o el de catálogo si es «sin fórmula» (salvo error de
  configuración, FR-015).
- **FR-015**: Si un artículo tiene más de una fórmula autorizada, el sistema MUST marcar ese ítem como
  error de configuración y MUST NOT usar ninguna de sus fórmulas: el ítem queda sin insumos, con costo
  0.00000 y precio de catálogo, fuera de la consolidación, del cuadre y de la validación de
  existencias. El resto del documento se calcula normalmente y el veredicto incluye el motivo
  «el artículo {Nombre} tiene {N} fórmulas autorizadas».
- **FR-016**: Si un insumo con cantidad distinta de 0 no indica si controla existencias, el sistema
  MUST marcar el ítem como error de configuración con el mismo tratamiento de FR-015 y el motivo
  «el artículo {Nombre} tiene el insumo {Insumo} sin tipo de artículo». Un insumo sin nombre se
  identifica como «Artículo {Id}».

*FR-002 y FR-013 se retiraron de esta feature (ver Clarifications); los identificadores no se
reutilizan.*

### Key Entities

- **Ítem solicitado**: artículo y cantidad que recibe el cálculo; puede repetirse y se suma.
- **Ítem a ensamblar**: artículo con cantidad sumada, indicador «sin fórmula» o «error de
  configuración», costo unitario (formulado o de catálogo), precio de catálogo y monto.
- **Línea de insumo**: materia prima de la fórmula de un ítem, con cantidad, costo, monto y si es gasto.
- **Materia prima consolidada**: artículo + condición de gasto, con cantidad total, costo, monto,
  existencia en la bodega y faltante.
- **Resultado del cálculo**: ítems, detalle por ítem, materias primas consolidadas, totales, cuadre
  (diferencia y tolerancia), faltantes, errores de configuración y veredicto aplicable / no aplicable
  con motivos.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El documento 1052 en Cafetería Esperanza reproduce exactamente las cifras del documento
  de referencia: 10 ítems (6 con fórmula, 4 sin fórmula), 14 materias primas, total 90.27025, ítems con
  fórmula 90.27024, diferencia 0.00001, tolerancia 0.00006, sin faltantes, y los 6 costos unitarios.
- **SC-002**: El documento 1052 en Cafetería Parque Central es no aplicable con exactamente un
  faltante: 24.00000 Pan Q0.50.
- **SC-003**: El documento 1053 produce 13 ítems con fórmula y 2 sin fórmula, 23 líneas de materias
  primas, total 87.20401 y un único faltante de 3.62525 de frijol colorado.
- **SC-004**: El 100 % de las cifras del cálculo coinciden al 5.º decimal con el documento de
  referencia; ninguna difiere ni en el último decimal.
- **SC-005**: Ningún documento con faltantes, cuadre fallido o error de configuración resulta
  aplicable (0 %).
- **SC-006**: El cálculo de un documento de hasta 20 renglones se entrega en menos de 2 segundos,
  medido manualmente contra la BD `MIXJulio` (no forma parte de la integración continua).

## Assumptions

- Alcance: el cálculo sobre una lista de ítems ya armada y su veredicto. La conversión de renglones
  y la regla de una opción por tipo (002), la vista previa durante la captura (003), la aplicación con
  sus movimientos y la consulta son features separadas que reutilizan este cálculo sin duplicar reglas.
- Esta feature no expone endpoints; la validación de rol y bodega la hacen las features 002, 003, 004
  y 005.
- Las fórmulas, costos, catálogo y existencias son los reales de Mix3 descritos en el documento de
  referencia (consulta del 26 oct 2026); el cálculo los lee sin modificarlos.
- El cálculo no envía la entidad solicitante a `Pro_ObtenerFormulacion`, igual que el documento de
  referencia. Pendiente de confirmar con negocio si aplica la exclusión de insumos estándar para
  cafeterías.
- El costo de cada materia prima es el costo vigente que entrega el sistema de formulación.
- El faltante de un artículo con líneas normal y gasto se informa una sola vez, sobre la suma.
- El total formulado del documento 1053 (87.20404) es una cifra derivada aplicando las reglas del
  documento, que solo publica la suma por ítem (87.20402).
- La validación de existencias de este cálculo es informativa; al aplicar, la feature de aplicación
  la repite dentro de su transacción.
