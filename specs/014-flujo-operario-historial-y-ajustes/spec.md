# Feature Specification: Flujo directo de operario, historial sin revisión y ajustes de catálogo/cálculo

**Feature Branch**: `014-flujo-operario-historial-y-ajustes` | **Date**: 2026-12-07 | **Status**: Deployed to Production (retrospective SpecKit sync)
**Input**: Consolidación en SpecKit de los cambios de backend implementados y desplegados después de `013-revision-destino-ensamble` en `mix4-product-assembly-service` (commits `0544a0b`, `2a52f12`, `5b25b8c`).
**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md` (sincronizado con esta feature).

## Contexto y decisiones registradas

- Se retiró el modelo de «envío a revisión + validación/rechazo + auto-aplicación a las 6:00 p. m.» de la feature `013`. El operario de cafetería aplica directamente o marca **Completado** el ensamble cuando faltan existencias, indicando siempre el código de colaborador del responsable.
- Se conservan las columnas de revisión en SQL Server (`EstadoRevision`, `TipoMotivoRevision`, `MotivoRechazo`, `IdUsuarioRevision`, `IdUsuarioMix4Revision`, `FechaRevision`) y las rutas/claves internas (`/api/ensambles/pos/revision/historial`, `EnsamblePos:RolRevision`) por compatibilidad con BD y configuración sin requerir migración destructiva.
- El claim de Mix4 Core para consultar el historial es `INV_ensamblePos.validar` (en minúscula en configuración y constante por defecto `RolRevisionPorDefecto`, comparado *case-insensitive* en el servidor).

---

## User Scenarios & Testing

### User Story 1 - El operario aplica o completa el ensamble con responsable obligatorio (Priority: P1)

El operario de cafetería crea y edita un borrador, y al finalizar elige **Aplicar** (si hay existencias) o **Completar** (si faltan existencias). No se puede aplicar ni completar sin código de colaborador válido (salvo al aplicar un `Completado` que ya tiene responsable guardado). El código nunca se almacena ni se expone en respuestas, logs ni tickets. Un ensamble `Completado` queda bloqueado contra edición/eliminación y puede aplicarse más adelante cuando haya existencias. Solo se puede imprimir ticket en `Completado` o `Aplicado` y únicamente si tiene responsable asignado.

**Acceptance Scenarios**:

1. **Given** un borrador válido con existencias suficientes, **When** el operario ejecuta `POST /api/ensambles/pos/{id}/aplicar` con `codigoEmpleado` de un colaborador de alta, **Then** se generan los 5 movimientos (23, 22, 50, 51 y motivo), el ensamble pasa a `Aplicado` y se registran responsable y usuario/fecha de aplicación.
2. **Given** un borrador válido con faltantes de existencia, **When** el operario ejecuta `POST /api/ensambles/pos/{id}/completar` con `codigoEmpleado` válido, **Then** pasa a estado `Completado` (`3`), se registran responsable y usuario/fecha de completado, y se bloquean edición y eliminación.
3. **Given** un ensamble en estado `Completado` con responsable guardado y existencias ya disponibles, **When** el operario lo aplica sin enviar un nuevo código (o enviando uno nuevo), **Then** reutiliza el responsable guardado (o valida el nuevo) y pasa a `Aplicado`.
4. **Given** un ensamble en borrador o sin `IdResponsable`, **When** se consulta `GET /api/ensambles/pos/{id}/ticket`, **Then** el backend responde `422 Unprocessable Entity`.

### User Story 2 - Historial de solo lectura sin flujo de revisión ni auto-aplicación (Priority: P1)

Se eliminan por completo los endpoints, comandos y worker de revisión, validación, rechazo, confirmación de lectura, guardado suelto de responsable y auto-aplicación. El historial muestra en solo lectura todos los ensambles `Aplicado` y `Completado` de las bodegas autorizadas.

**Acceptance Scenarios**:

1. **Given** un usuario con rol `INV_ensamblePos.validar`, **When** consulta `GET /api/ensambles/pos/revision/historial`, **Then** obtiene los ensambles `Aplicado` y `Completado` de sus bodegas asignadas, filtrables por `Estado` (`Aplicado` / `Completado`) y `TipoFecha` (`creacion` / `aplicacion`), con resumen `TotalEnsambles`, `TotalCompletados`, `TotalAplicados` y `CostoAplicado`.
2. **Given** un ensamble `Aplicado` o `Completado` de una bodega asignada, **When** se consulta `GET /api/ensambles/pos/revision/historial/{id}`, **Then** se devuelve el detalle en solo lectura (incluyendo materias primas descargadas si está aplicado).
3. **Given** los endpoints obsoletos (`/enviar-revision`, `/validar`, `/rechazar`, `/confirmar-lectura`, `/responsable`, `/revision`, `/revision/{id}`), **When** se revisa el servicio, **Then** ya no existen ni se ejecuta ningún worker de auto-aplicación.

### User Story 3 - Bodegas del Historial filtradas por catálogo de destinos permitidos (Priority: P1)

En Historial solo se muestran y autorizan las bodegas asignadas al usuario en Mix3 que **además** estén configuradas como destinos permitidos (`Destinos:TiposEntidad` / `Destinos:Entidades`).

**Acceptance Scenarios**:

1. **Given** un usuario asignado en `Gen_BusquedaBodegas @TipoBusqueda = 4` a `Gth` y `ParqueCentral`, pero solo `Gth` está en `Destinos:Entidades`, **When** consulta Historial, **Then** `destinosAsignados` solo devuelve `[Gth]` y filtrar por `ParqueCentral` responde `403 Forbidden`.

### User Story 4 - Tolerancia de cuadre proporcional a la cantidad del ítem (Priority: P1)

Incrementar la cantidad de un platillo (p. ej. 4, 5, 6, 7, 10, 50, 100) no debe provocar falsos positivos de `"el costo formulado no cuadra con las materias primas"` por redondeo a 5 decimales del costo unitario.

**Acceptance Scenarios**:

1. **Given** un ítem con fórmula autorizada y cantidad `Q` (`4, 5, 6, 7, 10, 50, 100`), **When** `CalculadoraEnsamble.Calcular` verifica el cuadre, **Then** la tolerancia por ítem es `0.00001` si `Q == 1` y `0.00001 + 0.000005 × Q` en caso contrario (suma total redondeada con `Redondeo.A5`), por lo que el redondeo normal cuadra y `EsAplicable` es `true`.
2. **Given** dos ítems que comparten un mismo insumo con costos distintos (descuadre real), **When** se calcula o se intenta aplicar/completar, **Then** `Cuadre.Verificar` sigue detectando el descuadre y rechaza con `"el costo formulado no cuadra con las materias primas"`.

### User Story 5 - Platillos con fórmula autorizada sin opciones POS (Priority: P1)

Artículos activos de categoría `19` con fórmula autorizada (`IdEstado == 4`), como `Moshito Navideno` (`IdArticulo = 28716`), deben poder seleccionarse y ensamblarse aunque no tengan registros en `Pos_Opcion`.

**Acceptance Scenarios**:

1. **Given** un artículo activo con `IdCategoriaArticulo == 19` y fórmula autorizada (`IdEstado == 4`) sin registros en `Pos_Opcion`, **When** se busca en `GET /api/ensambles/catalogos/platos-fuertes`, **Then** aparece en el listado.
2. **Given** ese mismo artículo, **When** se consulta `GET /api/ensambles/catalogos/platos-fuertes/{id}/opciones`, **Then** responde `200 OK` con `[]`.
3. **Given** ese mismo artículo, **When** se agrega a un ensamble o se calcula la vista previa, **Then** `ConfiguracionPlatillo.EsPlatoFuerte` evalúa a `true` (`TieneFormulaAutorizada`) y la operación procede normalmente.

---

## Edge Cases

- **Código de colaborador ausente o dado de baja**: no se puede aplicar ni completar sin código de colaborador válido:
  - En `POST /completar`, la ausencia de `codigoEmpleado` responde `400 Bad Request` (`CompletarEnsamblePosValidator`).
  - En `POST /aplicar` sobre un borrador sin `codigoEmpleado`, responde `422 Unprocessable Entity` (`AplicarEnsamblePosHandler`, `ReglaNegocioException`, respetando Principio VI porque un `Completado` sí puede omitirlo para reutilizar su `IdResponsable`).
  - Si `codigoEmpleado` no corresponde a un colaborador de alta, ambos endpoints responden `422 Unprocessable Entity` sin modificar estado ni existencias.
- **Completar sin faltantes**: si un borrador ya tiene existencias suficientes, `POST /completar` responde `422` indicando que puede aplicarse directamente.
- **Cantidades fraccionarias en `Cuadre.Verificar`**: cuando `Cantidad != 1` (incluidas cantidades fraccionarias como `0.5` o `1.5`), aplica `0.00001 + 0.000005 × Cantidad` y el total de tolerancia se redondea con `Redondeo.A5`.
- **Platillo categoría `19` sin `AliasPos`**: tanto `ObtenerOpcionesPlatilloHandler` como `ConfiguracionOpciones` omiten `Pos_BusquedaOpcion` y devuelven opciones vacías sin error siempre que tenga fórmula autorizada.

---

## Functional Requirements

- **FR-001**: `POST /api/ensambles/pos/{id}/aplicar` y `POST /api/ensambles/pos/{id}/completar` MUST exigir código de colaborador válido (o responsable guardado al aplicar un `Completado`), respondiendo `400` por forma inválida (incluido `codigoEmpleado` vacío en `completar`) y `422` por borrador sin `codigoEmpleado` en `aplicar`, colaborador dado de baja, faltantes al aplicar o ausencia de faltantes al completar.
- **FR-002**: `GET /api/ensambles/pos/{id}/ticket` MUST permitir solo ensambles `Completado` o `Aplicado` con `IdResponsable != null`, respondiendo `422` en caso contrario.
- **FR-003**: `GET /api/ensambles/pos/revision/historial` y `GET /api/ensambles/pos/revision/historial/{id}` MUST exigir rol `INV_ensamblePos.validar` (comparado *case-insensitive*) y listar/detallar ensambles `Aplicado` y `Completado` únicamente de la intersección entre `Gen_BusquedaBodegas @TipoBusqueda = 4` y `ConfiguracionEntidades.DestinoPermitido()`, respondiendo `403` si se solicita un destino no autorizado.
- **FR-004**: El resumen de historial MUST devolver `TotalEnsambles`, `TotalCompletados`, `TotalAplicados` y `CostoAplicado`; los endpoints y worker de revisión/observaciones/auto-aplicación MUST permanecer eliminados.
- **FR-005**: `Cuadre.Verificar` MUST calcular la tolerancia como `A5(Σ (Cantidad == 1 ? 0.00001 : 0.00001 + 0.000005 × Cantidad))` sobre ítems con fórmula (incluidas cantidades fraccionarias).
- **FR-006**: `ObtenerPlatosFuertesHandler`, `ObtenerOpcionesPlatilloHandler`, `ConfiguracionOpciones` y `ConfiguracionPlatillo` MUST permitir artículos activos de categoría `19` con fórmula autorizada (`IdEstado == 4`) sin exigir filas en `Pos_Opcion` ni `AliasPos` no vacío.

---

## Success Criteria

- **SC-001**: `Domain.Tests` pasa 100% (`260/260`), incluyendo pruebas de regresión de `Cuadre.Verificar` para cantidades `4, 5, 6, 7, 10, 50, 100` y `ConfiguracionPlatillo.EsPlatoFuerte` sin opciones.
- **SC-002**: `Features.Tests` cubre y aprueba las suites afectadas (`Revision` 21/21, `AplicarEnsamblePosTests`+`VistaPreviaTests` 56/56, `ObtenerPlatosFuertesTests`+`ObtenerOpcionesPlatilloTests` 22/22, `ConfiguracionOpcionesTests`+`AgregarRenglonTests` 12/12).
- **SC-003**: En producción (`mix`), artículos categoría `19` con fórmula autorizada y sin opciones en `Pos_Opcion` (p. ej. `Moshito Navideno`, `IdArticulo = 28716`) aparecen en el catálogo de platos fuertes y permiten crear y aplicar ensambles.
- **SC-004**: `docs/Ensamble_de_Combos_POS.md` y `.specify/memory/constitution.md` (v4.0.0) quedan sincronizados con el comportamiento en producción.
