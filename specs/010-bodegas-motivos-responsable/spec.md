# Feature Specification: Bodegas, destinos, motivos y responsable al aplicar un EnsamblePOS

**Feature Branch**: `010-bodegas-motivos-responsable`

**Created**: 2026-11-10

**Status**: Draft

**Input**: User description: "Ajustes de bodegas, destinos, motivos y responsable al aplicar un EnsamblePOS. 1) Bodegas de origen por tipos de entidad configurables (por defecto Cafetería, turnos fríos y turnos calientes). 2) Lista de entidades destino disponibles además de los tipos permitidos (por ahora tipos vacío; Gestión Talento Humano, Mercadeo, Sistemas de Gestión y Administración). 3) Un artículo sin formulación autorizada no aparece en platos ni opciones. 4) Motivos nuevos (Incentivos, Gestión de Calidad, Promociones, Degustaciones) y, según el tipo de movimiento del motivo, un egreso adicional en el destino después de la recepción. 5) Al aplicar se pide el DPI del responsable (texto libre, entidad tipo 10)."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md`. Si esta spec lo contradice, el documento prevalece; al cerrar la feature se actualiza con el movimiento adicional y el responsable.

## Clarifications

### Session 2026-11-10

- Q: ¿Qué motivos generan el egreso adicional en el destino? → A: Todos. Con cualquier motivo se crea un movimiento adicional cuyo tipo es el tipo de movimiento (egreso) del motivo elegido, p. ej. Consumo Personal es de tipo egreso.
- Q: ¿Qué motivos se ofrecen? → A: Los IDs 1116, 16, 1129, 46 y 43, configurables por variable de entorno (43 Consumo Personal y 46 Capacitaciones ya existen).
- Q: ¿Qué líneas, costos y observación lleva el egreso del motivo? → A: Lo mismo que la recepción de producto (mismas líneas, cantidades y costos), respetando el tipo de factor del tipo de movimiento del motivo; la observación es la de la recepción.
- Q: ¿Cómo se identifica y se muestra al responsable? → A: Al escribir el DPI se consulta al colaborador (entidad tipo 10) y la pantalla muestra quién es antes de aplicar; luego se aplica. El responsable se guarda como una columna más de la tabla del EnsamblePOS y aparece en el listado de ensambles aplicados.
- Q: ¿Qué se guarda del responsable? → A: Solo el IdEntidad del colaborador; el DPI se usa para encontrarlo y no se guarda. Sin validación de formato más allá de recortar espacios.
- Q: ¿Cuáles son los IDs de origen y destino? → A: Tipos de entidad de origen 5, 3, 6 y 7. Entidades destino, en el orden dado: Gestión Talento Humano 179, Mercadeo 188, Sistemas de Gestión 14140, Administración 169. Tipos de destino: vacío.
- Q: ¿En qué campo está el DPI? → A: En el `Codigo` de la entidad de tipo 10 (`Gen_Entidad`); la búsqueda compara el DPI recortado con ese código.
- Q: ¿Qué pasa si dos entidades de tipo 10 tienen el mismo código (DPI)? → A: Se toma la entidad de alta con mayor `IdEntidad` (la más reciente) y se aplica; la consulta por DPI devuelve esa misma.
- Q: ¿La consulta del DPI lleva el DPI en la ruta? → A: No; es un POST con el DPI en el cuerpo para que no quede en los registros de peticiones.
- Q: ¿Quién puede consultar un DPI? → A: Quienes van a aplicar un EnsamblePOS, es decir, usuarios con al menos una bodega de origen permitida. El flujo es: al aplicar se abre una ventana que pide el responsable, se escribe el DPI, aparece el nombre y se confirma; recién ahí se aplica.
- Q: ¿El listado y el detalle muestran el DPI del responsable? → A: No; solo su nombre (y su `idResponsable`). El DPI se usa únicamente al aplicar.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Aplicar con DPI del responsable (Priority: P1)

Al aplicar un EnsamblePOS, la persona escribe en un campo de texto el DPI del responsable. El sistema lo busca entre
las entidades de tipo 10; si existe, aplica y guarda al responsable (su IdEntidad) en el EnsamblePOS. El front muestra quién es antes de aplicar.

**Why this priority**: bloquea la aplicación; sin DPI válido no se puede aplicar.

**Independent Test**: aplicar un borrador con un DPI existente y con uno inexistente o vacío.

**Acceptance Scenarios**:

1. **Given** un borrador listo, **When** se aplica con un DPI que existe como entidad de tipo 10 y de alta, **Then** se
   aplica, el responsable queda guardado en el EnsamblePOS y la consulta lo devuelve con su nombre.
2. **Given** un borrador, **When** se aplica con un DPI que no existe como entidad de tipo 10, **Then** se rechaza como
   regla de negocio (422), y con el DPI vacío o ausente se rechaza como dato inválido (400); en ambos casos no se escribe nada.
3. **Given** un EnsamblePOS aplicado, **When** se consulta el detalle, **Then** trae el nombre del responsable y su `idResponsable`, nunca el DPI.

---

### User Story 2 - Motivos y movimiento del motivo en el destino (Priority: P1)

Se ofrecen los motivos configurados en `Motivos:Ids`; en MIX3 son 16 Promociones, 1116 Control de Calidad DEIN (Gestión de Calidad),
1129 Degustaciones, 43 Consumo Personal y 46 Capacitaciones. Con el motivo elegido, al aplicar se escribe además el
movimiento del motivo, con bodega y entidad iguales al destino, después de la recepción y la entrega.

**Why this priority**: es el cambio contable de la feature; el destino deja de ser solo receptor y consume lo recibido.

**Independent Test**: aplicar con cualquier motivo configurado y comparar los movimientos escritos y su orden.

**Acceptance Scenarios**:

1. **Given** un motivo configurado, **When** se aplica, **Then** se escriben los movimientos actuales (egreso, ingreso,
   recepción, entrega) y después el movimiento del motivo en el destino, todo en una transacción.
2. **Given** cualquiera de los motivos configurados (incluidos Consumo Personal y Capacitaciones), **When** se aplica, **Then** el orden de escritura es: egreso, ingreso, recepción, entrega y, al final, el movimiento del motivo en el destino.
3. **Given** que el movimiento del motivo falla, **When** se aplica, **Then** no queda ningún movimiento escrito.

---

### User Story 3 - Bodegas de origen y destinos por configuración (Priority: P2)

Las bodegas de origen son por defecto de tipo Cafetería, turnos fríos y turnos calientes, y se cambian solo en la
configuración. Los destinos pueden ser de un tipo permitido (lista vacía por ahora) o una entidad de una lista de
entidades destino disponibles (Gestión Talento Humano, Mercadeo, Sistemas de Gestión, Administración).

**Why this priority**: sin esto no aparecen los nuevos destinos; es configuración sin lógica nueva compleja.

**Independent Test**: cambiar la configuración y comprobar los catálogos y la validación de destino.

**Acceptance Scenarios**:

1. **Given** la configuración de origen, **When** se cambia el tipo de entidad, **Then** las bodegas permitidas cambian sin recompilar.
2. **Given** las entidades destino configuradas, **When** se consulta el catálogo de destinos, **Then** aparecen esas entidades.
3. **Given** un destino de la lista (o de un tipo permitido), **When** se encabeza o aplica, **Then** se acepta; uno fuera de ambos, igual al origen o de baja, se rechaza.

---

### User Story 4 - Platos y opciones solo con formulación (Priority: P3)

Un plato o artículo de opción sin formulación autorizada no aparece en los catálogos.

**Why this priority**: cambio mínimo que evita elegir artículos que no se pueden calcular.

**Independent Test**: consultar los catálogos con un artículo sin formulación autorizada.

**Acceptance Scenarios**:

1. **Given** un artículo sin formulación autorizada, **When** se consulta el catálogo de platos u opciones, **Then** no aparece.
2. **Given** artículos con formulación autorizada, **When** se consulta, **Then** el resultado no cambia.

---

### Edge Cases

- DPI con espacios a los lados: se recortan antes de buscar.
- DPI de una entidad de tipo distinto de 10 o de baja: se rechaza.
- DPI repetido en varias entidades tipo 10 de alta: se usa la de mayor `IdEntidad`.
- Destino igual al origen: se rechaza aunque esté en la lista.
- Motivo de egreso con existencia insuficiente en el destino: se aplica la misma regla de existencias y bitácora que los demás movimientos.
- Ambas listas de destino vacías: no hay destinos disponibles.
- ID de la lista que no existe o está de baja: no se ofrece ni se acepta.
- Ensambles aplicados antes de esta feature: se muestran sin DPI.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Los tipos de entidad de las bodegas de origen MUST ser configurables sin recompilar, con los tipos 5, 3, 6 y 7 (Cafetería, turnos fríos y turnos calientes) como valor por defecto.
- **FR-002**: La configuración de destinos MUST admitir una lista de tipos de entidad (vacía por ahora) y una lista de entidades destino disponibles, ambas sin recompilar.
- **FR-003**: La lista de entidades destino MUST poder configurarse con Gestión Talento Humano (179), Mercadeo (188), Sistemas de Gestión (14140) y Administración (169); esos valores van en `appsettings.example.json` y el usuario los coloca en el archivo del servidor.
- **FR-004**: Un destino MUST ser válido si es de un tipo permitido o está en la lista de entidades, existe, no está de baja y es distinto del origen; el catálogo de destinos MUST ofrecer ambos conjuntos.
- **FR-005**: Los catálogos de platos y opciones MUST excluir artículos sin formulación autorizada, sin alterar el resto del resultado.
- **FR-006**: El catálogo de motivos MUST ofrecer solo los motivos cuyos IDs están en la configuración (1116, 16, 1129, 46 y 43 por defecto), sin recompilar.
- **FR-007**: Con cualquier motivo, aplicar MUST escribir un movimiento adicional cuyo tipo es el tipo de movimiento (egreso) del motivo elegido, con bodega y entidad iguales al destino, después de la recepción y la entrega, y en la misma transacción.
- **FR-012**: Las líneas, cantidades, costos y observación del movimiento del motivo MUST ser las de la recepción de producto, aplicando el tipo de factor del tipo de movimiento del motivo.
- **FR-008**: Los cuatro movimientos actuales (egreso, ingreso, recepción, entrega) MUST permanecer idénticos; el del motivo solo se agrega al final.
- **FR-009**: Aplicar MUST exigir el DPI del responsable como texto libre, recortado, y rechazar sin escribir nada si falta o no corresponde a una entidad de tipo 10 vigente.
- **FR-010**: El IdEntidad del responsable MUST guardarse como una columna más del EnsamblePOS y devolverse, con su nombre y sin el DPI, en el detalle y en el listado de ensambles aplicados.
- **FR-014**: Aplicar MUST exigir motivo: un ensamble sin motivo se rechaza con una regla de negocio y no escribe nada, porque el movimiento del motivo necesita su tipo.
- **FR-013**: El sistema MUST ofrecer, solo a usuarios con al menos una bodega de origen permitida, una consulta por DPI, enviado en el cuerpo de un POST (no en la ruta, para que no quede en los registros de peticiones), que devuelva el nombre del colaborador (entidad tipo 10 de alta) para mostrarlo antes de aplicar; si no existe, informa que no se encontró.
- **FR-011**: Los costos y cantidades MUST permanecer iguales (1052 → 90.27024 y 14 líneas / 90.27025; 1053 con R3 → 87.20401 / 87.20402).

### Key Entities

- **EnsamblePOS**: gana el IdEntidad del responsable (y, si el motivo lo exige, la referencia al egreso del destino).
- **Responsable**: entidad de tipo 10 identificada por su DPI; solo lectura.
- **Motivo**: su tipo de movimiento y su factor definen el movimiento del motivo.
- **Entidad destino disponible**: entidad configurada como destino aunque su tipo no esté permitido.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El 100 % de las aplicaciones sin DPI válido se rechazan sin escribir ningún movimiento.
- **SC-002**: Con cualquier motivo, el 100 % de las aplicaciones escriben el movimiento del motivo después de la recepción y la entrega, o ninguno si algo falla.
- **SC-003**: Cambiar origen o destinos en la configuración se refleja en los catálogos sin recompilar.
- **SC-004**: Ningún artículo sin formulación autorizada aparece en los catálogos.
- **SC-005**: Las cifras de referencia (1052 y 1053 con R3) no cambian.

## Assumptions

- Los motivos ya existen en el catálogo de tipos de movimiento de MIX3 (no se crean ni modifican); solo se ofrecen los IDs de la configuración que existen y están de alta.
- Verificado en MIX3: los cinco IDs existen y están de alta, todos con Factor -1. «Gestión de Calidad» es el motivo 1116 (en MIX3 se llama «Control de Calidad DEIN»). No existe un motivo «Incentivos»: no se ofrece.
- Todos los motivos generan el movimiento del motivo.
- El DPI es el `Codigo` de la entidad tipo 10 de alta. Se guarda el IdEntidad del responsable (columna nueva en tabla propia); el DPI no se guarda y no se escribe en Gen_Entidad.
- Si varias entidades de tipo 10 de alta comparten el DPI, se usa la de mayor `IdEntidad`.
- Las claves de configuración actuales de origen y destino se mantienen compatibles.
- El front envía el DPI al aplicar y lo muestra; se le avisa cuando el contrato esté definido.
