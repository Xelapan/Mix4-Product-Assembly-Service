# Feature Specification: Captura del documento de consumo en borrador

**Feature Branch**: `002-captura-documento-consumo`

**Created**: 2026-10-26

**Status**: Draft

**Input**: User description: "Captura de un documento de consumo en borrador: bodega de cafetería
permitida, fecha y usuario del sistema, tipos de movimiento fijos, motivo y observaciones, bodega
destino opcional distinta de la cafetería, renglones con plato fuerte, cantidad y como máximo una
opción por tipo, agrupación de renglones idénticos, edición y eliminación en borrador, solo lectura
aplicado, varios documentos por día, lista de ítems a ensamblar para la feature 001 y validación de
rol y bodega en cada operación."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md`, secciones «Requerimientos» (01.01–01.05,
02.01–02.06, 04.04, 04.05, 06.01, 06.02), «1 · Configuración real», «2 · Captura del documento» y
«6 · Seguridad». Si esta especificación lo contradice, el documento prevalece.

## Clarifications

### Session 2026-10-26

- Q: ¿Qué bodegas se pueden elegir como origen y como destino? → A: Origen: las bodegas de cafetería que
  el usuario puede ver según la búsqueda de bodegas existente de Mix3. Destino: lista global (igual para
  todos los usuarios) de las entidades dadas de alta cuyo tipo de entidad está en una lista configurable;
  valores iniciales 1–19 y 21 (se excluye el 20). El destino debe ser distinto del origen.
- Q: Si al editar un renglón queda idéntico a otro, ¿qué pasa? → A: Se fusionan: el editado se suma al
  existente y desaparece; nunca hay dos renglones con la misma combinación (FR-009).
- Q: ¿Qué condición define una bodega «dada de alta» para destino? → A: Sin fecha de baja (`Debaja`
  vacía) y con tipo de entidad en la lista configurada.
- Q: ¿Es válido un renglón con todos los tipos en «(ninguna)»? → A: Sí; aporta solo el plato fuerte ×
  cantidad (02.06).
- Q: ¿Cómo se valida el rol de cafetería? → A: El usuario llega autenticado por Mix4 Core; si accede a
  este microservicio tiene el rol. El servidor exige una sesión válida en cada operación y valida la
  bodega de origen contra las bodegas de cafetería del usuario.
- Q: ¿Se fusionan renglones con los mismos artículos elegidos desde tipos de opción distintos? → A: No
  si los tipos son distintos; la firma del documento ordena los artículos por tipo de opción (IdOpcionTipo),
  por lo que la identidad del renglón depende del platillo y de la asignación de cada opción a su tipo (igual
  al documento de referencia).
- Q: ¿Qué pasa si un usuario opera sobre un documento de una bodega que no tiene permitida? → A: Solo ve
  los documentos de sus bodegas permitidas; para él ese documento no existe (se responde «no encontrado»).
- Q: ¿Qué se hace con SC-006 (capturar un renglón en menos de 30 s)? → A: Es responsabilidad de la
  pantalla; el backend solo mide el tiempo de respuesta de agregar un renglón.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Crear el documento y capturar renglones (Priority: P1)

El cajero de cafetería crea un documento de consumo en una de sus bodegas de cafetería. El sistema
le asigna número, fecha (hora de Guatemala) y usuario, que no se pueden editar, y lo deja en
borrador. El cajero agrega renglones: elige un plato fuerte, la cantidad y, para cada tipo de opción
que tiene configurado ese platillo, una opción o «(ninguna)».

**Why this priority**: sin documento y renglones no hay nada que calcular, previsualizar ni aplicar.

**Independent Test**: se crea el documento 1052 en Cafeteria Esperanza, se capturan sus tres
renglones y se verifica lo guardado y la lista de ítems que produce.

**Acceptance Scenarios**:

1. **Given** un cajero con rol de cafetería y Cafeteria Esperanza entre sus bodegas permitidas,
   **When** crea un documento en esa bodega, **Then** el documento queda en borrador con número,
   fecha en hora de Guatemala y su usuario, asignados por el sistema y no editables.
2. **Given** el documento en borrador, **When** agrega R1 Pollo a la Plancha × 4.00000 (Porción
   ensalada mixta, Limonada cardamomo, Pan con ajo), R2 Pollo a la Plancha × 2.00000 (Porción ensalada
   mixta, Jugo Papaya, Pan sin mantequilla) y R3 Chuleta Cerdo Salsa Champiñón × 2.00000 (Arroz,
   Ensalada mixta, Limonada cardamomo, Pan con ajo, Pan con mantequilla), **Then** el documento tiene
   3 renglones con esas opciones.
