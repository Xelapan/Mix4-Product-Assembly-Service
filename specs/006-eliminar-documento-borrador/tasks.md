# Tasks: Eliminar documento de consumo en borrador

**Input**: `specs/006-eliminar-documento-borrador/` (plan.md, spec.md, research.md, data-model.md, contracts/api.md,
quickstart.md)

**Tests**: TDD estricto (constitución XIV). Cada prueba se escribe y se ejecuta en **rojo**, y se anota el mensaje de
fallo, antes de su implementación. Las tareas `[Regresión]` protegen comportamiento que ya existe o que llega por otra
tarea; pueden nacer en verde y se anota.

**Antes de empezar**: detén el servicio local (bloquea el `.exe` y las pruebas no compilan). Las pruebas de
integración solo usan contenedores; nunca MIXJulio.

## Format: `[ID] [P?] [Story] Descripción (requisito)`

---

## Phase 1: Setup

- [x] T001 Fijar en las fábricas de prueba los tipos de entidad, para que las pruebas no dependan de `appsettings.json`. Decisión del usuario (2026-10-28): `Origen:TiposEntidad = [4, 5]` y `Destinos:TiposEntidad = [4, 5, 19]` (incluyendo 19 para soportar GTH 70373 según `docs/Ensamble_de_Combos_POS.md`).
  - Agregar las claves al `AddInMemoryCollection` de `tests/Features.Tests/Infraestructura/ApiFactory.cs`, `Seguridad/AutorizacionCafeteriaTests.cs` y `Comun/PipelineTests.cs`.
  - Línea base de pruebas:
    - `dotnet test tests/Features.Tests --filter "Category!=Manual"`: 211 superadas, 0 con error.
    - `dotnet test tests/Domain.Tests`: 198 superadas, 0 con error.
- [x] T002 Agregar a `appsettings.json` la sección `"Eliminacion": { "SoloCreador": false }`, junto a `Origen`/`Destinos`, sin tocar las demás claves (FR-006, R4).

---

## Phase 2: Foundational (dominio y persistencia; bloquea todas las historias)

### Dominio: `Eliminar` y sus reglas

- [x] T003 [P] Pruebas de dominio en rojo en `tests/Domain.Tests/EnsambleCafeteria/EliminarTests.cs`, siguiendo el estilo de `EncabezadoTests.cs`/`AplicarTests.cs` (FR-001, FR-003):
  - Fallo confirmado en rojo: 9 pruebas con `System.NotImplementedException`.
- [x] T004 Implementar en `Domain/Ensamble/Documento/EnsambleCafeteria.cs` hasta que T003 pase (data-model):
  - propiedades `DateTime? Debaja` e `int? IdUsuarioBajaMix4` con setter privado;
  - `bool EsActivo => Debaja == null`;
  - método `Eliminar(DateTime fecha, int? idUsuarioMix4)`, que primero comprueba que no esté eliminado, luego llama a `AsegurarBorrador()` y después asigna;
  - extender `AsegurarBorrador()` (o un `AsegurarActivo()` que llamen todos los métodos de cambio y `Aplicar`) para rechazar un documento eliminado.

  Sin referencias a infraestructura.

### Persistencia: columnas, token, filtro global y migración

- [x] T005 [P] Prueba en rojo en `tests/Features.Tests/EnsambleCafeteria/EliminarPersistenciaTests.cs`, con su propia colección `"Eliminar"` sobre `BaseDatos004Fixture` + `ApiFactoryAplicar` (FR-001, FR-004, R1, R3):
  - un documento guardado con `Eliminar(...)` persiste `Debaja` e `IdUsuarioBajaMix4`, leídos con `IgnoreQueryFilters()` y `AsNoTracking`;
  - `db.Documentos.CountAsync(d => d.IdDocumento == id)` devuelve 0 sin `IgnoreQueryFilters()`;
  - el modelo de EF marca `Debaja` y `Estado` como tokens de concurrencia (`IsConcurrencyToken`).
