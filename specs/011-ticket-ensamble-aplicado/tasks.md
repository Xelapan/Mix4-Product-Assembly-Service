# Tasks: Ticket de un EnsamblePOS aplicado

TDD estricto: cada PRUEBA se ejecuta y falla antes de su implementación.

- [X] T001 PRUEBA unitaria `FormateadorTicketTests` (ancho máximo, ajuste de palabras, guarniciones, sin DPI, movimientos).
- [X] T002 Implementar `FormateadorTicket`.
- [X] T003 PRUEBA de integración `ObtenerTicketTests` (200, 404, no aplicado 422, sin DPI, ancho configurable).
- [X] T004 Implementar slice `ObtenerTicket` (query, validator, handler, endpoint, dto).
- [X] T005 `Ticket:Ancho` en `appsettings.example.json`; nota en `docs/Ensamble_de_Combos_POS.md`.
- [X] T007 Costo por renglón en el detalle (prueba roja primero) y en el ticket; contrato documentado.
- [X] T006 `dotnet test` con `Category!=Manual`; cifras 90.27024 / 87.20401 intactas.
- [X] T008 Rediseño del ticket: encabezado centrado, título «ENSAMBLE POS  No. {id}», etiquetas alineadas, tabla CANT/DESCRIPCION/COSTO, guarniciones con sangría, TOTAL COSTO, campos sin dato omitidos; prueba `Formato_completo_a_40_columnas`.
- [X] T009 PRUEBA e implementación de `fechaAplicado` en el listado (`ListarEnsamblesPosFechaAplicadoTests`).
- [X] T010 PRUEBA e implementación de `tipoFecha=creacion|aplicacion` en el listado: filtro, orden y resumen por `FechaAplicado`, sin borradores, 400 si es inválido o vacío (`ListarEnsamblesPosTipoFechaTests`).
- [X] T011 Encabezado configurable `Ticket:Encabezado` (defecto `["MIX 4"]`, blancos ignorados) en handler, `appsettings.example.json`, contrato y `docs/Ensamble_de_Combos_POS.md`.

## Phase 2: Cierre

TDD estricto: cada PRUEBA se ejecuta y falla antes de su implementación; si nace en verde se anota como `[Regresión]`.

- [X] T012 [P] PRUEBA de integración en `tests/Features.Tests/EnsambleCafeteria/Consultas/ObtenerTicketTests.cs`: `GET /api/ensambles/pos/{id}/ticket` responde 401 sin sesión y 403 sin acceso a la cafetería del ensamble, igual que el detalle per FR-006 y US1/AC2 (partial) [Regresión]: nacieron en verde; el 401 ya existía y el acceso denegado a una bodega ajena responde 404 (invisible) igual que el detalle, no 403.
- [X] T013 PRUEBA en `tests/Features.Tests/EnsambleCafeteria/Consultas/ObtenerDetalleCostoRenglonTests.cs`: un artículo con dos líneas en el ingreso da siempre el mismo `costo` por renglón (se toma la de menor clave de línea, con orden explícito) y la prueba debe fallar primero per FR-008 (missing)
- [X] T014 Ordenar de forma explícita las líneas del ingreso por artículo en `CompletarCostosAsync` de `Features/EnsambleCafeteria/Consultas/ObtenerDetalle/ObtenerDetalleHandler.cs` para que el costo por renglón sea determinista per FR-008 (missing)
- [X] T015 [P] Actualizar `specs/011-ticket-ensamble-aplicado/spec.md` y `contracts/api.md`: caso borde de líneas duplicadas (T013), `tipoFecha=` vacío responde 400 y el front no debe mandar el parámetro sin valor, la fecha de cierre real, y que FR-009 y FR-010 amplían el contrato del listado de la 005 per FR-009, FR-010 (partial)
- [X] T016 Resultado 2026-11-11: Domain.Tests 244/244; Features.Tests 413/414 en 9 m 51 s, único fallo `CorsTests.Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen` (previo, permitido); cifras 90.27024 / 87.20401 intactas. Ejecutar la suite completa `dotnet test` con `Category!=Manual` en `tests/Domain.Tests` y `tests/Features.Tests` hasta su final (cada grupo levanta un contenedor SQL y tarda más de una hora; compilar con `-p:BaseOutputPath` aparte si el servicio local bloquea `bin`), registrar el resultado en esta tarea y confirmar que las cifras 90.27024 / 87.20401 no cambian; el único fallo permitido es `CorsTests.Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen` per SC-004 (partial)