3. **Given** el documento 1052 con esos 3 renglones, **When** se obtiene su lista de ítems a
   ensamblar sumada por artículo, **Then** resultan 10 ítems: Pollo a la Plancha 6, Chuleta 2,
   Porción ensalada mixta 6, Arroz 2, Limonada cardamomo 6, Pan con ajo 6, Jugo Papaya 2,
   Pan sin mantequilla 2, Ensalada mixta 2, Pan con mantequilla 2.
4. **Given** un renglón de Cordon Bleu con opciones en 4 de sus 6 tipos (Guarnición 1 Arroz,
   Guarnición 2 Macedonia, Bebida Limonada cardamomo, Pan con/sin mantequilla Pan sin mantequilla) y
   «(ninguna)» en Pan y Sopa, **When** se guarda, **Then** queda con 4 opciones y los 2 tipos en
   «(ninguna)» no generan opción ni ítem.

---

### User Story 2 - Validar renglones y agrupar los idénticos (Priority: P1)

El sistema rechaza renglones inválidos y, cuando el cajero agrega un renglón idéntico a uno existente
(mismo platillo y mismas opciones elegidas), suma la cantidad en lugar de crear otro renglón.

**Why this priority**: un renglón mal formado produce un consumo de inventario equivocado; la
agrupación evita duplicados que confunden al revisar el documento.

**Independent Test**: se agregan renglones válidos, idénticos e inválidos a un borrador y se verifica
el resultado de cada uno.

**Acceptance Scenarios**:

1. **Given** un borrador con el renglón Pollo a la Plancha × 3.00000 (Porción ensalada mixta,
   Limonada cardamomo, Pan con ajo), **When** se agrega Pollo a la Plancha × 1.00000 con las mismas
   tres opciones, **Then** queda un solo renglón con cantidad 4.00000.
2. **Given** un borrador, **When** se agrega un renglón con dos opciones en el mismo tipo,
   **Then** se rechaza y el documento no cambia.
3. **Given** un borrador, **When** se agrega un renglón con una opción que no está configurada para
   ese platillo o para ese tipo, **Then** se rechaza.
4. **Given** un borrador, **When** se agrega un renglón con un plato fuerte sin fórmula autorizada o
   sin opciones configuradas, o con cantidad 0 o negativa, **Then** se rechaza.
5. **Given** un borrador, **When** se agrega una cantidad con más de 5 decimales, **Then** se guarda
   redondeada a 5 decimales (la mitad se aleja del cero).

---

### User Story 3 - Encabezado: motivo, observaciones y destino (Priority: P2)

El cajero elige un motivo (Consumo Personal o Capacitaciones), escribe observaciones opcionales y,
si quiere, una bodega destino a la que se enviarán los ítems. El sistema arma la observación final y
valida el destino.

**Why this priority**: el encabezado documenta por qué se consumió y adónde van los ítems; no impide
capturar renglones.

**Independent Test**: se cambia el encabezado de un borrador con distintas combinaciones y se verifica
la observación final y las validaciones del destino.

**Acceptance Scenarios**:

1. **Given** motivo Consumo Personal y observaciones «Almuerzo personal turno mañana», **When** se
   guarda el encabezado, **Then** la observación final es «Consumo Personal - Almuerzo personal turno
   mañana».
2. **Given** motivo Capacitaciones y observaciones vacías, **When** se guarda, **Then** la observación
   final es «Capacitaciones».
3. **Given** el documento en Cafeteria Esperanza, **When** se elige como destino la misma Cafeteria
   Esperanza, **Then** se rechaza.
4. **Given** el documento sin destino, **When** se consulta, **Then** indica que los ítems se quedan en
   la cafetería.
5. **Given** un motivo distinto de Consumo Personal o Capacitaciones, **When** se guarda, **Then** se
   rechaza.

---

### User Story 4 - Editar, eliminar y bloquear al aplicar (Priority: P2)

Mientras el documento está en borrador, el cajero puede cambiar o quitar renglones. Una vez aplicado,
el documento es de solo lectura.

**Why this priority**: corregir antes de aplicar es necesario; impedir cambios después protege el
inventario ya movido.

**Independent Test**: se edita y elimina un renglón en borrador y se intenta modificar un documento
aplicado.

**Acceptance Scenarios**:

1. **Given** un borrador con 3 renglones, **When** se cambia la cantidad o las opciones de un renglón,
   **Then** el renglón queda actualizado con las mismas validaciones que al agregar.
2. **Given** un borrador, **When** se edita un renglón para que quede idéntico a otro, **Then** ambos se
   fusionan en uno con la suma de cantidades.
