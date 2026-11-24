---

description: "Tareas de la feature 005 · Consultas de documentos de consumo"
---

# Tasks: Consultas de documentos de consumo

**Input**: `specs/005-consultas-documentos-ensambles/` (plan.md, spec.md, research.md, data-model.md,
contracts/api.md, quickstart.md). Fuente de verdad: `docs/Ensamble_de_Combos_POS.md` §5 y §6 (sin 05.04).

**Tests**: TDD estricto. Cada test se ejecuta y se confirma **en rojo** (aserción, compilación o 404 de
ruta inexistente) antes de la tarea que lo pone en verde. Las marcadas **[Regresión]** nacen en verde.
Si una cifra del documento no cuadra, detenerse y preguntar.

**Reglas para quien implementa**:
- Consultas `IQuery<T>`, LINQ con `AsNoTracking`; ningún handler instancia `EnsambleCafeteria` ni llama
  `SaveChanges`; sin SQL en string; montos con `Monto` en memoria. Objetos de valor del documento según
  research R2b.
- Archivos de la 002 aprobados: `Common/Security/IUsuarioActual.cs`, `Common/Security/UsuarioActual.cs`,
  `Domain/Ensamble/Documento/EnsambleCafeteria.cs`,
  `Infrastructure/Persistence/Configuraciones/EnsambleCafeteriaConfiguration.cs`,
  `Features/EnsambleCafeteria/CrearEnsambleCaf/CrearEnsambleCafHandler.cs`. Ningún otro.
- No modificar la 001, SPs ni tablas de Mix3. Sin paquetes nuevos. `MIXJulio` solo en lectura y solo para
  verificar la estructura de `aspnet_Users` (T005), con la cadena en la variable `MIX_LEGADO_CONNECTION`;
  nunca escribirla en archivos.
- Usuarios de prueba: A = bodega 59 (Esperanza), B = 269, sin asignaciones = todas las cafeterías.

## Format: `[ID] [P?] [Story] Descripción (requisito)`

---

## Phase 1: Setup (datos semilla e infraestructura de pruebas)

- [X] T001 Crear `tests/Features.Tests/Esquema/legado-005.sql` con `aspnet_Users` mínima (`UserId uniqueidentifier` PK, `UserName nvarchar(256) not null`), y `tests/Features.Tests/Infraestructura/RelojFijo.cs` (`TimeProvider` con instante fijo) (R3, R7)
- [X] T002 Crear `tests/Features.Tests/Infraestructura/ApiFactoryConsultas.cs : ApiFactoryAplicar` que reemplaza `TimeProvider` por `RelojFijo` del 26/10/2026 12:40 de Guatemala (18:40 UTC), y `ConsultasFixture.cs`: `BaseDatos004Fixture` propio de la colección xUnit `"Consultas"` que además carga `legado-005.sql` y, una sola vez, ejecuta `SiembraConsultas` en este orden: arrancar contenedor y esquemas → crear `ApiFactoryConsultas` sobre sí mismo → sembrar y aplicar el 1052 → sembrar el resto por SQL (R7)
- [X] T003 Crear `tests/Features.Tests/Infraestructura/SiembraConsultas.cs` (26/10/2026, Esperanza 59): (a) **1052** con `Siembra1052.ExistenciasEsperanzaAsync` + `Documento1052Async(59, UsuarioA, 70373)` con fecha 26/10/2026 12:40, aplicado con `POST /api/ensambles/documentos/{id}/aplicar` (token A); (b) **«1048»** por SQL: aplicado, motivo 46, observación «Taller servicio al cliente», 5 renglones, 07:55, con egreso 23, ingreso 22 (`TotalCosto` 61.40000), recepción 50 y entrega 51; (c) **«1057»** por SQL: borrador, motivo 43, 2 renglones, 16:10, usuario `d4444444-4444-4444-4444-444444444444`; (d) un documento aplicado de Parque Central (269) del 26/10/2026 por SQL; (e) filas de `aspnet_Users`: usuario A → «cajero.esperanza», `d4444444-…` → «cajero2.esperanza» (usuario B sin fila, para el caso «id en lugar de nombre»). Devuelve un record `EscenarioConsultas` con los ids generados (SC-001, SC-002)
- [X] T004 [P] Crear `tests/Features.Tests/Infraestructura/ConsultasSql.cs` con lecturas de verificación; reutilizar `Verificacion.SumaVerificacionAsync` para cero escrituras (FR-010)

---

## Phase 2: Foundational (id de Mix4 y usuarios de Mix3)

