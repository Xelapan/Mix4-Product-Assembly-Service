# Implementation Plan: Eliminar documento de consumo en borrador

**Branch**: `006-eliminar-documento-borrador` | **Date**: 2026-10-28 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/006-eliminar-documento-borrador/spec.md`

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` no define la eliminación; la regla viene del usuario
(spec §Clarifications). Seguridad §6, estados y hora de Guatemala siguen el documento.

## Summary

Slice `EliminarDocumento` (`ICommand`) en `Features/EnsambleCafeteria/EliminarDocumento/` con validador de forma,
handler y endpoint `DELETE /api/ensambles/documentos/{id}` → 204.

- El agregado `EnsambleCafeteria` gana `Debaja` (`DateTime?`), `IdUsuarioBajaMix4` (`int?`) y
  `Eliminar(DateTime fecha, int? idUsuarioMix4)`, que exige borrador activo.
- Los eliminados se ocultan con un **filtro global de EF** sobre `Documentos` (`Debaja == null`) (research R1). Ese
  filtro cubre por igual `AutorizacionCafeteria` (`ValidarDocumentoAsync`, `CargarDocumentoAsync`), el listado de la 005
  y las lecturas directas (detalle, materias primas, vista previa), sin repetir la condición en cada slice.
- `Debaja` es token de concurrencia junto a `Estado`, para que aplicar y eliminar a la vez den un solo resultado (R3).
- La regla del creador se controla con `Eliminacion:SoloCreador` (bool, por defecto `false`) en appsettings (R4).
- La migración `EnsambleCaf_EliminarDocumento` solo agrega `Debaja datetime NULL` e `IdUsuarioBajaMix4 int NULL`.

## Technical Context

**Language/Version**: C# 14 / .NET 10

**Primary Dependencies**: las existentes (EF Core 10, MediatR, FluentValidation, AutoMapper). Sin paquetes nuevos.

**Storage**: `Pro_EnsambleCaf` (tabla del microservicio): 2 columnas nuevas. Ninguna tabla legada se toca.

**Testing**: xUnit + Shouldly. Integración con Testcontainers: colección propia para eliminar, más regresiones de la
002, 003, 004 y 005 con un documento eliminado. Dominio: pruebas de `Eliminar`.

**Target Platform**: servicio ASP.NET Core minimal API.

**Project Type**: microservicio web (vertical slices).

**Performance Goals**: eliminar responde en < 1 s. El filtro global no cambia el SC-004 de la 005 (< 2 s por página).

**Constraints**:
- Escrituras dentro del `TransactionBehavior`.
- Cero escrituras en el legado.
- Hora de Guatemala con `IRelojGuatemala`.
- El id de Mix4 sale del token.

**Scale/Scope**: 1 slice, 1 método de dominio, 2 columnas, 1 migración, 1 opción de configuración y ajustes en la
configuración EF y en `AplicarDocumentoHandler` (mensaje de concurrencia).

## Constitution Check

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | `Features/EnsambleCafeteria/EliminarDocumento/` (Command · Validator · Handler · Endpoint). |
| II–III. Dominio | ✅ | `Eliminar` en el agregado; sin referencias a infraestructura; reglas con `ReglaNegocioException`. |
| IV. CQRS | ✅ | `ICommand`; carga el agregado rastreado (permitido a comandos, 3.3.2). |
| V. AutoMapper | N/A | Sin DTO de salida (204). |
| VI. Forma vs negocio | ✅ | Validador: id > 0. Negocio: borrador activo, en el dominio; creador y bodega, en el handler y la autorización. |
| VII. Pipeline | ✅ | Logging → Validation → Transaction. |
| VIII. EF Core | ✅ | Migración solo con `AddColumn` y `DropColumn`; token de concurrencia en `Debaja`; filtro global sobre una tabla propia. |
| IX. Legado | ✅ | No se lee ni escribe el legado; no se ejecutan SPs nuevos. |
| X. 5 decimales | N/A | Sin montos. |
| XI. Seguridad | ✅ | Sesión obligatoria; bodega ajena o eliminado → 404; creador (si se activa) → 403. |
| XII. Identidad del token | ✅ | `IdUsuarioBajaMix4` de `IUsuarioActual.IdUsuarioMix4`; el cliente no lo envía. |
| XIII. Existencias | N/A | No hay movimientos. |
| XIV. Test-first | ✅ | Cada prueba en rojo antes de su implementación. |

**Resultado**: pasa. Post-diseño: pasa, sin desviaciones nuevas.

## Project Structure

### Documentation (this feature)

```text
specs/006-eliminar-documento-borrador/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/api.md
└── checklists/requirements.md
```

### Source Code

```text
Domain/Ensamble/Documento/EnsambleCafeteria.cs                      # CAMBIO: Debaja, IdUsuarioBajaMix4, Eliminar(...)
Infrastructure/Persistence/Configuraciones/EnsambleCafeteriaConfiguration.cs  # CAMBIO: columnas, token, HasQueryFilter
Infrastructure/Persistence/Migraciones/*_EnsambleCaf_EliminarDocumento.cs     # NUEVO
Features/EnsambleCafeteria/EliminarDocumento/                       # NUEVO: Command · Validator · Handler · Endpoint
Features/EnsambleCafeteria/AplicarDocumento/AplicarDocumentoHandler.cs        # CAMBIO: mensaje según la causa del conflicto
appsettings.json                                                    # CAMBIO: "Eliminacion": { "SoloCreador": false }
tests/Domain.Tests/EnsambleCafeteria/EliminarTests.cs               # NUEVO
tests/Features.Tests/EnsambleCafeteria/EliminarDocumentoTests.cs    # NUEVO
tests/Features.Tests/EnsambleCafeteria/DocumentoEliminadoInvisibleTests.cs    # NUEVO: regresión de 002–005
specs/002-captura-documento-consumo/contracts/api.md                # CAMBIO: la ruta DELETE /documentos/{id}
```

**Structure Decision**: un slice nuevo y cambios acotados en el agregado y su configuración. `AutorizacionCafeteria`
y el listado de la 005 no cambian de código: el filtro global les aplica (R1).

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| Filtro global de EF en lugar de condiciones en `AutorizacionCafeteria` y el listado | Una sola regla cubre las 7 lecturas de `Documentos` (incluidas vista previa, detalle y materias primas, que no pasan todas por la autorización para leer); evita olvidos futuros. | Repetir `Debaja == null` en cada consulta, como sugería la entrada del plan. |
| Cambio en `AplicarDocumentoHandler` (004) | Con `Debaja` como token, el conflicto puede venir de una eliminación; el mensaje «ya fue aplicado» sería falso. | Dejar el mensaje fijo. |
