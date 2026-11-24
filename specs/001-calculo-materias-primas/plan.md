# Implementation Plan: Cálculo de materias primas y costos del documento de consumo

**Branch**: `001-calculo-materias-primas` | **Date**: 2026-10-26 (reajuste post-análisis) | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-calculo-materias-primas/spec.md`

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` — «Regla de 5 decimales», «Regla de cuadre»,
«1 · Configuración real», «3 · Cálculo de materias primas», «Vista previa» (tabla «Por ítem») y
«Tablas, SQL y código». El código C# del documento (clase `DocumentoConsumoService`, nombre histórico;
el agregado se llama `EnsambleCafeteria`) y los fragmentos C# de este plan y sus anexos son
**referencia de reglas y de cómo puede funcionar**, no implementación a copiar.

## Summary

Servicio de dominio que, dada una bodega y una lista de ítems (artículo, cantidad) ya armada, los suma
por artículo, obtiene las fórmulas autorizadas desde Mix3, calcula el costo unitario (formulado o de
catálogo) y el precio de catálogo de cada ítem, consolida materias primas por (artículo, gasto), valida
existencias, verifica el cuadre con tolerancia 0.00001 × ítems con fórmula, detecta artículos con más de
una fórmula autorizada como error de configuración y emite el veredicto aplicable / no aplicable con
motivos, todo con redondeo a 5 decimales AwayFromZero en cada paso. La lógica vive en una
`CalculadoraEnsamble` pura y un orquestador de dominio (`ServicioCalculoEnsamble`) que reúne los datos
mediante puertos implementados en `Infrastructure/Legado` con EF Core y LINQ sobre modelos de solo
lectura del legado; el único SQL en string es la ejecución de `Pro_ObtenerFormulacion`. Sin endpoints.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (`net10.0`)

**Primary Dependencies**: Domain: ninguna (solo BCL). Infrastructure/Legado:
Microsoft.EntityFrameworkCore.SqlServer 10.0.14 (+ Design 10.0.14 alineado).

**Storage**: SQL Server, BD legada Mix3, solo lectura: `Pro_ObtenerFormulacion` (columnas verificadas,
research R9), `Pro_Formulacion` (conteo de fórmulas autorizadas), `Gen_Articulo`, `Inv_Existencias`.
Entorno de validación disponible: `MIXJulio` (compatibilidad 130; costos distintos del documento).

**Testing**: `tests/Domain.Tests` (xUnit, Shouldly, NSubstitute, sin BD, en CI) y
`tests/Features.Tests` (xUnit, Shouldly; un test de solo lectura contra `MIXJulio`,
`[Trait("Category","Manual")]`, excluido del CI).

**Target Platform**: servicio ASP.NET Core en servidor.

**Project Type**: web-service (backend) con proyecto de dominio separado.

**Performance Goals**: cálculo del documento 1053 (15 ítems) y de documentos de hasta 20 renglones
< 2 s (SC-006), medido manualmente contra `MIXJulio`. Lecturas: 1 conteo de fórmulas, 1 llamada al SP
por ítem, 1 lectura de precios de insumos, 1 de catálogo, 1 de existencias.

**Constraints**: `decimal` y 5 decimales AwayFromZero en cada paso; cero escrituras; dominio sin
dependencias de infraestructura; reglas idénticas al documento de referencia.

**Scale/Scope**: 1 servicio de dominio, 3 puertos, 3 adaptadores, ~12 tipos de dominio, 3 casos
dorados (1052 Esperanza, 1052 Parque Central, 1053) y 1 test manual de forma.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice, sin `Controllers` | ✅ tras cambio | Sin casos de uso expuestos. **Se elimina la carpeta `Controllers/` de la plantilla** (`WeatherForecastController.cs`) y `WeatherForecast.cs`, y se quitan `AddControllers`/`MapControllers` de `Program.cs` si existen. |
| II. DDD ligero | ✅ | `CalculadoraEnsamble` pura (ítems in → resultado out). El agregado `EnsambleCafeteria` no se toca (002). |
| III. Dominio sin infraestructura | ✅ tras cambio | Proyecto `Domain/Domain.csproj` sin paquetes; se mueven `ReglaNegocioException` (a dominio) e `IFeatureModule` (a `Common/Discovery`). |
| IV. CQRS | N/A | Sin comandos ni consultas MediatR. |
| V. AutoMapper solo lectura | ✅ | No se usa AutoMapper; mapeo por constructores. |
| VI. Validación forma/negocio | ✅ | Reglas en dominio; sin validadores. |
| VII. Pipelines | N/A | Sin requests. |
| VIII. EF Core: tablas propias y modelos de lectura | ✅ | `EnsambleCafDbContext` con modelos de solo lectura `ArticuloLegado`, `FormulacionLegado`, `ExistenciaLegado` y `LineaFormulacionLegado` (sin llave), `ExcludeFromMigrations`, `AsNoTracking`; no son entidades de dominio. 002 agrega `Pro_EnsambleCaf*` y la migración. |
| IX. Legado aislado | ✅ | Acceso solo en `Infrastructure/Legado`, con LINQ. **Único SQL en string justificado**: `FromSql($"exec Pro_ObtenerFormulacion …")`, porque EF no consulta SPs con LINQ y el SP resuelve escalado y unidades. |
| X. 5 decimales | ✅ tras cambio | Helper único `Redondeo.A5` + `Cantidad`/`Monto`; `Movimiento.cs` deja de usar `Math.Round` sin modo. |
| XI. Seguridad | N/A | Sin endpoints; rol y bodega en 002–005 (spec, Assumptions). |
| XII. Reloj Guatemala | N/A | Sin fechas. |
| XIII. Transacción + UPDLOCK | N/A | Solo lectura; `IExistencias` reutiliza la transacción ambiente para la aplicación. |
| XIV. Test-first con números | ✅ | Tests rojos con cifras del documento (1052, Parque Central, 1053, 0.004976). Tests con datos sintéticos (Ids ≥ 80000) **solo como complemento** y con comentario que indica que la regla también se prueba con cifras del documento. |
| XV. Analyze solo lectura | N/A | — |
| Stack | ✅ tras cambio | EF Core Design 10.0.13 → 10.0.14. Sin Dapper ni `SqlConnection`: el test manual usa el mismo `EnsambleCafDbContext`. |

