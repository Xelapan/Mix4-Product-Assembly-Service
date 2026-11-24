# Tasks: Ajustes de integración con el front (retroactivo)

**Input**: `specs/009-ajustes-integracion-front/` (spec, plan, research, data-model, quickstart). Constitución 3.6.2.

**Naturaleza**: las tareas marcadas `[X]` ya están implementadas y probadas; indican su código y la clase de prueba
que las cubre. Las `[ ]` son lo que falta: cobertura de pruebas y verificación. Los cambios nuevos siguen TDD: la
prueba falla primero.

**Antes de correr pruebas**: detener el servicio local (bloquea el `.exe`). Solo contenedores; nunca MIXJulio.

## Format: `[ID] [P?] [Story] Descripción (requisito)`

---

## Phase 1: Verificación inicial

- [X] T001 Línea base: `dotnet build`, `dotnet test tests/Domain.Tests` y `dotnet test tests/Features.Tests --filter "Category!=Manual"`. Anotar aquí los conteos y los fallos previos (las dos pruebas dependientes de la hora UTC de la 002 y la 006 pueden fallar entre las 00:00 y las 06:00 UTC; no corregirlas aquí) (SC-007).
  - Resultado (2026-10-29, ~17:05 UTC, fuera de la ventana 00:00–06:00 UTC): build 0 errores (17 advertencias, NU1902/NU1903 de paquetes y CS8604/CS8620 de pruebas existentes). Domain.Tests: 220 superadas, 0 fallos. Features.Tests (`Category!=Manual`): 292 superadas, 0 fallos, 0 omitidas (8 min 11 s). Fallos previos: ninguno; las dos pruebas dependientes de la hora UTC (`CrearEnsamblePosTests.Crear_UsuarioA_EnBodega59…` y `EnsamblePosEliminadoInvisibleTests.EnsambleEliminado_Responde404…`) pasaron.

---

## Phase 2: US1 — Bodegas y platos (P1)

**Prueba independiente**: selectores de origen, destino y búsqueda de plato.

- [X] T002 [US1] `Origen:TiposEntidad` (default `[5]`) en `Common/Security/AutorizacionCafeteria.cs`: una llamada a `Gen_BusquedaBodegas` por tipo y filtro por tipo y baja. Cubierto por `Seguridad/AutorizacionCafeteriaTests` y `Comun/PipelineTests` (FR-001).
- [X] T003 [P] [US1] `Destinos:TiposEntidad` leído en cada solicitud para el catálogo de destinos (`Features/Catalogos/ObtenerBodegasDestino`), el encabezado y aplicar. Cubierto por `Catalogos/ObtenerBodegasDestinoTests`, `CambiarEncabezadoTests` y `AplicarEnsamblePosTests` (FR-002).
- [X] T004 [P] [US1] `Common/Presentacion/CodigoEntidad.cs`: `Mostrar(codigo, nombre)` con `Trim().ToUpperInvariant()` y nombre como reemplazo. Cubierto por `Comun/CodigoEntidadTests` (FR-003).
- [X] T005 [US1] Catálogos de origen y destino con `codigo` en mayúscula y orden por el texto mostrado (`BodegaProfile.ParaMostrar()`); `NombresConsulta.EntidadesAsync` para `bodega` y `destino` del listado y el detalle. Cubierto por `Catalogos/ObtenerBodegasUsuarioTests`, `ObtenerBodegasDestinoTests`, `ListarEnsamblesPosTests` y `ObtenerDetalleTests` (FR-003, SC-002).
- [X] T006 [US1] Búsqueda de platos fuertes en `Features/Catalogos/ObtenerPlatosFuertes`: `buscar` ≤ 100 caracteres (validador), `Contains`, orden por `Nombre.Length` y luego `Nombre`, `Take` 5 o 10 en SQL. Cubierto por `Catalogos/ObtenerPlatosFuertesTests` (FR-004, SC-003).
- [X] T007 [US1] Prueba en rojo en `tests/Features.Tests/Seguridad/AutorizacionCafeteriaTests.cs` (o una clase nueva `OrigenPorDefectoTests`) para el valor por defecto: sin la clave `Origen:TiposEntidad`, una bodega de tipo 4 NO es origen y una de tipo 5 sí. Hoy las pruebas solo configuran `[4,5]`. Anotar el rojo si se escribe contra un cambio de código; si nace en verde, anotarlo como `[Regresión]` (FR-001).
  - Resultado: clase nueva `tests/Features.Tests/Seguridad/OrigenPorDefectoTests.cs`, 2 pruebas (usuario sin bodegas asignadas; la entidad 99904 de tipo 4 se siembra en la prueba sin tocar los `.sql` compartidos; configuración sin la clave `Origen:TiposEntidad`). `ObtenerBodegasPermitidasAsync_SinClaveOrigenTiposEntidad_SoloCafeterias` nació en verde (el default `[5]` ya estaba implementado) → [Regresión]. Para comprobar que discrimina se cambió temporalmente `TiposOrigenDefault` a `[4, 5]`: ROJO por la razón correcta (`permitidas should not contain 99904 but was actually [59, 269, 99904]`); se revirtió a `[5]` y quedó en verde. `ObtenerBodegasPermitidasAsync_ConTipos4Y5Configurados_IncluyeTienda` (control con `[4,5]`): verde, [Regresión]. Sin cambios finales en código de producción.