- [X] T005 Verificar en `MIXJulio`, solo lectura (`INFORMATION_SCHEMA.COLUMNS`), que `aspnet_Users` tiene `UserId uniqueidentifier` y `UserName`; si difiere, DETENERSE y preguntar. Si `MIX_LEGADO_CONNECTION` no está definida, DETENERSE y pedir al usuario que la defina o que confirme las columnas (no inventar la cadena ni escribirla en archivos). Crear `Infrastructure/Legado/Modelos/UsuarioLegado.cs` (`Guid UserId`, `string UserName`) y su configuración (`ToTable("aspnet_Users", t => t.ExcludeFromMigrations())`), DbSet `UsuariosMix3` en `EnsambleCafDbContext` (R3, constitución IX 3.4.0)
- [X] T006 Test en rojo `tests/Features.Tests/EnsambleCafeteria/CrearEnsambleCafIdMix4Tests.cs` (colección propia `"IdMix4"` con su propio `BaseDatosFixture`): token del test (mismos `Issuer`/`Audience`/`ClavePrueba` de `TokenPruebas`; claims `UserMix3Id` del usuario A, `name`, `ClaimTypes.NameIdentifier` = "3096") → `POST /api/ensambles/documentos` en 59 guarda `IdUsuarioMix4 = 3096`; token de `TokenPruebas` (sin el claim) → `NULL`; `NameIdentifier` = "abc" → 403 sin fila nueva (FR-011)
- [X] T007 Agregar `int? IdUsuarioMix4 { get; }` a `IUsuarioActual.cs` y en `UsuarioActual.cs` leer `ClaimTypes.NameIdentifier`: ausente → `null`; no entero → `AccesoDenegadoException("El identificador de usuario de Mix4 de la sesión no es válido.")`. En `EnsambleCafeteria.cs` agregar `public int? IdUsuarioMix4 { get; private set; }` y el parámetro final `int? idUsuarioMix4 = null` en `Crear`; mapear la columna en `EnsambleCafeteriaConfiguration.cs`; pasar `usuarioActual.IdUsuarioMix4` en `CrearEnsambleCafHandler.cs` (FR-011, R1)
- [X] T008 Generar la migración `EnsambleCaf_IdUsuarioMix4`: su `Up` solo contiene `AddColumn<int>("IdUsuarioMix4", "Pro_EnsambleCaf", nullable: true)` y su `Down` el `DropColumn`; nada sobre `aspnet_Users` ni otras tablas de Mix3. T006 en verde y todos los tests de 001–004 en verde (FR-011, constitución VIII, IX)

---

## Phase 3: User Story 1 - Listado de documentos (P1) 🎯 MVP

**Independent Test**: 26/10/2026 en Esperanza: el 1052 con todas sus columnas.

- [X] T009 [US1] Test en rojo `tests/Features.Tests/EnsambleCafeteria/Consultas/ListarDocumentosTests.cs` (colección `"Consultas"`, token A): `GET /api/ensambles/documentos?fechaInicio=2026-10-26&fechaFin=2026-10-26` → 200, `total` 3, orden 1057, 1052, 1048; el 1052 con fecha 2026-10-26T12:40, `usuario` «cajero.esperanza», `idUsuarioMix3` del usuario A, `idMotivo` 43 «Consumo Personal», `idDestino` 70373 «GTH», `renglones` 3, `costo` 90.27024, «Aplicado» y sus cuatro ids de movimiento; el 1057 «Borrador», `usuario` «cajero2.esperanza», costo y movimientos `null`; el 1048 «Aplicado» con costo 61.40000. Confirmar rojo (404 de ruta) (US1 1–2, FR-001, FR-004, FR-005, FR-008, SC-001)
- [X] T010 [P] [US1] Test en rojo en `ListarDocumentosTests.cs`: `estado=Borrador` → solo 1057; `idUsuarioMix3` de `d4444444-…` → solo 1057, también si se envía en mayúsculas (`D4444444-…`); `idMotivo=46` → solo 1048; `idDestino=70373` → solo 1052; `costoMin=90&costoMax=91` → solo 1052; `renglonesMin=5` → solo 1048; `idMovimiento` = egreso del 1052 → solo 1052; `idDocumento` del 1052 → solo 1052; `tamano=2&pagina=2` → 1 elemento, `total` 3; usuario sin asignaciones con `bodegas=59&bodegas=269` → documentos de las dos; documento de 269 (usuario B sin fila en `aspnet_Users`) → `usuario` = su id. Además, con un `DbCommandInterceptor` o el log de EF, comprobar que el SQL generado para `idDestino` e `idMotivo` contiene el filtro en el `WHERE` (sin evaluación en cliente) (US1 3–4, FR-002, FR-003, R2b)
- [X] T011 [P] [US1] Crear `Features/EnsambleCafeteria/Consultas/ListarDocumentos/ListarDocumentosDto.cs` (`DocumentoListadoDto`, `PaginaDto<T>`) y `ListarDocumentosProfile.cs` (fila de lectura → DTO) (FR-004, constitución V)
- [X] T012 [US1] Crear `ListarDocumentosQuery.cs` (filtros de contracts/api.md; `Pagina` 1 y `Tamano` 20 por defecto), `ListarDocumentosHandler.cs` y `ListarDocumentosEndpoint.cs` (`MapGet("/documentos")` con `[AsParameters]`): bodegas = las recibidas o `ObtenerBodegasPermitidasAsync`; LINQ `AsNoTracking` sobre `Documentos` con left join a `MovimientosInventario` por `IdIngreso` (costo) y conteo de renglones, proyectando a una fila con `Destino`, `Motivo` y `Observacion` completos; filtros de destino y motivo por igualdad del objeto; filtro `idUsuarioMix3` comparando `d.IdUsuario` con el Guid recibido convertido a texto en minúsculas formato «D» (`guid.ToString("D")`, como lo guarda la creación del documento); rango `Fecha >= inicio && Fecha < fin.AddDays(1)`; `CountAsync`; orden `Fecha` desc, `IdDocumento` desc; `Skip/Take`; después, una consulta por página a `Entidades`, `TiposMovimiento` y `UsuariosMix3` (ids de Mix3 convertidos a `Guid`) y `IMapper.Map` a `DocumentoListadoDto`. Sin validación de permisos todavía (T024). Hasta T009–T010 en verde (FR-001–FR-005, R2b, R3, R4)

