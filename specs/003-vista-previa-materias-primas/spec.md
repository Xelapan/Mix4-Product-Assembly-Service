# Feature Specification: Vista previa de materias primas durante la captura

**Feature Branch**: `003-vista-previa-materias-primas`

**Created**: 2026-10-27

**Status**: Draft

**Input**: User description: "Vista previa de materias primas mientras el cajero arma un renglón, sin
guardar nada: recalcula con el cálculo de la feature 001 sobre los ítems del documento más los del
renglón en captura; vistas «Acumulado» y «Por ítem», filtro «Solo faltantes», faltante visible al elegir
la opción, seguridad por rol y bodega. Criterios con el documento 1053."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` §«Vista previa de materias primas
mientras se captura» (02.06, 02.07, 02.08) y §6. Si esta especificación lo contradice, el documento
prevalece.

## Clarifications

### Session 2026-10-27

- Q: ¿Se permite la vista previa de un documento aplicado? → A: No; solo borradores (documento de
  referencia, `ObtenerBorrador`).
- Q: ¿Qué hace la vista previa al editar un renglón existente? → A: Recibe opcionalmente el renglón que
  se edita; su versión guardada se excluye de «en documento» y la editada cuenta como «este renglón».
- Q: ¿Dónde se aplica el filtro «Solo faltantes»? → A: En la pantalla; el servidor devuelve siempre
  todas las filas con su estado y la pantalla filtra.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Ver el consumo acumulado mientras se arma un renglón (Priority: P1)

Mientras el cajero elige plato, cantidad y opciones de un renglón nuevo, ve por cada materia prima lo
que ya lleva el documento, lo que agrega el renglón en captura, el total, su monto, la existencia en la
bodega y si alcanza o cuánto falta. Nada se guarda.

**Why this priority**: es lo que permite al cajero detectar un faltante en el momento de elegir la
opción y corregirla antes de guardar.

**Independent Test**: con el documento 1053 (R1 Típico × 3 y R2 Los altos × 2 guardados) y R3 Cordon
Bleu × 2 en captura, se pide la vista previa y se comparan las cifras con el documento de referencia.

**Acceptance Scenarios**:

1. **Given** el documento 1053 en Cafeteria Esperanza con R1 y R2 guardados y R3 Cordon Bleu × 2 (Arroz,
   Macedonia, Limonada cardamomo, Pan sin mantequilla) en captura, **When** se pide la vista
   «Acumulado», **Then** hay 23 líneas de materias primas, el monto de lo que ya lleva el documento es
   56.39063, lo que agrega el renglón es +30.81338 y el total es 87.20401.
2. **Given** el mismo caso, **When** se revisa el estado, **Then** hay un único faltante: frijol
   colorado, «faltan 3.62525»; las demás líneas están «ok».
3. **Given** el mismo caso, **When** se revisa Pan Q0.50, **Then** «en documento» 3.00000, «este
   renglón» 5.00000 y total 8.00000.
4. **Given** el mismo caso, **When** se revisan sandía y sandía (Gasto), **Then** son dos líneas
   distintas de 0.01657 cada una y su existencia se compara contra la suma de ambas.
5. **Given** el documento sin renglón en captura, **When** se pide la vista previa, **Then** muestra
   solo lo que ya lleva el documento y «este renglón» en 0.
6. **Given** el 1053 con R1, R2 y R3 guardados, **When** se edita R3 y se pide la vista previa con R3
   como renglón editado, **Then** «en documento» es 56.39063 (sin R3), «este renglón» +30.81338 y total
   87.20401: el renglón no se cuenta dos veces.

---

### User Story 2 - Ver el consumo por ítem (Priority: P2)

El cajero puede cambiar a la vista «Por ítem»: cada plato y cada opción con sus materias primas y su
costo unitario formulado.

**Why this priority**: explica de dónde sale cada materia prima; complementa la vista acumulada.