**Resultado del gate**: pasa. **Re-check post-diseño**: pasa; los contratos solo usan tipos de dominio
y `CancellationToken`; `tests/Features.Tests` no introduce paquetes fuera del stack.

## Project Structure

### Documentation (this feature)

```text
specs/001-calculo-materias-primas/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/calculadora-ensamble.md
├── checklists/requirements.md
└── tasks.md              # /speckit-tasks
```

### Source Code (repository root)

```text
mix4-product-assembly-service.csproj        # web; excluye Domain/** y tests/**; referencia Domain
mix4-product-assembly-service.slnx          # + Domain, tests/Domain.Tests, tests/Features.Tests
Program.cs                                  # AddLegado; sin AddControllers/MapControllers
Controllers/                                # ELIMINAR (principio I)
WeatherForecast.cs                          # ELIMINAR
Domain/
├── Domain.csproj                           # classlib net10.0, sin PackageReference
├── Comun/ Redondeo.cs · Cantidad.cs · Monto.cs · ReglaNegocioException.cs
├── Ensamble/
│   ├── CalculadoraEnsamble.cs · ServicioCalculoEnsamble.cs
│   ├── ItemSolicitado.cs · Insumo.cs · FormulacionArticulo.cs · ArticuloCatalogo.cs
│   ├── EstadoItem.cs · ItemEnsamblado.cs · LineaInsumo.cs
│   ├── ClaveMateriaPrima.cs · LineaMateriaPrima.cs · Faltante.cs · Cuadre.cs
│   └── EntradaCalculo.cs · ResultadoCalculo.cs
├── Puertos/ IFormulaciones.cs · ICatalogoArticulos.cs · IExistencias.cs
└── Model/                                  # existente; Movimiento usa Redondeo.A5
Common/Discovery/IFeatureModule.cs          # movida desde Domain/Abstracts/APis
Infrastructure/
├── Persistence/EnsambleCafDbContext.cs
└── Legado/
    ├── FormulacionesLegado.cs · CatalogoArticulosLegado.cs · ExistenciasLegado.cs
    ├── Modelos/ ArticuloLegado.cs · FormulacionLegado.cs · ExistenciaLegado.cs · LineaFormulacionLegado.cs
    ├── Configuraciones/ (IEntityTypeConfiguration de cada modelo, ExcludeFromMigrations)
    └── LegadoServiceCollectionExtensions.cs
tests/
├── Domain.Tests/ (Datos/, Comun/, Ensamble/)                    # CI
└── Features.Tests/
    ├── Features.Tests.csproj                                    # ref. proyecto web
    └── Legado/LegadoManualTests.cs                              # [Trait("Category","Manual")]
```

**Structure Decision**: proyecto de dominio real para que el principio III sea verificable;
infraestructura y web en el proyecto raíz. Namespaces de dominio bajo
`mix4_product_assembly_service.Domain`. El CI ejecuta `dotnet test --filter "Category!=Manual"`.

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| `tests/Features.Tests` sin Testcontainers en esta feature | No hay DDL de Mix3 ni de `Pro_ObtenerFormulacion` para levantarlo en un contenedor. Se cubre con un test manual de solo lectura contra `MIXJulio` (forma: columnas, tipos, filtros) excluido del CI. | Un SP falso en el contenedor probaría el falso. |
| Parque Central: existencias de 13 MP sintéticas | El documento solo fija Pan Q0.50 = 0.00000 y «las otras 13 sí alcanzan». El faltante afirmado (24.00000) es exacto. | — |
| Cuadre 1053 = 87.20404 derivado | El documento solo publica la suma por ítem (87.20402); el valor sale de aplicar sus reglas (spec, Assumptions). | — |