---

## Phase 3: US2 — Costo y faltantes por renglón (P1)

**Prueba independiente**: vista previa del 1053 con R3.

- [X] T008 [US2] `Domain/Calculo/VistaPrevia/FilaRenglon.cs` y `ConstructorVistaPrevia.ConstruirRenglones`: costo = `A5(cantidad × (unitario del plato + Σ unitarios de opciones))` con los `CostoUnitario` por ítem ya calculados, sin consultas extra; renglón en captura sin id. Cubierto por `Domain.Tests/Ensamble/RenglonesVistaPreviaTests` y `Features.Tests/EnsambleCafeteria/VistaPreviaTests`, `VistaPreviaDtoTests` (FR-006, SC-004).
- [X] T009 [P] [US2] `faltantes[].unidad` con `UnidadesArticulo.NombresAsync`, en `VistaPreviaHandler` y en el 422 de `GlobalExceptionHandler`. Cubierto por `VistaPreviaUnidadTests` y `AplicarEnsamblePosTests` (FR-007).
- [X] T010 [US2] `IFormulaciones.ObtenerVariasAsync` en `Domain/Puertos/IFormulaciones.cs`, implementado en `Infrastructure/Persistence/Formulaciones.cs` (un conteo y una lectura de precios por lote; SP por (artículo, cantidad)) y usado por `ServicioCalculoEnsamble`. Cubierto por `Persistence/FormulacionesTests`, `VistaPreviaComandosSqlTests` (47 → 21 comandos) y `Domain.Tests/Ensamble/ServicioCalculoEnsambleTests` (FR-010, SC-006).
- [X] T011 [US2] Confirmar que la vista previa y aplicar siguen con las mismas cifras tras T010: ejecutar `VistaPreviaTests`, `AplicarEnsamblePosTests` (concurrencia y faltantes incluidos) y anotar el resultado. `[Regresión]` (SC-001, SC-007).
  - Resultado: `VistaPreviaTests`, `VistaPreviaDtoTests`, `VistaPreviaUnidadTests` y `AplicarEnsamblePosTests` (concurrencia y faltantes incluidos), filtro `VistaPreviaTests|AplicarEnsamblePosTests`: 36 superadas, 0 fallos. Mismas cifras: 1052 → 90.27024 y 14 líneas / 90.27025; 1053 con R3 → 87.20401 / 87.20402. [Regresión] en verde.

---

## Phase 4: US3 — Consulta y resumen (P2)

**Prueba independiente**: listado y detalle con la siembra de consultas.

- [X] T012 [US3] `resumen` del listado con una consulta agregada `GroupBy(Estado)` en `Features/EnsambleCafeteria/Consultas/ListarEnsamblesPos/ListarEnsamblesPosHandler.cs` (`ListadoEnsamblesPosDto`). Cubierto por `ListarEnsamblesPosResumenTests` (FR-008, SC-005).
- [X] T013 [P] [US3] Filtro `usuario` (≤ 100 caracteres; LIKE con escape de comodines en SQL). Cubierto por `ListarEnsamblesPosUsuarioTests` (FR-009).
- [X] T014 [P] [US3] Detalle con `opcionTipo` (`NombresConsulta.TiposOpcionAsync` vía `TiposOpcion`) y `observacionTexto`. Cubierto por `ObtenerDetalleTests` (FR-005).

---

## Phase 5: US4 — Movimientos y CORS (P3)

