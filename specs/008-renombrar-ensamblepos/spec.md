# Feature Specification: Renombrar «documento» a EnsamblePOS, quitar «Legado» y limpiar comentarios

**Feature Branch**: `008-renombrar-ensamblepos`

**Created**: 2026-10-28

**Status**: Draft

**Input**: User description: "Renombrar conceptos en el microservicio de ensamble y en Mix4Front, sin cambiar
comportamiento, y dejar los comentarios del código según el estándar documentacion-comentarios. «Documento» pasa a
«EnsamblePOS»; «Legado» desaparece de los nombres porque los datos pueden migrarse después a una base propia. Nombres
decididos por el usuario (ver Requisitos). Tablas, columnas y migraciones no cambian."

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` define el comportamiento, que no cambia. Esta feature
es de nombres y de calidad del código; por eso la spec nombra tipos y carpetas (excepción aceptada a «sin detalles de
implementación»: el nombre **es** el requisito).

## Clarifications

### Session 2026-10-28

- Q: ¿Cuál será la estructura exacta de las rutas HTTP para los recursos de EnsamblePOS en la API? → A: `/api/ensambles/pos` (p. ej. `POST /api/ensambles/pos`, `GET /api/ensambles/pos/{id}`, `DELETE /api/ensambles/pos/{id}`, `POST /api/ensambles/pos/{id}/aplicar`, `POST /api/ensambles/pos/{id}/vista-previa`, `GET /api/ensambles/pos/{id}/materias-primas`).
- Q: ¿Cómo debe nombrarse el identificador del EnsamblePOS en las cargas útiles y respuestas JSON? → A: `idEnsamblePos` (p. ej. `{ "idEnsamblePos": 1052, ... }`, coincidiendo con la propiedad C# `IdEnsamblePos` en camelCase).
- Q: ¿Cómo debe gestionarse la transición entre las rutas HTTP anteriores y las nuevas? → A: Cambio de golpe; las rutas viejas (`/api/ensambles/documentos/...`) se reemplazan de inmediato por las nuevas (`/api/ensambles/pos/...`) en coordinación con Mix4Front, sin rutas duales ni periodo de convivencia.
- Q: ¿Debe usarse el término literal «EnsamblePOS» en los mensajes de error y validación visibles al usuario, o solo en el código y contratos? → A: Solo en código y contratos; los mensajes visibles al usuario usan redacción genérica (p. ej. «el ensamble», «registro») sin la palabra «documento» y sin el acrónimo «POS».

## User Scenarios & Testing *(mandatory)*

### User Story 1 - El negocio habla de «EnsamblePOS» (Priority: P1)

El usuario de la cafetería y el equipo ven el mismo término en la pantalla, en la API y en el código: «EnsamblePOS»
en lugar de «documento de consumo».

**Why this priority**: un solo término evita confusiones entre el front, la API y el equipo.

**Independent Test**: las rutas, los campos JSON, los mensajes y la pantalla usan EnsamblePOS; el flujo completo
(crear, editar, vista previa, aplicar, eliminar, consultar) da las mismas respuestas y cifras que antes.

**Acceptance Scenarios**:

1. **Given** el servicio renombrado, **When** el front crea, edita, previsualiza, aplica, elimina y consulta un
   EnsamblePOS, **Then** todo funciona igual que antes, con rutas y campos nuevos.
2. **Given** el 1052 aplicado, **When** se consulta, **Then** las cifras son las mismas: costo 90.27024; 14 líneas
   descargadas por 90.27025.
3. **Given** la vista previa del 1053 con R3, **When** se pide, **Then** el total es 87.20401 y la suma por ítem
   87.20402.
4. **Given** un error de negocio (p. ej. aplicar uno ya aplicado), **When** se responde, **Then** el mensaje usa redacción
   genérica (p. ej. «el ensamble ya fue aplicado»), sin la palabra «documento» ni el acrónimo POS.

---

### User Story 2 - Nombres neutrales para los datos de MIX3 (Priority: P1)

El equipo puede migrar después los datos a una base propia sin arrastrar nombres como «Legado» en el código.

**Why this priority**: «Legado» describe el origen actual, no el concepto; estorba en una migración futura.

**Independent Test**: ningún tipo, archivo, carpeta, método o variable del servicio contiene «Legado» (salvo las
migraciones ya generadas), y la base de datos no cambia.

**Acceptance Scenarios**:

1. **Given** el código renombrado, **When** se busca «Legado» fuera de las migraciones ya generadas, **Then** no hay
   resultados.
2. **Given** el servicio contra la misma base, **When** se ejecutan todas las pruebas, **Then** pasan sin cambios de
   esquema ni migraciones nuevas con contenido.

---

### User Story 3 - Comentarios que explican el porqué (Priority: P2)

Quien lee el código encuentra solo comentarios útiles: reglas de negocio no evidentes, workarounds y contratos
públicos; sin referencias a specs, planes ni conversaciones.

**Why this priority**: los comentarios con referencias a artefactos temporales envejecen mal y confunden.

**Independent Test**: una búsqueda en los comentarios (producción y pruebas, sin migraciones) no encuentra
referencias prohibidas, y una revisión por muestreo no encuentra comentarios que repitan el código.

**Acceptance Scenarios**:

1. **Given** el código limpio, **When** se buscan en comentarios FR-, SC-, T0nn, R#, «feature 00», «constitución»,
   «principio», «§», «Gemini» o «Legado», **Then** no hay resultados.
2. **Given** una regla de negocio no evidente (sandía en línea normal y de gasto, tolerancia de cuadre, tokens de
   concurrencia, orden de bloqueos, conversión de unidades del SP), **When** se lee su código, **Then** conserva un
   comentario que explica el porqué.

---

### Edge Cases

- Un nombre nuevo choca con uno existente: ya resuelto por el usuario (Movimiento del dominio → MovimientoDomain;
  namespace Domain.Ensamble → Domain.Calculo). Cualquier otro choque detiene la implementación y se pregunta.
- Un comentario mezcla un porqué válido con una referencia a una spec: se conserva el porqué y se quita la referencia.
- El front y el servicio cambian a la vez: cambio de golpe coordinado, sin convivencia de rutas viejas (ver Clarifications).
- Un mensaje de error lo compara una prueba por texto: la prueba se actualiza al texto nuevo, sin cambiar el código de
  estado.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El concepto «documento de consumo» MUST llamarse «EnsamblePOS» en código, rutas (`/api/ensambles/pos`), contratos y DTOs del
  servicio, y en la pantalla del front. Los mensajes de error y validación visibles al usuario usan redacción genérica (p. ej. «el ensamble»,
  «registro») sin la palabra «documento» ni el acrónimo POS.
- **FR-002**: El dominio MUST renombrarse así: `EnsambleCafeteria` y `DocumentoEnsamble` → `EnsamblePos`; namespace
  `Domain.Ensamble.Documento` → `Domain.EnsamblePos`; `EstadoDocumento` → `EstadoEnsamblePos`; `IdDocumento`
  (propiedad C# y DTO `IdEnsamblePos`, campo JSON `idEnsamblePos`) → `IdEnsamblePos` / `idEnsamblePos`; namespace `Domain.Ensamble` → `Domain.Calculo`; `Movimiento` →
  `MovimientoDomain`; `DetalleMovimiento` → `DetalleMovimientoDomain`. `IdEnsamble` (registro de Pro_Ensamble) no
  cambia.
- **FR-003**: `CargarDocumentoAsync` y `ValidarDocumentoAsync` MUST llamarse `CargarEnsamblePosAsync` y
  `ValidarEnsamblePosAsync`.
- **FR-004**: La carpeta `Infrastructure/Legado` MUST unirse a `Infrastructure/Persistence` (`Modelos/`,
  `Configuraciones/`), y `AddLegado()` MUST llamarse `AddPersistencia()`.
- **FR-005**: Los modelos MUST perder el posfijo: `MovimientoLegado` → `Movimiento`, `MovimientoDetalleLegado` →
  `MovimientoDetalle`, `EnsambleLegado` → `Ensamble`, `ArticuloLegado` → `Articulo`, `EntidadLegado` → `Entidad`,
  `UsuarioLegado` → `Usuario`, `ExistenciaLegado` → `Existencia`, `FormulacionLegado` → `Formulacion`,
  `LineaFormulacionLegado` → `LineaFormulacion`, `TipoMovLegado` → `TipoMovimiento`, `OpcionPosLegado` →
  `OpcionPos`, `BitacoraNegativaLegado` → `BitacoraExistenciaNegativa`; `*LegadoConfiguration` → `*Configuration`.
- **FR-006**: Las implementaciones MUST llamarse: `ExistenciasLegado` → `Existencias`, `MovimientosInventarioLegado`
  → `MovimientosInventario`, `FormulacionesLegado` → `Formulaciones`, `CatalogoArticulosLegado` →
  `CatalogoArticulos`, `ConfiguracionOpcionesLegado` → `ConfiguracionOpciones`, `TiposOpcionLegado` → `TiposOpcion`.
  Los demás tipos de la carpeta que hoy terminan en «Legado» (p. ej. los de unidad de medida de la 007) siguen la
  misma regla: se quita el posfijo.
- **FR-007**: Tablas, columnas y migraciones ya generadas MUST NOT cambiar; los mapeos conservan los nombres de la
  base. Si EF genera una migración nueva, MUST salir vacía.
- **FR-008**: El comportamiento MUST NOT cambiar: mismas reglas, códigos de estado, cálculos y cifras; solo cambian
  los nombres (y los textos de mensajes, por FR-001).
- **FR-009**: Los comentarios del código (producción y pruebas, sin migraciones) MUST seguir el estándar
  documentacion-comentarios: solo el porqué de reglas no evidentes, workarounds y contratos públicos; sin referencias
  a specs, planes, tareas, features, constitución, secciones del documento, personas o sesiones; sin comentarios que
  repitan el código, mecánica básica del lenguaje, código muerto comentado ni XML docs extensos en miembros privados.
- **FR-010**: Todo comentario que mencione «Legado» o «documento» MUST reescribirse con los nombres nuevos o
  eliminarse.
- **FR-011**: Los contratos de las features 002–007 MUST actualizarse con las rutas y campos nuevos, y el front MUST
  recibir el contrato nuevo antes del cambio del servicio.

### Key Entities

- **EnsamblePOS** (antes documento de consumo): misma información y estados (borrador, aplicado, eliminado).
- **Modelos de datos de MIX3**: mismos datos, nombres neutrales.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 coincidencias de «Legado» en nombres de tipos, archivos, carpetas, métodos y variables del servicio
  (sin contar migraciones ya generadas).
- **SC-002**: 0 rutas, campos JSON o mensajes del servicio con «documento»; la pantalla muestra «EnsamblePOS».
- **SC-003**: El 100 % de las pruebas pasan con las mismas cifras (90.27024; 14 líneas / 90.27025; 87.20401 /
  87.20402) y los mismos códigos de estado.
- **SC-004**: 0 comentarios con FR-, SC-, T0nn, R#, «feature 00», «constitución», «principio», «§», «Gemini» o
  «Legado».
- **SC-005**: 0 cambios de esquema: ninguna migración nueva con contenido.

## Assumptions

- Rutas HTTP (`/api/ensambles/pos`), campo JSON del id (`idEnsamblePos`), transición de cambio de golpe coordinado con el front y mensajes de error con redacción genérica sin «documento» ni acrónimo POS: decididos y consolidados en Clarifications.
- Los nombres de tablas y columnas de la base (`Pro_EnsambleCaf`, `IdDocumento`, tablas de MIX3) se conservan.
- La constitución se enmienda antes (PATCH) para nombrar la carpeta y el concepto nuevos; sus reglas no cambian.
- Si la limpieza de comentarios ya la hizo otra herramienta antes de implementar, esta feature solo la verifica (SC-004)
  y limpia lo que falte.
- El cambio del front lo hace la sesión ensamble-front con el contrato nuevo; esta feature define el servicio y el
  contrato.
- Se ejecuta después de las features 006 y 007, ya implementadas.