---

## Phase 4: User Story 2 - Detalle y materias primas descargadas (P1)

**Independent Test**: el 1052 con 3 renglones y opciones y 14 materias primas por 90.27025.

- [X] T013 [US2] Test en rojo `tests/Features.Tests/EnsambleCafeteria/Consultas/ObtenerDetalleTests.cs`: `GET /api/ensambles/documentos/{id del 1052}` → encabezado (usuario, motivo, destino, observaciones «Consumo Personal - Almuerzo personal turno mañana», `fechaAplicado`, `idEnsamble`) y 3 renglones: Pollo a la Plancha ×4 (Porción ensalada mixta, Limonada cardamomo, Pan con ajo), Pollo a la Plancha ×2 (Porción ensalada mixta, Jugo Papaya, Pan sin mantequilla), Chuleta ×2 (Arroz, Ensalada mixta, Limonada cardamomo, Pan con ajo, Pan con mantequilla) (US2 1, FR-006, SC-002)
- [X] T014 [P] [US2] Crear `Features/EnsambleCafeteria/Consultas/ObtenerDetalle/ObtenerDetalleDto.cs` y `ObtenerDetalleProfile.cs` (FR-006)
- [X] T015 [US2] Crear `ObtenerDetalleQuery.cs`, `Handler.cs` y `Endpoint.cs` (`MapGet("/documentos/{id:int}")`): fila `AsNoTracking` con encabezado, `Renglones` y `Opciones` (R2b); nombres de platillo y opción desde `Articulos`, de destino, motivo y usuario en una segunda consulta; observación final = nombre del motivo + « - » + texto; inexistente → `NoEncontradoException`. Sin permisos todavía (T024). Hasta T013 en verde (FR-006)
- [X] T016 [US2] Test en rojo `tests/Features.Tests/EnsambleCafeteria/Consultas/ObtenerMateriasPrimasDescargadasTests.cs`: 1052 → `descargado` true, 14 líneas con `monto` = A5(cantidad × costo) (pechuga 1.21860 × 24.35200 = 29.67535; Pan Q0.50 24.00000 × 0.20328 = 4.87872), `total` 90.27025; 1057 → `descargado` false, sin líneas, total 0.00000 (US2 2–3, FR-007, FR-008, SC-002)
- [X] T017 [P] [US2] Crear `Features/EnsambleCafeteria/Consultas/ObtenerMateriasPrimasDescargadas/MateriasPrimasDescargadasDto.cs` y `MateriasPrimasDescargadasProfile.cs` (FR-007)
- [X] T018 [US2] Crear `ObtenerMateriasPrimasDescargadasQuery.cs`, `Handler.cs` y `Endpoint.cs` (`MapGet("/documentos/{id:int}/materias-primas")`): `IdEgreso` por proyección; líneas de `DetallesMovimiento` con nombre de `Articulos` vía `ProjectTo`; montos `Monto.De` y total en memoria. Hasta T016 en verde (FR-007, FR-008)

---

## Phase 5: Perfiles de AutoMapper