3. **Given** un borrador con 3 renglones, **When** se elimina uno, **Then** quedan 2.
4. **Given** un documento aplicado, **When** se intenta agregar, editar o eliminar un renglón o cambiar
   el encabezado, **Then** se rechaza y el documento no cambia.

---

### User Story 5 - Seguridad por rol y bodega (Priority: P1)

Solo los usuarios con rol de cafetería pueden crear o modificar documentos, y solo sobre las bodegas
de cafetería permitidas para ellos. El sistema lo valida en cada operación, no solo en la pantalla.

**Why this priority**: sin esta validación cualquier usuario podría mover inventario de una bodega
ajena.

**Independent Test**: se intenta cada operación con un usuario sin el rol y con una bodega no
permitida.

**Acceptance Scenarios**:

1. **Given** un usuario sin rol de cafetería, **When** intenta crear un documento o modificar uno
   existente, **Then** se rechaza.
2. **Given** un usuario con rol de cafetería, **When** intenta crear un documento en una bodega que no
   está entre sus bodegas permitidas, **Then** se rechaza por acceso denegado.
3. **Given** el documento 1060 de Cafeteria Parque Central y un cajero que solo tiene Cafeteria
   Esperanza, **When** intenta consultarlo o modificarlo, **Then** recibe «no encontrado», como si el
   documento no existiera.
4. **Given** un usuario con rol, **When** elige como destino una entidad cuyo tipo no está en la lista
   configurada de tipos de destino, **Then** se rechaza.
5. **Given** un usuario con rol, **When** elige como destino una entidad de un tipo configurado
   (p. ej. GTH, tipo 19) distinta de la cafetería, **Then** se acepta aunque esa entidad no esté entre
   sus bodegas permitidas.

---

### Edge Cases

- El mismo artículo elegido en dos tipos distintos del renglón (p. ej. Arroz en Guarnición 1 y en
  Guarnición 2 del Cordon Bleu): es válido y aporta 2 × la cantidad del renglón a ese ítem.
- Renglón con todos los tipos de opción en «(ninguna)»: es válido y aporta solo el plato fuerte ×
  cantidad.
- Dos renglones con el mismo platillo pero distintas opciones: son renglones distintos.
- El orden en que se eligen las opciones no cambia la identidad del renglón.
- Los artículos elegidos se ordenan canónicamente por IdOpcionTipo (igual al documento de referencia);
  renglones con artículos asignados a tipos distintos tienen firmas distintas y no se fusionan.
- Varios documentos el mismo día en la misma bodega, cada uno con su propio destino: permitido.
- Documento en borrador sin renglones: se puede guardar; su lista de ítems está vacía.
- Una opción que se dio de baja después de guardarse en un renglón: el renglón se conserva; al
  editarlo se valida contra la configuración vigente.
- Observaciones con espacios al inicio o al final: se recortan antes de armar la observación final.
- Observaciones de más de 500 caracteres: se rechazan.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El sistema MUST permitir crear un documento de consumo solo en una bodega de cafetería
  permitida para el usuario.
- **FR-002**: El sistema MUST asignar al crear el documento su número, la fecha en hora de Guatemala y
  el usuario de la sesión; ninguno puede venir del cliente ni editarse.
- **FR-003**: Los tipos de movimiento del documento (Ensamble POS y envío) MUST ser fijos; el usuario no
  los elige.
- **FR-004**: El usuario MAY elegir un motivo entre Consumo Personal y Capacitaciones y escribir
  observaciones opcionales (hasta 500 caracteres). La observación final MUST ser «{Motivo} -
  {Observaciones}», solo «{Motivo}» si no hay texto, o solo el texto si no hay motivo. El texto del
  usuario se guarda sin el motivo.
- **FR-005**: El usuario MAY elegir una bodega destino de la lista global de destinos (FR-015); MUST ser
  distinta de la bodega del documento. Sin destino, los ítems se quedan en la cafetería.
- **FR-006**: Cada renglón MUST tener un plato fuerte con fórmula autorizada y opciones configuradas,
  una cantidad mayor que 0 redondeada a 5 decimales (la mitad se aleja del cero) y, por cada tipo de
  opción configurado del platillo, como máximo una opción o «(ninguna)»; todos los tipos pueden quedar
  en «(ninguna)».
- **FR-007**: El sistema MUST rechazar una opción que no pertenece al platillo o a ese tipo, y dos
  opciones en el mismo tipo.
- **FR-008**: Al agregar un renglón idéntico a uno existente (mismo platillo y mismas opciones
  asignadas a sus tipos de opción, ordenadas canónicamente por IdOpcionTipo como en el documento de
  referencia, sin importar el orden de captura), el sistema MUST sumar su cantidad al existente en lugar de
  crear otro; el existente conserva sus opciones.
