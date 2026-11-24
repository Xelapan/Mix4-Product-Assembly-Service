# Feature Specification: Ajustes de integración con el front (retroactiva)

**Feature Branch**: `009-ajustes-integracion-front`

**Created**: 2026-10-29

**Status**: Implementado (documentación retroactiva)

**Input**: User description: "Ajustes de integración con Front ya implementados (documentación retroactiva; no se cambia
código salvo lo que el análisis encuentre): CORS; bodegas de origen y destino por tipos configurables; bodega y destino
por código en mayúscula; búsqueda de platos fuertes; tipo de opción y texto de observación en el detalle; costo y
estado por renglón y unidad en faltantes; resumen y filtro por usuario en el listado; vista previa más rápida;
observación «Ensamble {n}»."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md`, ya actualizado con estos cambios (EnsamblePOS, tipos
de entidad configurables, códigos en mayúscula, búsqueda de platos y observación «Ensamble …»). Si esta spec lo
contradice, el documento prevalece.

**Naturaleza**: los cambios ya están en el código y probados. Esta spec los formaliza; solo se cambia código si el
análisis encuentra una diferencia o una prueba faltante.

## Clarifications

### Session 2026-10-29

- Q: Al editar un renglón guardado, ¿la vista previa debe devolver su idRenglon en lugar de null? → A: No; se queda
  como está: el renglón editado sale como el renglón en captura, sin id, y el guardado que se edita no aparece
  duplicado. El front ya sabe cuál renglón edita.
- Sin otras contradicciones: la spec concuerda con `docs/Ensamble_de_Combos_POS.md` (actualizado el 2026-10-29) y con
  la constitución 3.6.2.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Elegir bodegas y platos fácilmente (Priority: P1)

El cajero o supervisor ve las bodegas de origen y destino por su código corto (111CAF, GTH) y encuentra el plato
fuerte escribiendo parte del nombre, sin cargar todo el catálogo.

**Why this priority**: es lo que más se usa en la captura; un catálogo largo y nombres extensos la vuelven lenta.

**Independent Test**: abrir los selectores de bodega y destino y buscar un plato fuerte por parte de su nombre.

**Acceptance Scenarios**:

1. **Given** un usuario con bodegas asignadas, **When** abre el selector de origen, **Then** ve solo las bodegas de
   los tipos configurados para origen, cada una por su código en mayúscula (o su nombre en mayúscula si no tiene).
2. **Given** el selector de destino, **When** se abre, **Then** muestra solo las bodegas de los tipos configurados
   para destino, por código en mayúscula.
3. **Given** el selector de plato fuerte sin texto, **When** se abre, **Then** muestra 5 platos, del nombre más corto
   al más largo.
4. **Given** un texto de búsqueda, **When** se escribe, **Then** aparecen hasta 10 platos cuyo nombre lo contiene, sin
   distinguir mayúsculas, del nombre más corto al más largo y luego alfabético.
5. **Given** un texto de más de 100 caracteres, **When** se busca, **Then** se rechaza como dato inválido.

---

### User Story 2 - Ver el costo y los problemas de cada renglón antes de aplicar (Priority: P1)

Mientras captura, el cajero ve cuánto cuesta cada renglón, si alguno tiene faltantes de existencia y en qué opción, y
la unidad de medida de cada faltante.

**Why this priority**: permite corregir el EnsamblePOS antes de que Aplicar lo rechace.

**Independent Test**: vista previa del 1053 con el renglón R3 en captura.

**Acceptance Scenarios**:

1. **Given** el 1053 con R3 en captura, **When** se pide la vista previa, **Then** cada renglón trae su costo:
   29.21784, 27.17280 y 30.81340 (el de captura sin id), y el total sigue en 87.20401 / 87.20402.
2. **Given** un renglón con una opción sin existencia suficiente, **When** se pide la vista previa, **Then** el
   renglón y esa opción indican que tienen faltante, y cada faltante trae su unidad.
3. **Given** un EnsamblePOS con faltantes, **When** se intenta aplicar, **Then** el rechazo lista los faltantes con
   su unidad.
4. **Given** la misma vista previa, **When** se compara con la versión anterior, **Then** responde con menos
   consultas a la base y las mismas cifras.

---

### User Story 3 - Consultar y resumir los EnsamblePOS (Priority: P2)

El supervisor filtra el listado por el nombre del usuario que capturó y ve de un vistazo cuántos borradores y
aplicados hay y cuánto costaron los aplicados, para todo el filtro.

**Why this priority**: evita consultas adicionales y totales engañosos que solo suman la página visible.

**Independent Test**: listado con la siembra de consultas; resumen y filtro por usuario.

**Acceptance Scenarios**:

1. **Given** un filtro de fechas y bodegas, **When** se consulta el listado, **Then** el resumen trae el total de
   borradores, el total de aplicados y la suma del costo de los aplicados de todo el filtro, no solo de la página.
2. **Given** un texto de usuario, **When** se consulta, **Then** solo aparecen los EnsamblePOS cuyo usuario de Mix3
   contiene ese texto; más de 100 caracteres se rechaza.
3. **Given** el detalle de un EnsamblePOS, **When** se abre, **Then** cada opción trae el nombre de su tipo
   (p. ej. «Guarnicion 1») y el encabezado trae el texto de la observación sin el motivo, además de la observación
   final.
4. **Given** el listado y el detalle, **When** se muestran, **Then** bodega y destino aparecen por su código en
   mayúscula (111CAF, 101CAF, GTH).

---

### User Story 4 - Movimientos y acceso desde el front (Priority: P3)

Los movimientos de inventario identifican el EnsamblePOS con un texto claro, y el front de desarrollo puede llamar al
servicio desde otro origen.