- [X] T019 [Regresión] Test `tests/Features.Tests/Perfiles/PerfilesConsultasTests.cs` con `AssertConfigurationIsValid` para `ListarDocumentosProfile`, `ObtenerDetalleProfile` y `MateriasPrimasDescargadasProfile`. Nace en verde porque los perfiles ya se usan; si alguno falla, corregirlo (constitución V)

---

## Phase 6: Validadores de filtros (forma)

- [X] T020 [US1] Test en rojo `tests/Features.Tests/EnsambleCafeteria/Consultas/ValidacionConsultasTests.cs`: sin `fechaInicio` o `fechaFin` → 400; `fechaInicio` > `fechaFin` → 400 (hoy 200 vacío); `tamano=0` y `101` → 400; `pagina=0` → 400; `costoMin` > `costoMax` y `renglonesMin` > `renglonesMax` → 400; `estado=Otro` → 400; `idUsuarioMix3` no Guid → 400; `bodegas=0` → 400; detalle y materias primas con id 0 → 400 (Edge Cases, data-model.md «Validación de forma»)
- [X] T021 [P] [US1] Crear `ListarDocumentosValidator.cs`: «`fechaInicio`, `fechaFin` requeridas; `fechaInicio ≤ fechaFin`», «`pagina` ≥ 1», «`tamano` 1–100», «ids > 0», «`idUsuarioMix3` Guid», «mínimo ≤ máximo», «`estado` Borrador o Aplicado» (FR-001–FR-003)
- [X] T022 [P] [US2] Crear `ObtenerDetalleValidator.cs` y `ObtenerMateriasPrimasDescargadasValidator.cs` (`IdDocumento > 0`); T020 en verde (FR-006, FR-007)

---

## Phase 7: User Story 3 - Autorización (P1)

- [X] T023 [US3] Test en rojo `tests/Features.Tests/EnsambleCafeteria/Consultas/SeguridadConsultasTests.cs` (token A, solo 59): listado con `bodegas=269` → 403 (hoy 200); detalle y materias primas de un documento de 269 → 404 (hoy 200); listado sin `bodegas` nunca incluye 269 (US3 2–3, FR-009, SC-003)
- [X] T024 [US3] Crear `Features/EnsambleCafeteria/Consultas/BodegasConsulta.cs` (bodegas pedidas vs asignadas: vacío → asignadas; alguna no asignada → `AccesoDenegadoException("No tiene permisos sobre la bodega {id}.")`) y usarla en `ListarDocumentosHandler`; en `ObtenerDetalleHandler` y `ObtenerMateriasPrimasDescargadasHandler` llamar primero `IAutorizacionCafeteria.ValidarDocumentoAsync`. Hasta T023 en verde (FR-009)
- [X] T025 [P] [US3] [Regresión] Test en `SeguridadConsultasTests.cs`: sin token las tres rutas → 401; suma de verificación igual antes y después de todas las consultas de la colección (US3 1, FR-010, SC-003)

---

## Phase 8: Polish

- [X] T026 [P] Test de arquitectura `tests/Domain.Tests/Arquitectura/ReglasConsultasTests.cs`: ningún archivo de `Features/EnsambleCafeteria/Consultas/` usa `SaveChanges`, `FromSql`, `SqlQuery`, `ExecuteSql`, `CargarDocumentoAsync` ni `EnsambleCafeteria.Crear`; ningún `Math.Round` fuera de `Redondeo` (constitución IV, VIII, IX, X)
- [X] T027 [P] Prueba manual `tests/Features.Tests/EnsambleCafeteria/Consultas/ListarDocumentosRendimientoTests.cs` (`[Trait("Category","Manual")]`): un mes de documentos de una bodega en el contenedor; una página en < 2 s; reportar el tiempo (SC-004)
- [X] T028 [P] Comentarios de documentación en los archivos nuevos con la skill `documentacion-comentarios` (referencias 05.01–05.03 y 06.02)
- [X] T029 `dotnet build` sin advertencias nuevas y `dotnet test --filter "Category!=Manual"` completo; actualizar `quickstart.md` si algo cambió

---

## Dependencies & Execution Order

- Setup (T001–T004) → Foundational (T005–T008) → US1 (T009–T012) → US2 (T013–T018) → Perfiles (T019) →
  Validadores (T020–T022) → Autorización (T023–T025) → Polish (T026–T029).
- Los permisos se agregan al final (T024) para que T023 falle primero.

## Parallel Opportunities

- T004 con T001–T003; DTO + perfil de cada historia en paralelo con su test; T021 y T022; T026–T028.

## Implementation Strategy

1. MVP: Setup + Foundational + US1 (listado).
2. Luego detalle y materias primas, perfiles, validadores y autorización.
3. Detenerse y preguntar si una cifra no cuadra o si `aspnet_Users` no tiene las columnas esperadas.