- [x] T006 Implementar en `Infrastructure/Persistence/Configuraciones/EnsambleCafeteriaConfiguration.cs` hasta que T005 pase:
  - `Debaja` → columna `Debaja` `datetime` NULL, `.IsConcurrencyToken()`;
  - `IdUsuarioBajaMix4` → `int` NULL;
  - `builder.HasQueryFilter(d => d.Debaja == null)`, con un comentario que cite R1.
- [x] T007 Generar la migración `dotnet ef migrations add EnsambleCaf_EliminarDocumento` en `Infrastructure/Persistence/Migraciones/` y verificar que `Up` solo tenga `AddColumn` de `Debaja` (`datetime`, nullable) y de `IdUsuarioBajaMix4` (`int`, nullable) sobre `Pro_EnsambleCaf`, y que `Down` solo tenga los dos `DropColumn`. Si aparece otra operación, detenerse y reportar. Ejecutar T005 en verde con el contenedor migrado.
- [x] T008 [P] Regla de arquitectura en rojo en `tests/Domain.Tests/Arquitectura/ReglasEliminarTests.cs`, siguiendo el estilo de `ReglasConsultasTests.cs` (R1): ningún archivo de `Features/` contiene `IgnoreQueryFilters`. Debe fallar con un archivo de prueba temporal que lo use y pasar al quitarlo; anotar las dos corridas. Con el código actual pasa (`[Regresión]` de la regla).

**Checkpoint**: dominio y persistencia listos; el filtro global ya oculta los eliminados en todas las lecturas.

---

## Phase 3: User Story 1 - Eliminar un borrador (Priority: P1) 🎯 MVP

**Goal**: `DELETE /api/ensambles/documentos/{id}` → 204 con borrado lógico, invisible después.

**Independent Test**: crear un borrador con renglones (POST de la 002), eliminarlo, comprobar `Debaja` y la ausencia
en el listado, y que inventario y legado no cambian.

### Slice y endpoint

- [x] T009 [US1] Pruebas en rojo en `tests/Features.Tests/EnsambleCafeteria/EliminarDocumentoTests.cs` (colección `"Eliminar"`) (FR-001, FR-002, SC-001, SC-004):
  - Fallo confirmado en rojo: 2 pruebas con `HttpStatusCode.MethodNotAllowed`.
- [x] T010 [US1] Crear el slice en `Features/EnsambleCafeteria/EliminarDocumento/` siguiendo `EliminarRenglon/` y `AplicarDocumento/` hasta que T009 pase (FR-001, R2, R5):
  - `EliminarDocumentoCommand(int IdDocumento) : ICommand`;
  - `EliminarDocumentoValidator` con `IdDocumento > 0`;
  - `EliminarDocumentoHandler`: `autorizacion.CargarDocumentoAsync` (404 si no existe, es de otra bodega o está eliminado); `documento.Eliminar(reloj.Ahora…, usuarioActual.IdUsuarioMix4)` con `IRelojGuatemala`, igual que `AplicarDocumentoHandler`; `SaveChangesAsync`;
  - `EliminarDocumentoEndpoint` (`IFeatureModule`): `app.MapDelete("/documentos/{id:int}", …)` → `Results.NoContent()`.
- [x] T011 [P] [US1] Pruebas `[Regresión]` en `tests/Features.Tests/EnsambleCafeteria/DocumentoEliminadoInvisibleTests.cs` (colección `"Eliminar"`), con un borrador eliminado por el endpoint de T010. Deben pasar por el filtro global de T006; si alguna nace en verde, anotarlo (FR-004, SC-003):
  - `GET /api/ensambles/documentos/{id}`, `GET …/materias-primas`, `PUT …/encabezado`, `POST …/renglones`, `PUT …/renglones/{idRenglon}`, `DELETE …/renglones/{idRenglon}`, `POST …/vista-previa` y `POST …/aplicar` responden 404;
  - después de cada intento, `Debaja` no cambió y no hay filas nuevas en el legado;
  - `GET /api/ensambles/documentos` con el rango de fechas del documento no lo incluye, y `total` baja en 1 respecto al listado antes de eliminar.
  - Nota: Nació en verde gracias al filtro global de EF.

