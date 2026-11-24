# Feature Specification: Unidad de medida y código de artículo en vista previa y materias primas descargadas

**Feature Branch**: `007-unidad-codigo-articulo`

**Created**: 2026-10-28

**Status**: Draft

**Input**: User description: "Unidad de medida y código de artículo en vista previa y materias primas descargadas
(correcciones de criterios de aceptación 03.03 y 05.03). Solo se agregan datos de lectura; no cambia ningún cálculo.
Fuera de alcance: total de unidades (02.04, lo suma el front) e ítems sin fórmula (05.02, se quedan como están)."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` §3 (Paso 3, vista previa) y §5 (05.03). Criterios de
aceptación de Notion 03.03 («respeta la unidad de medida…», interpretado por el usuario como mostrarla en la vista
previa) y 05.03 («código, descripción, cantidad y unidad de medida»).

**Nota de cifras**: el total 87.20401 de la vista previa corresponde al documento **1053** con el renglón R3 Cordon
Bleu × 2.00000 (documento de referencia, líneas 397 y 464), no al 1052. El 1052 se usa para las materias primas
descargadas (14 líneas, 90.27025).

## Clarifications

### Session 2026-10-28

- Q: ¿De dónde sale la unidad de medida? → A (final, en `/speckit-plan`): la **unidad por defecto del artículo**
  (la de inventario y costo), en todas las vistas: acumulado, por ítem y descargadas. `Pro_ObtenerFormulacion` ya
  convierte la receta a esa unidad con `Gen_Multiplos` (p. ej. 0.05 oz de lechuga de la ensalada → 0.003125 lb), así
  que la cantidad mostrada siempre está en la unidad por defecto; la de la receta no se muestra. Coincide con la
  columna «UM» del documento (libra, galón, litro, unidad). Reemplaza la respuesta anterior «de la línea de fórmula».
- Q: ¿Se muestra el nombre, la abreviatura o ambos? → A: El nombre de la unidad (p. ej. «libra»), un solo dato, de
  `Gen_UnidadMedida` (indicado por el usuario).
- Q: ¿Qué código del artículo se muestra en las materias primas descargadas? → A: El IdArticulo, que la respuesta ya
  trae; no se agrega un código nuevo.
- La unidad va en el acumulado **y** en el detalle por ítem de la vista previa: el documento muestra la columna «UM» en
  ambas vistas (no se preguntó; lo define el documento).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Unidad de medida en la vista previa (Priority: P1)

Antes de aplicar, el cajero ve en la vista previa la unidad de cada materia prima (libra, unidad, galón…), para
interpretar bien las cantidades que se van a descargar.

**Why this priority**: sin la unidad, una cantidad como 1.25000 es ambigua (criterio 03.03).

**Independent Test**: la vista previa del 1053 con el renglón R3 muestra la unidad en cada materia prima del acumulado
y en cada insumo del detalle por ítem, con las mismas cifras que antes.

**Acceptance Scenarios**:

1. **Given** el documento 1053 con el renglón R3 Cordon Bleu × 2.00000, **When** se pide la vista previa, **Then** cada
   materia prima del acumulado trae su unidad de medida y el total sigue en 87.20401 (56.39063 + 30.81338).
2. **Given** la misma vista previa, **When** se revisa el detalle por ítem, **Then** cada insumo trae su unidad de
   medida y la suma por ítem sigue en 87.20402.

---

### User Story 2 - Unidad en las materias primas descargadas (Priority: P1)

Al revisar un documento aplicado, el supervisor ve el código (IdArticulo) y la unidad de cada materia prima descargada, para
cotejarla con el movimiento de inventario en MIX3.

**Why this priority**: criterio 05.03 (código, descripción, cantidad y unidad de medida).

**Independent Test**: las materias primas descargadas del 1052 muestran las 14 líneas con su unidad, total 90.27025.

**Acceptance Scenarios**:

1. **Given** el 1052 aplicado, **When** se abren sus materias primas descargadas, **Then** las 14 líneas traen la unidad
   por defecto del artículo, además de descripción, cantidad, costo y monto, y el total sigue en 90.27025.
2. **Given** un documento en borrador, **When** se abren sus materias primas, **Then** sigue indicando que no hay
   descarga (sin cambios).

---

### Edge Cases

- Artículo sin unidad de medida configurada: se muestra con la unidad vacía, sin error, y las cifras no cambian.

- La misma materia prima en línea normal y en línea de gasto (p. ej. la sandía): ambas líneas traen la misma unidad.
- Un insumo con unidades distintas en dos recetas (lechuga en lb y en oz): una sola unidad, la del artículo (FR-007).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: La vista previa MUST mostrar el nombre de la unidad de medida de cada materia prima del acumulado y de
  cada insumo del detalle por ítem: la unidad por defecto del artículo, en la que ya viene la cantidad (columna «UM»
  del documento).
- **FR-002**: Las materias primas descargadas MUST mostrar, en cada línea, el nombre de la unidad por defecto del
  artículo, además de los datos que ya muestran. El código del artículo es el IdArticulo que ya se devuelve.
- **FR-003**: Ningún cálculo, cantidad, costo, monto ni total MUST cambiar; todas las cifras de referencia (1052 y 1053)
  siguen iguales.
- **FR-004**: Una materia prima sin unidad de medida configurada MUST mostrarse con la unidad vacía, sin error.
- **FR-005**: Las consultas MUST seguir siendo de solo lectura.
- **FR-006**: Los datos nuevos MUST agregarse sin quitar ni renombrar los datos existentes de las respuestas, para no
  romper al cliente.
- **FR-007**: En una línea consolidada (acumulado o descargadas), la unidad MUST ser una sola: la del artículo. Un
  insumo que en distintas recetas está en unidades distintas (lechuga en lb y en oz) se muestra con la unidad del
  artículo, porque las cantidades ya llegan convertidas (1052: lechuga consolidada 0.41875 libra).

### Key Entities

- **Unidad por defecto del artículo (MIX3)**: nombre de la unidad de inventario de cada materia prima; solo lectura.
- **Línea de vista previa / línea de materia prima descargada**: gana el nombre de la unidad de medida.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El 100 % de las materias primas de la vista previa del 1053 (acumulado y por ítem) muestran unidad de
  medida, con el total en 87.20401.
- **SC-002**: Las 14 líneas de materias primas descargadas del 1052 muestran unidad de medida, con el total
  en 90.27025.
- **SC-003**: Cero cambios en cifras respecto a las pruebas existentes de las features 001, 003, 004 y 005.
- **SC-004**: Ninguna consulta escribe datos.

## Assumptions

- `Inv_MovimientoDetalle` no guarda unidad (verificado en MIXJulio); en las descargadas la unidad del artículo se lee
  del catálogo de MIX3 (research R2).
- Leer tablas de MIX3 fuera de la lista de la constitución (IX) requiere enmendarla antes (solo lectura).
- No se convierten unidades: las cantidades siguen en la unidad de la fórmula / inventario.
- El total de unidades del documento (02.04) lo calcula el front sumando las cantidades de los renglones del detalle
  (ya pedido a la sesión ensamble-front).
- Los ítems sin fórmula (05.02) mantienen el comportamiento actual (solo ingreso, sin egreso); no se marca nada nuevo.
- El cliente (Mix4Front) muestra los datos nuevos; esta feature define el servicio y el contrato.