- [X] T015 [US4] Observación «Ensamble {n}» / «Ensamble {n} · {observación final}» en `Domain/Calculo/Aplicacion/PlanAplicacion.cs`. Cubierto por `Domain.Tests/Ensamble/PlanAplicacionTests`, `MovimientoTests` y `AplicarEnsamblePosTests` (FR-011).
- [X] T016 [US4] CORS en `Program.cs`: cualquier origen en Development; fuera de Development solo `Cors:Origenes`. Sección `"Cors"` en `appsettings.json` (FR-012).
- [X] T017 [US4] Prueba en rojo para CORS en `tests/Features.Tests/Comun/CorsTests.cs` (no existe ninguna): con la fábrica de Development, una petición `OPTIONS` con `Origin: http://localhost:5173` y `Access-Control-Request-Method: GET` devuelve la cabecera `Access-Control-Allow-Origin`; con el entorno `Production` y `Cors:Origenes` vacío, no la devuelve; con `Cors:Origenes = ["http://localhost:5173"]` sí la devuelve para ese origen y no para otro. Usa `WithWebHostBuilder` con `UseEnvironment` y `AddInMemoryCollection`, como `PipelineTests` (FR-012).
  - Resultado: `tests/Features.Tests/Comun/CorsTests.cs` con 3 pruebas, con `new ApiFactory(fixture).WithWebHostBuilder` + `UseEnvironment` + `AddInMemoryCollection` (preflight a `/catalogos/bodegas`). `UseEnvironment` sí surte efecto en la fábrica y el arranque en Production no se rompe con la configuración mínima de `ApiFactory`. Las 3 nacieron en verde → [Regresión]: (a) Development con `Origin: http://localhost:5173` devuelve `Access-Control-Allow-Origin`; (b) Production con `Cors:Origenes` vacío no la devuelve; (c) Production con `Cors:Origenes:0 = http://localhost:5173` la devuelve para ese origen y no para `http://otro.example`. El contraste (a)/(b) demuestra que el entorno se aplica. Sin cambios en `Program.cs`.

---

## Phase 6: Cierre

- [X] T018 [P] Verificar que los contratos de `specs/002…`, `003…`, `004…`, `005…` y `008…/contracts/api.md` contienen todos los campos de `data-model.md` (códigos, `buscar`, `opcionTipo`, `observacionTexto`, `renglones[]`, `faltantes[].unidad`, `resumen`, `usuario`). Agregar lo que falte (FR-013).
  - Resultado: contratos verificados contra `data-model.md`. Ya estaban: `codigo` en mayúscula y `buscar` (002), `renglones[]` y `faltantes[].unidad` en la vista previa (003), `faltantes[].unidad` del 422 (004), `opcionTipo`, `observacionTexto`, `resumen` y `usuario` (005) y «Bodega y destino como código» con la tabla de extensiones (008). Faltaba en 005 decir explícitamente que `bodega` y `destino` del listado y el detalle son el código en mayúscula: se agregó un punto en `specs/005…/contracts/api.md` (solo adición). Observación: el ejemplo JSON de `GET /pos` en 005 sigue mostrando `"bodega": "Cafeteria Esperanza"` (nombre); no se cambió por la regla de solo agregar, y la nota agregada lo aclara.
- [X] T019 Suite completa y comparación con T001: sin fallos nuevos y con las mismas cifras (90.27024; 14 líneas / 90.27025; 87.20401 / 87.20402). Actualizar `quickstart.md` con los resultados (SC-001, SC-007).
  - Resultado: Domain.Tests 220 superadas, 0 fallos (igual que T001). Features.Tests (`Category!=Manual`) 297 superadas, 0 fallos (T001: 292; +5 pruebas nuevas de T007 y T017). Sin fallos nuevos; cifras sin cambios (90.27024; 14 líneas / 90.27025; 87.20401 / 87.20402). `quickstart.md` actualizado con los resultados.
- [X] T020 [US2] Aserción del total de comandos SQL de la vista previa del 1053 con R3 en `tests/Features.Tests/EnsambleCafeteria/VistaPreviaComandosSqlTests.cs`: `comandos.Count <= 23` (hoy 21; antes 47) (SC-006).
  - Resultado: nació en verde (salida de la prueba: «21 comandos SQL (15 de fórmulas)») → [Regresión]. Sin cambios de código de producción. La suite completa de T019 se corrió con esta aserción ya incluida.

---

## Dependencies & Execution Order

- T001 → (T007, T011, T017 en cualquier orden; son archivos distintos y solo agregan pruebas) → T018 ∥ → T019.
- Las tareas `[X]` no se vuelven a ejecutar; solo T011 y T019 las verifican.
- T007 y T017 son pruebas nuevas: si fallan por un defecto real de código, corregir el código mínimo y anotarlo; si pasan de inmediato, anotarlas como `[Regresión]`.

## Implementation Strategy

Primero la línea base; luego cerrar los dos huecos de cobertura (valor por defecto de origen y CORS); por último,
verificar contratos y la suite completa. No hay código de producción nuevo previsto.

## Notes (requisito → tareas)

| Requisito | Tareas |
|---|---|
| FR-001 | T002, T007 |
| FR-002 | T003 |
| FR-003 | T004, T005 |
| FR-004 | T006 |
| FR-005 | T014 |
| FR-006 | T008 |
| FR-007 | T009 |
| FR-008 | T012 |
| FR-009 | T013 |
| FR-010 | T010, T011 |
| FR-011 | T015 |
| FR-012 | T016, T017 |
| FR-013 | T018 |
| SC-001 | T011, T019 |
| SC-002 | T005 |
| SC-003 | T006 |
| SC-004 | T008 |
| SC-005 | T012 |
| SC-006 | T010 |
| SC-007 | T001, T011, T019 |