**Checkpoint**: US1 funcional (MVP): eliminar y ocultar.

---

## Phase 4: User Story 2 - Rechazos (Priority: P1)

**Goal**: solo se eliminan borradores activos de bodegas asignadas; gana la primera operación.

**Independent Test**: intentar eliminar un aplicado, uno ya eliminado y uno de una bodega ajena; los tres se rechazan
sin cambios.

- [x] T012 [P] [US2] Pruebas en rojo en `tests/Features.Tests/EnsambleCafeteria/EliminarDocumentoRechazosTests.cs` (colección `"Eliminar"`) (FR-003, FR-004, FR-005, SC-002):
  - un documento aplicado (aplicado con el endpoint de la 004 y la siembra `Siembra1052`) → 422 ProblemDetails, con `Debaja` null y `Estado` aplicado intactos;
  - eliminar dos veces → la segunda da 404 y conserva la primera `Debaja`;
  - el usuario B elimina un documento de una bodega asignada solo al usuario A → 404, sin cambios;
  - sin token → 401;
  - `id = 0` → 400.
  - Nota: Nació en verde gracias al diseño previo en T004 y T010.
- [x] T013 [US2] Ajustar `EliminarDocumentoHandler` hasta que T012 pase. Lo esperado es que pase con T004/T010; si alguna prueba nace en verde, anotarlo como `[Regresión]`.
  - Confirmado: pasó directamente con la implementación de T004 y T010 (`[Regresión]`).
- [x] T014 [US2] Pruebas de concurrencia en rojo en `tests/Features.Tests/EnsambleCafeteria/EliminarDocumentoConcurrenciaTests.cs` (colección `"Eliminar"`, patrón de las pruebas de concurrencia de la 004) (FR-007, R3, aprobado: gana el primero):
  - Fallo confirmado en rojo: 20 solicitudes paralelas devuelven 500 por DbUpdateConcurrencyException no manejada; carrera aplicar vs eliminar devuelve 422 en vez de 404 al perder aplicar contra eliminar.
- [x] T015 [US2] Implementar hasta que T014 pase (R3):
  - en `EliminarDocumentoHandler` y en `Features/EnsambleCafeteria/AplicarDocumento/AplicarDocumentoHandler.cs`, capturar `DbUpdateConcurrencyException` en `SaveChangesAsync`;
  - volver a leer el estado real sin rastreo con un método nuevo de `IAutorizacionCafeteria`/`AutorizacionCafeteria`, por ejemplo `ObtenerEstadoRealAsync(id)`, que use `IgnoreQueryFilters()` fuera de `Features/` (regla T008);
  - lanzar `NoEncontradoException` si quedó eliminado, o `ReglaNegocioException("El documento ya fue aplicado.")` si quedó aplicado;
  - sin reintentos;
  - mantener verdes las pruebas de concurrencia de la 004.

**Checkpoint**: US1 y US2 completas.

---

## Phase 5: User Story 3 - Regla del creador, desactivada (Priority: P2)

**Goal**: `Eliminacion:SoloCreador` controla si solo el creador puede eliminar.

**Independent Test**: con la clave en false, B elimina un borrador de A; con true, B recibe 403 y A puede eliminarlo.

- [x] T016 [P] [US3] Pruebas en rojo en `tests/Features.Tests/EnsambleCafeteria/EliminarDocumentoCreadorTests.cs` (colección `"Eliminar"`). Un `ApiFactoryAplicar` con `Eliminacion:SoloCreador` sobrescrito por `AddInMemoryCollection`, como `ApiFactory.cs`. Dos usuarios con la misma bodega asignada (sembrar la asignación en la infraestructura de pruebas si no existe, sin tocar archivos de la 002) (FR-006):
  - Fallo confirmado en rojo: con SoloCreador = true devolvía 204 en vez de 403 Forbidden.
