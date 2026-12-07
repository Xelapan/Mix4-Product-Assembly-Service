# Tasks: Flujo directo de operario, historial sin revisión y ajustes de catálogo/cálculo

**Input**: [spec.md](./spec.md) y [plan.md](./plan.md)
**Estado**: Todas las tareas implementadas, verificadas y desplegadas en producción.

## Phase 1: Flujo de operario, responsable y retiro de revisión

- [X] T001 Implementar `Features/EnsambleCafeteria/AplicarEnsamblePos/` y `CompletarEnsamblePos/` con código de colaborador obligatorio y migración `20261125181914_EnsambleCaf_FlujoOperarioAplica` (`FR-001`, commit `0544a0b`)
- [X] T002 [P] Exigir responsable asignado para imprimir ticket en `Features/EnsambleCafeteria/Consultas/ObtenerTicket/ObtenerTicketHandler.cs` (`422` sin responsable) (`FR-002`, commit `0544a0b`)
- [X] T003 Eliminar slices y worker obsoletos (`EnviarARevision`, `ValidarEnsamblePos`, `RechazarEnsamblePos`, `ConfirmarLecturaRechazo`, `GuardarResponsable`, `AutoAplicarEnsamblesPos`, `ListarPorRevisar`, `DetalleRevision`) conservando columnas en BD (`FR-004`, commit `0544a0b`)
- [X] T004 Adaptar `Features/EnsambleCafeteria/Consultas/ListarHistorialRevision/` para listar `Aplicado` y `Completado` con filtros `Estado` y `TipoFecha` (`creacion`/`aplicacion`) y KPIs `TotalEnsambles`, `TotalCompletados`, `TotalAplicados`, `CostoAplicado` (`FR-003`, `FR-004`, commit `0544a0b`)

## Phase 2: Cuadre proporcional a la cantidad

- [X] T005 Ajustar `Cuadre.Verificar` en `Domain/Calculo/Resultados.cs` a `A5(Σ (Cantidad == 1 ? 0.00001 : 0.00001 + 0.000005 × Cantidad))` (`FR-005`, commit `0544a0b`)
- [X] T006 Actualizar pruebas de cuadre (`CuadreTests`, `DescuadreAplicacionTests`, `FormulaMultipleTests`, `RevisionTests`, `AplicarTests`, `AplicarEnsamblePosTests`) con regresión para cantidades `4, 5, 6, 7, 10, 50, 100` (`FR-005`, `SC-001`, commit `0544a0b`)

## Phase 3: Bodegas del Historial y rol `INV_ensamblePos.validar`

- [X] T007 Filtrar `Common/Security/AutorizacionCafeteria.cs` (`ObtenerDestinosAsignadosAsync`) con `entidades.DestinoPermitido()` y agregar pruebas en `AutorizacionRevisionTests.cs` y `ListarHistorialRevisionTests.cs` (`FR-003`, commit `2a52f12`)
- [X] T008 Estandarizar el casing de `RolRevisionPorDefecto` en `Common/Security/AutorizacionCafeteria.cs` y `appsettings.example.json` a `"INV_ensamblePos.validar"` (`FR-003`, `Constitution XI`)

## Phase 4: Platillos con fórmula autorizada sin opciones POS

- [X] T009 Permitir artículos categoría `19` con fórmula autorizada sin opciones en `Pos_Opcion` en `ObtenerPlatosFuertesHandler.cs`, `ObtenerOpcionesPlatilloHandler.cs`, `ConfiguracionPlatillo.cs` y `ConfiguracionOpciones.cs`, actualizando `ConfiguracionPlatilloTests`, `ObtenerPlatosFuertesTests` y `ObtenerOpcionesPlatilloTests` (`FR-006`, `SC-003`, commit `5b25b8c`)

## Phase 5: Sincronización documental, SpecKit y verificación

- [X] T010 Actualizar `.specify/memory/constitution.md` (v4.0.0, pie `2026-12-07`) y `.specify/feature.json` apuntando a `specs/014-flujo-operario-historial-y-ajustes` (`SC-004`)
- [X] T011 Sincronizar `docs/Ensamble_de_Combos_POS.md` (secciones `03.07`, `02.01`, `4 bis` y `6 · Seguridad`) (`SC-004`)
- [X] T012 Verificar pruebas backend (`Domain.Tests`: 260/260; `Features.Tests`: `Revision` 21/21, `AplicarEnsamblePosTests`+`VistaPreviaTests` 56/56, `ObtenerPlatosFuertesTests`+`ObtenerOpcionesPlatilloTests` 22/22, `ConfiguracionOpcionesTests`+`AgregarRenglonTests` 12/12) (`SC-001`, `SC-002`)