**Independent Test**: con el mismo caso del 1053 se pide la vista «Por ítem» y se comparan costos y
totales.

**Acceptance Scenarios**:

1. **Given** el caso del 1053 con R3 en captura, **When** se pide «Por ítem», **Then** resultan 13 ítems
   con fórmula y 2 sin fórmula, y la suma de los montos por ítem es 87.20402 (diferencia de redondeo de
   0.00001 contra el total acumulado, dentro de la tolerancia del cuadre).
2. **Given** el mismo caso, **When** se revisa Cafe Termo, **Then** aparece una sola vez con cantidad
   5.00000 (R1 × 3 + R2 × 2) y costo unitario 1.68123.
3. **Given** el mismo caso, **When** se revisan Huevos revueltos y Pan sin mantequilla, **Then**
   aparecen con 0 materias primas y la marca «solo ingreso».
4. **Given** el mismo caso, **When** se revisan los ítems del renglón en captura (Cordon Bleu, Arroz,
   Macedonia, Limonada cardamomo, Pan sin mantequilla), **Then** están marcados como «este renglón».

---

### User Story 3 - Filtrar solo faltantes (Priority: P3)

En cualquiera de las dos vistas el cajero puede ver solo lo que falta.

**Why this priority**: acelera la revisión en documentos grandes; depende de las vistas anteriores.

**Independent Test**: con el caso del 1053 se activa el filtro en ambas vistas.

**Acceptance Scenarios**:

1. **Given** el caso del 1053, **When** se filtra «Solo faltantes» en «Acumulado», **Then** queda solo
   frijol colorado con «faltan 3.62525»; los totales siguen siendo los del documento completo.
2. **Given** el caso del 1053, **When** se filtra «Solo faltantes» en «Por ítem», **Then** quedan solo
   los ítems con alguna materia prima faltante (Frijol parado con frijol colorado).

---

### User Story 4 - Seguridad y sin escrituras (Priority: P1)

La vista previa solo está disponible para usuarios con sesión válida y sobre documentos de sus
bodegas permitidas, y nunca escribe nada.

**Why this priority**: la vista previa expone costos y existencias de la bodega.

**Independent Test**: se pide la vista previa sin sesión, sobre un documento de otra bodega, y se
comprueba que la base de datos no cambia.

**Acceptance Scenarios**:

1. **Given** un usuario sin sesión válida, **When** pide la vista previa, **Then** se rechaza.
2. **Given** un cajero de Cafeteria Esperanza y un documento de Cafeteria Parque Central, **When** pide
   su vista previa, **Then** recibe «no encontrado».
3. **Given** cualquier vista previa, **When** termina, **Then** el documento, sus renglones y las
   existencias no cambiaron.

---

### Edge Cases

- El renglón en captura tiene una opción no configurada o dos opciones en un tipo: se rechaza con las
  mismas reglas de la captura (feature 002).
- El renglón en captura repite un ítem que ya está en el documento: se suma en un único ítem.
- El renglón en captura tiene todos los tipos en «(ninguna)»: aporta solo el plato fuerte.
- El documento está aplicado: la vista previa se rechaza, porque solo existe para borradores
  (`VistaPrevia` del documento de referencia usa `ObtenerBorrador`, que falla si está aplicado).
- El cajero está editando un renglón existente: la versión guardada de ese renglón se excluye de «en
  documento» y la versión editada cuenta como «este renglón».
- Un artículo con más de una fórmula autorizada o un insumo sin tipo de artículo: el ítem aparece como
  error de configuración (feature 001) y la vista lo indica.
- La existencia es negativa: el faltante es requerido − existencia (frijol colorado:
  0.37500 − (−3.25025) = 3.62525).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El sistema MUST calcular la vista previa con el mismo cálculo de la feature 001, usando
  los ítems de los renglones guardados del documento más los ítems del renglón en captura, sin
  duplicar reglas.