- [x] T017 [US3] Implementar en `EliminarDocumentoHandler` hasta que T016 pase (R4):
  - leer `configuration.GetValue("Eliminacion:SoloCreador", false)` en cada solicitud;
  - después de `CargarDocumentoAsync` y antes de `Eliminar`, si está activa y `!string.Equals(usuarioActual.IdUsuarioMix3, documento.IdUsuario, StringComparison.OrdinalIgnoreCase)`, lanzar `AccesoDenegadoException("Solo quien creó el documento puede eliminarlo.")`.

---

## Phase 6: Polish & Cross-Cutting

- [x] T018 [P] Agregar la fila `EliminarDocumento | DELETE /api/ensambles/documentos/{id} | — | 204` a `specs/002-captura-documento-consumo/contracts/api.md`, con un enlace a `specs/006-eliminar-documento-borrador/contracts/api.md`. En `specs/005-consultas-documentos-ensambles/contracts/api.md`, agregar una nota: los eliminados no aparecen y responden 404 (contrato).
- [x] T019 [P] Actualizar `quickstart.md` de la 006 con los resultados reales: conteos, migración verificada y corridas de concurrencia.
- [x] T020 Ejecutar `dotnet test tests/Domain.Tests` y `dotnet test tests/Features.Tests --filter "Category!=Manual"` completos y compararlos con la línea base de T001 (con los tipos 4 y 5 ya fijados en las fábricas); ningún fallo nuevo. Ejecutar `dotnet ef migrations script` de la migración anterior a `EnsambleCaf_EliminarDocumento` y confirmar que solo agrega las dos columnas (quickstart).
  - Verificado:
    - Domain.Tests: 208 superadas, 0 con error (10 nuevas respecto a la línea base de 198).
    - Features.Tests: 227 superadas, 0 con error (16 nuevas respecto a la línea base de 211).
    - Script de migración verificado: solo agrega `Debaja` e `IdUsuarioBajaMix4` sobre `Pro_EnsambleCaf`.
- [x] T021 Avisar a la sesión `ensamble-front`, con el contrato final: 204, 404 (incluido eliminar dos veces o perder ante aplicar), 422 al eliminar un aplicado y 403 de la regla del creador.

---

## Dependencies & Execution Order

- Setup (T001–T002) → Foundational (T003–T008) → US1 (T009–T011) → US2 (T012–T015) → US3 (T016–T017) → Polish (T018–T021).
- T003 → T004; T005 → T006 → T007; T008 es independiente.
- T009 → T010 → T011; T012 → T013; T014 → T015; T016 → T017.
- US2 y US3 dependen del slice de US1 (T010); US3 no depende de US2.
- Todas las pruebas de integración usan la colección `"Eliminar"` (un contenedor y ejecución secuencial dentro de la colección).

### Parallel Opportunities

- T003 ∥ T005 ∥ T008: archivos distintos, todos en rojo antes de implementar.
- T011 ∥ T012 ∥ T016: archivos de prueba distintos, una vez hecho T010.
- T018 ∥ T019.

## Implementation Strategy

1. **MVP**: Phase 1 + 2 + US1 (T001–T011). Ya se puede eliminar y el documento queda invisible.
2. US2: rechazos y concurrencia (gana el primero).
3. US3: regla del creador apagada por defecto.
4. Polish: contratos, quickstart, regresión completa y aviso al front.

## Notes

- Requisitos → tareas:

  | Requisito | Tareas |
  |---|---|
  | FR-001 | T003, T004, T005, T009, T010 |
  | FR-002 | T009 |
  | FR-003 | T003, T012 |
  | FR-004 | T005, T006, T011, T012 |
  | FR-005 | T012 |
  | FR-006 | T002, T016, T017 |
  | FR-007 | T014, T015 |
  | FR-008 | No requiere tarea: las respuestas no cambian |
  | SC-001 | T009 |
  | SC-002 | T012 |
  | SC-003 | T011 |
  | SC-004 | T009 |
  | SC-005 | Front (T021) |
- No se modifican SPs ni tablas legadas, y no se agregan paquetes.
