# Implementation Plan: Unidad de medida en vista previa y materias primas descargadas

**Branch**: `007-unidad-codigo-articulo` | **Date**: 2026-10-28 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/007-unidad-codigo-articulo/spec.md`

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` §3 (columna «UM» de la vista previa, L372–L393) y §5 (05.03).

## Summary

Se agrega el nombre de la **unidad por defecto del artículo** (`unidad`) a tres listas de lectura:
- el acumulado de la vista previa;
- los insumos por ítem de la vista previa;
- las líneas de materias primas descargadas.

La unidad sale de `Gen_Multiplos` (tipo 1) → `Gen_UnidadMedida.Nombre`, la misma fuente que usa
`Pro_ObtenerFormulacion` para convertir las cantidades (R1). Se resuelve con una consulta LINQ `AsNoTracking` por
respuesta, después del cálculo (R2), así que el dominio y las cifras no cambian. Antes hay que enmendar la constitución
a 3.6.0 para permitir esas dos tablas en solo lectura (R3). El código del artículo es el `idArticulo` existente.

## Technical Context

**Language/Version**: C# 14 / .NET 10

**Primary Dependencies**: las existentes. Sin paquetes nuevos.

**Storage**: lectura de `Gen_Multiplos` y `Gen_UnidadMedida`, dos modelos nuevos de solo lectura con
`ExcludeFromMigrations`. Sin migración.

**Testing**: xUnit + Shouldly + Testcontainers. Esquema de prueba `legado-007.sql` cargado en `BaseDatosFixture`.
Pruebas de vista previa (1053 con R3), de materias primas (1052) y de perfiles.

**Target Platform / Project Type**: microservicio ASP.NET Core (vertical slices).

**Performance Goals**: una consulta adicional por respuesta (≤ 30 artículos); sin efecto medible en SC-004 de la 005.

**Constraints**:
- Solo lectura.
- Cifras idénticas: 87.20401 / 87.20402 (1053) y 90.27025 (1052).
- No quitar ni renombrar campos.

**Scale/Scope**: 2 modelos legados, 1 lector, 2 handlers, 3 DTOs, 1 esquema de prueba, enmienda de constitución.

## Constitution Check

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | Cambios dentro de los slices `VistaPrevia` y `ObtenerMateriasPrimasDescargadas`; lector compartido en `Infrastructure/Legado`. |
| II–III. Dominio | ✅ | Sin cambios en el dominio (R2). |
| IV. CQRS | ✅ | Solo consultas. |
| V. AutoMapper | ✅ | El perfil de materias primas mapea `Unidad`; `AssertConfigurationIsValid` en verde. La vista previa usa mapeo manual, como hoy. |
| VIII. EF Core | ✅ | `AsNoTracking`; los modelos nuevos con `ExcludeFromMigrations`; sin migración. |
| IX. Legado | ✅ (3.6.0) | `Gen_Multiplos` y `Gen_UnidadMedida` agregadas a la lista como solo lectura (enmienda 3.6.0 aplicada el 2026-10-28); LINQ, sin SQL en string. |
| X. 5 decimales | ✅ | No se tocan montos ni cantidades. |
| XI. Seguridad | ✅ | Mismos 401/403/404 de cada endpoint. |
| XIV. Test-first | ✅ | Pruebas en rojo con las unidades del documento. |

**Resultado**: pasa (constitución 3.6.0). Post-diseño: pasa.

## Project Structure

### Documentation

```text
specs/007-unidad-codigo-articulo/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/api.md
└── checklists/requirements.md
```

### Source Code

```text
Infrastructure/Legado/Modelos/UnidadArticulo.cs · UnidadMedida.cs                 # NUEVO (solo lectura)
Infrastructure/Legado/Configuraciones/UnidadArticuloConfiguration.cs · UnidadMedidaConfiguration.cs  # NUEVO
Infrastructure/Legado/UnidadesArticulo.cs                                         # NUEVO: NombresAsync(db, ids)
Infrastructure/Persistence/EnsambleCafDbContext.cs                                # CAMBIO: 2 DbSet
Features/EnsambleCafeteria/VistaPrevia/VistaPreviaHandler.cs · VistaPreviaDto.cs  # CAMBIO: unidad en acumulado e insumos
Features/EnsambleCafeteria/Consultas/ObtenerMateriasPrimasDescargadas/*Handler.cs · *Dto.cs · *Profile.cs  # CAMBIO
tests/Features.Tests/Esquema/legado-007.sql                                       # NUEVO
tests/Features.Tests/Infraestructura/BaseDatosFixture.cs                          # CAMBIO: carga legado-007.sql
tests/Features.Tests/EnsambleCafeteria/VistaPreviaUnidadTests.cs                  # NUEVO
tests/Features.Tests/EnsambleCafeteria/Consultas/ObtenerMateriasPrimasDescargadasTests.cs  # CAMBIO
specs/003-vista-previa-materias-primas/contracts/api.md · specs/005-…/contracts/api.md   # CAMBIO
```

**Structure Decision**: el lector va en `Infrastructure/Legado`, junto a los demás modelos de MIX3. Lo usan dos slices
y no hay lógica de negocio.

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| Enmienda de constitución 3.6.0 | La unidad está en `Gen_Multiplos` y `Gen_UnidadMedida`, fuera de la lista IX. | Leer `UnidadMedidaDefault` del SP: no cubre las descargadas. |
| Cambio en `BaseDatosFixture` (infraestructura de prueba de la 002) | Todas las colecciones necesitan las tablas nuevas. | Repetir el esquema en cada fixture. |