- **FR-002**: La vista previa MUST NOT escribir nada: ni documento, ni renglones, ni existencias.
- **FR-003**: La vista «Acumulado» MUST mostrar por materia prima (artículo y condición de gasto): lo
  que ya lleva el documento, lo que agrega el renglón en captura (total − documento), el total, el
  monto del total, la existencia y el estado («ok» o «faltan {cantidad}»), ordenada por monto
  descendente.
- **FR-004**: Los totales de «Acumulado» MUST estar en montos: monto de lo que ya lleva el documento,
  monto que agrega el renglón y monto total, con 5 decimales redondeando en cada paso.
- **FR-005**: La vista «Por ítem» MUST mostrar cada ítem una vez con su cantidad sumada, sus materias
  primas (cantidad, costo, monto) y su costo unitario; los ítems sin fórmula con 0 materias primas y la
  marca «solo ingreso»; los ítems que aporta el renglón en captura marcados como «este renglón».
- **FR-006**: El filtro «Solo faltantes» MUST aplicarse a ambas vistas sin cambiar los totales. El
  filtro es de la pantalla: el servicio MUST devolver siempre todas las filas con su estado («ok» o
  «faltan X», y en «Por ítem» si el ítem tiene alguna materia prima con faltante) para que la pantalla
  filtre sin otra solicitud.
- **FR-007**: El faltante MUST compararse por artículo sumando las líneas normal y gasto, y mostrarse
  en cuanto se elige la opción que lo provoca.
- **FR-008**: El renglón en captura MUST validarse con las mismas reglas de la captura (plato fuerte
  válido, cantidad > 0, como máximo una opción por tipo, opciones configuradas).
- **FR-009**: El sistema MUST exigir sesión válida y tratar como inexistente un documento cuya bodega
  no está entre las permitidas del usuario.
- **FR-011**: La vista previa MAY recibir el renglón guardado que se está editando; en ese caso MUST
  excluir su versión guardada de «en documento» y usar la versión editada como «este renglón».
- **FR-010**: La vista previa MUST indicar si el documento, tal como quedaría con el renglón en
  captura, sería aplicable, y sus motivos si no lo es. Guardar un renglón con faltante sigue
  permitido (feature 002); la aplicación lo bloqueará.

### Key Entities

- **Renglón en captura**: plato fuerte, cantidad y opciones elegidas que aún no se guardan.
- **Fila acumulada**: materia prima (artículo + gasto) con cantidades en documento, este renglón y
  total, monto, existencia y estado.
- **Fila por ítem**: ítem con cantidad, estado (con fórmula, sin fórmula, error de configuración),
  costo unitario, marca «este renglón» y sus insumos.
- **Vista previa**: filas acumuladas, filas por ítem, totales (documento, renglón, total), faltantes y
  veredicto de aplicable.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El caso del 1053 reproduce exactamente 56.39063, +30.81338, 87.20401, 23 líneas y el
  faltante de 3.62525 de frijol colorado.
- **SC-002**: La vista «Por ítem» del mismo caso suma 87.20402.
- **SC-003**: El 100 % de las vistas previas dejan el documento y las existencias sin cambios.
- **SC-004**: El 100 % de las solicitudes sin sesión o sobre documentos de bodegas no permitidas se
  rechazan.
- **SC-005**: La vista previa se actualiza en menos de 1 segundo después de cada cambio del renglón.

## Assumptions

- La vista previa usa las fórmulas, costos y existencias vigentes en el momento; no reserva
  existencias.
- Las cantidades del 1053 son las de la sección «Vista previa» del documento de referencia.
- La pantalla decide cuándo pedir la vista previa (en cada cambio); este servicio responde a cada
  solicitud de forma independiente.
- Esta feature no cambia el cálculo de la 001 ni la captura de la 002; solo los usa.
- El filtro «Solo faltantes» lo aplica la pantalla con los estados que devuelve el servicio.