**Acceptance Scenarios**:

1. **Given** un EnsamblePOS aplicado, **When** se revisan sus cuatro movimientos, **Then** la observación es
   «Ensamble {n} · {observación final}», o «Ensamble {n}» si no hay observación.
2. **Given** el servicio en desarrollo, **When** el front lo llama desde otro origen, **Then** se permite; fuera de
   desarrollo solo se permiten los orígenes configurados.

---

### Edge Cases

- Bodega sin código: se muestra su nombre en mayúscula.
- Sin la configuración de tipos de origen: solo cafeterías (tipo 5).
- Búsqueda sin coincidencias: lista vacía, sin error.
- Usuario de Mix3 sin fila en el catálogo de usuarios: no coincide con el filtro por nombre.
- Al editar un renglón, el renglón editado aparece en la vista previa como el de captura (sin id); el renglón
  guardado que se edita no se repite en la lista (decidido en Clarifications).
- La suma de los costos por renglón puede diferir del total por redondeo, dentro de la tolerancia de cuadre.
- Movimientos aplicados antes de este cambio conservan la observación «Documento …».

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Las bodegas de origen MUST ser las asignadas al usuario de los tipos de entidad configurados para
  origen (valor inicial: 4 y 5; sin configuración, solo cafeterías). La misma regla decide dónde se puede crear,
  editar, aplicar, eliminar y consultar.
- **FR-002**: Los destinos MUST ser bodegas de alta de los tipos configurados para destino (valor inicial: 4 y 5),
  distintas del origen; la misma regla se aplica en el catálogo, el encabezado y Aplicar.
- **FR-003**: Bodega y destino MUST mostrarse por su código sin espacios y en mayúscula, o por su nombre en mayúscula
  si no tiene código, en los catálogos de origen y destino y en el listado y el detalle. Los catálogos conservan
  también el nombre.
- **FR-004**: La búsqueda de platos fuertes MUST resolverse en el servidor: sin texto, 5 platos; con texto, hasta 10
  cuyo nombre contiene el texto sin distinguir mayúsculas; orden por largo del nombre y luego alfabético; texto de más
  de 100 caracteres se rechaza. Solo aparecen platos fuertes activos con fórmula autorizada y opciones configuradas.
- **FR-005**: El detalle MUST traer, por opción, el nombre de su tipo (o su id si no se encuentra) y, en el
  encabezado, el texto de la observación sin el motivo.
- **FR-006**: La vista previa MUST traer, por renglón (guardados en orden y el de captura al final, sin id): plato,
  cantidad, costo (cantidad × costos unitarios del plato y sus opciones, 5 decimales), estado, si tiene faltante, y el
  estado y faltante de cada opción.
- **FR-007**: Cada faltante MUST traer la unidad de medida del artículo, en la vista previa y en el rechazo de
  Aplicar.
- **FR-008**: El listado MUST traer un resumen con el total de borradores, el total de aplicados y la suma del costo
  de los aplicados del filtro completo.
- **FR-009**: El listado MUST permitir filtrar por nombre de usuario de Mix3 (contiene; máximo 100 caracteres),
  combinable con los demás filtros.
- **FR-010**: La vista previa MUST hacer menos consultas a la base que antes sin cambiar ninguna cifra.
- **FR-011**: La observación de los movimientos MUST ser «Ensamble {n} · {observación final}» o «Ensamble {n}».
- **FR-012**: En desarrollo el servicio MUST aceptar llamadas de cualquier origen; fuera de desarrollo, solo de los
  orígenes configurados.
- **FR-013**: Todo lo anterior MUST ser aditivo para el cliente: no se quitan ni renombran campos existentes.

### Key Entities

- **EnsamblePOS**: sin cambios de datos; se agregan vistas calculadas (costo por renglón, resumen).
- **Bodega (origen/destino)**: se muestra por código; los tipos permitidos son configurables.
- **Plato fuerte**: se busca por nombre con resultados limitados.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Cifras sin cambios: 1052 → 90.27024 y 14 líneas / 90.27025; 1053 con R3 → 87.20401 / 87.20402.
- **SC-002**: Catálogos, listado y detalle muestran 111CAF, 101CAF y GTH en los datos de prueba.
- **SC-003**: La búsqueda de platos devuelve 5 sin texto y como máximo 10 con texto, en el orden pedido; el 100 % de
  los textos de más de 100 caracteres se rechazan.
- **SC-004**: En la vista previa del 1053 con R3, los costos por renglón son 29.21784, 27.17280 y 30.81340, y su suma
  difiere del total solo dentro de la tolerancia de cuadre.
- **SC-005**: El resumen del listado coincide con el conteo y la suma calculados sobre el filtro completo.
- **SC-006**: La vista previa del 1053 con R3 hace al menos la mitad menos de consultas que antes (de 47 a 21) con las
  mismas cifras.
- **SC-007**: El 100 % de las pruebas existentes siguen pasando.

## Assumptions

- Los cambios ya están implementados y probados; esta spec documenta lo hecho. Las tareas se registran como
  completadas con sus pruebas; solo quedan pendientes las diferencias que encuentre el análisis.
- Las decisiones fueron del usuario en la conversación del 2026-10-28: tipos 4 y 5, código en mayúscula, búsqueda
  5/10 por largo, los cinco pedidos del front y la observación «Ensamble».
- No se agrega `gasto` a los faltantes: el faltante se calcula por artículo (línea normal y de gasto suman contra la
  misma existencia).
- Los movimientos ya aplicados con «Documento …» no se modifican.
- La forma de los campos JSON está en los contratos de las features 002, 003, 004, 005 y 008.