- **FR-009**: En borrador, el usuario MUST poder editar (cantidad y opciones) y eliminar renglones,
  con las mismas validaciones que al agregar; si la edición deja un renglón idéntico a otro, se
  fusionan sumando cantidades.
- **FR-010**: Un documento aplicado MUST ser de solo lectura: se rechaza cualquier cambio de encabezado
  o renglones.
- **FR-011**: El sistema MUST permitir varios documentos el mismo día en la misma bodega.
- **FR-012**: El documento MUST producir su lista de ítems a ensamblar: por cada renglón, el plato
  fuerte y cada opción elegida con la cantidad del renglón. Esta lista es la entrada del cálculo de la
  feature 001, que la suma por artículo.
- **FR-013**: El sistema MUST exigir sesión válida en toda operación y validar en cada operación sobre
  una bodega o un documento (crear, cambiar encabezado, agregar, editar o eliminar renglón) que la bodega
  esté entre las bodegas permitidas del usuario. Un documento de una bodega no permitida MUST tratarse
  como inexistente («no encontrado»). Los catálogos globales (destinos, motivos, platos fuertes, opciones)
  solo exigen sesión válida.
- **FR-014**: Los platos fuertes que se pueden elegir MUST ser los que tienen fórmula autorizada y
  opciones configuradas; para cada platillo, el sistema MUST ofrecer sus tipos de opción y las opciones
  de cada tipo según la configuración existente de opciones.
- **FR-015**: Las bodegas de origen MUST ser las bodegas de cafetería que la búsqueda de bodegas de Mix3
  devuelve para el usuario. Los destinos MUST ser las entidades sin fecha de baja cuyo tipo de entidad está en una
  lista configurable del sistema (valores iniciales 1–19 y 21), la misma para todos los usuarios. El
  servidor MUST validar el destino contra esa lista al guardar.

### Key Entities

- **Documento de consumo**: número, bodega de cafetería, destino opcional, fecha, usuario, estado
  (borrador o aplicado), motivo opcional y observaciones; contiene renglones.
- **Renglón**: plato fuerte, cantidad (5 decimales) y opciones elegidas; su identidad es el platillo
  más el conjunto de opciones por tipo.
- **Opción elegida**: tipo de opción y artículo elegido, que debe estar configurado para el platillo en
  ese tipo.
- **Ítem a ensamblar**: artículo y cantidad que produce un renglón (plato fuerte u opción × cantidad);
  entrada del cálculo de la feature 001.
- **Motivo**: Consumo Personal o Capacitaciones; solo aporta texto a la observación.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El documento 1052 capturado con sus 3 renglones produce exactamente los 10 ítems y
  cantidades del documento de referencia.
- **SC-002**: Agregar un renglón idéntico deja siempre un solo renglón con la suma (3.00000 + 1.00000
  = 4.00000) en el 100 % de los casos.
- **SC-003**: El 100 % de los renglones con dos opciones en un tipo, opciones no configuradas,
  platillos no válidos o cantidad ≤ 0 se rechazan sin modificar el documento.
- **SC-004**: El 100 % de las operaciones de un usuario sin rol de cafetería o sobre una bodega no
  permitida se rechazan, aunque se invoquen sin pasar por la pantalla.
- **SC-005**: Ningún cambio se aplica a un documento aplicado (0 %).
- **SC-006**: El cajero captura un renglón (plato, cantidad y opciones) en menos de 30 segundos
  (responsabilidad de la pantalla). En este backend, agregar un renglón responde en menos de 500 ms.

## Assumptions

- Alcance: el documento en borrador y su lista de ítems. El cálculo de materias primas es la feature
  001; la vista previa durante la captura es la feature 003; la aplicación con sus movimientos (que
  antepone «Documento {número} · » a la observación) y la consulta son features posteriores.
- El motivo es opcional (el documento de referencia lo permite vacío); si no hay motivo ni texto, la
  observación final queda vacía.
- Tener acceso al microservicio (sesión válida emitida por Mix4 Core) equivale a tener el rol de
  cafetería; no hay una lista de roles adicional que validar.
- Cualquier usuario con rol y con la bodega permitida puede modificar un borrador de esa bodega, no
  solo quien lo creó.
- Eliminar un documento completo en borrador queda fuera de esta feature.
- La lista de bodegas permitidas y la configuración de opciones por platillo son las existentes en Mix3
  y se leen sin modificarlas.
- La lista de tipos de entidad de destino se cambia por configuración, sin desplegar código. Solo se
  ofrecen y aceptan como destino bodegas dadas de alta, es decir, sin fecha de baja.
- La validación de rol y bodega de FR-013 aplica a la bodega de origen; el destino se valida solo contra
  la lista global de FR-015.
