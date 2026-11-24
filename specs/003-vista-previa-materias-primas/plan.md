# Implementation Plan: Vista previa de materias primas durante la captura

**Branch**: `003-vista-previa-materias-primas` | **Date**: 2026-10-27 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/003-vista-previa-materias-primas/spec.md`

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` §«Vista previa de materias primas mientras se
captura» (método `VistaPrevia` del código de referencia: `Calcular` antes y con el renglón; previo,
delta y total por materia prima). Los fragmentos C# son referencia de cómo puede funcionar.

## Summary

Un slice de consulta `Features/EnsambleCafeteria/VistaPrevia` recibe el número de documento, el renglón
en captura (opcional) y, al editar, el renglón guardado que se reemplaza (opcional). Valida sesión y
bodega sin instanciar el agregado, lee los renglones guardados por proyección `AsNoTracking`, los
convierte a ítems con la misma función de dominio que usa el agregado, valida el renglón en captura con
las mismas reglas de dominio de la 002 y llama al cálculo de la 001 dos veces (solo documento y
documento + renglón) en una sola lectura de datos. Un constructor puro arma las vistas «Acumulado» y
«Por ítem»; el handler las mapea a DTO manualmente. Nada se escribe.

## Technical Context

**Language/Version**: C# 14 / .NET 10

**Primary Dependencies**: las existentes (EF Core 10.0.14, MediatR 14.2.0, FluentValidation 12.2.0). Sin
paquetes nuevos. **Sin AutoMapper** en esta feature (decisión del usuario: mapeo manual).

**Storage**: lectura de `Pro_EnsambleCaf*` (002); cálculo vía puertos de la 001 (`Pro_ObtenerFormulacion`,
`Gen_Articulo`, `Inv_Existencias`). Cero escrituras.

**Testing**: `tests/Domain.Tests` (reglas extraídas, constructor de la vista con el 1053, servicio con
NSubstitute); `tests/Features.Tests` con el `BaseDatosFixture` existente (Testcontainers) para documento,
renglones y seguridad, y **dobles** de `IFormulaciones`, `ICatalogoArticulos`, `IExistencias` e
`IConfiguracionOpciones` con los datos del 1053.

**Target Platform / Project Type**: mismo microservicio.

**Performance Goals**: SC-005 < 1 s por solicitud. Llamadas al SP solo una vez por (artículo, cantidad)
dentro de la solicitud; catálogo y existencias una vez.

**Constraints**: no instanciar el agregado (principio IV), `AsNoTracking`, sin `SaveChanges`, 5 decimales.

**Scale/Scope**: 1 slice de consulta, 1 método nuevo en el servicio de la 001, 1 constructor puro, 2
funciones de dominio extraídas de la 002, 1 método nuevo en la autorización.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | `Features/EnsambleCafeteria/VistaPrevia/` con endpoint, query, handler y validador. |
| II. DDD ligero | ✅ | Reglas del renglón y conversión a ítems siguen en el dominio (extraídas a funciones estáticas que el agregado también usa). Constructor de la vista puro. |
| III. Dominio sin infraestructura | ✅ | Todo lo nuevo de dominio solo usa tipos de dominio. |
| IV. CQRS | ✅ | `VistaPreviaQuery : IQuery<VistaPreviaDto>`; no instancia el agregado (validación y renglones por proyección). |
| V. AutoMapper | ✅ | No se usa; mapeo manual (`VistaPreviaDto.Desde`). |
| VI. Forma vs negocio | ✅ | Validador: forma del renglón; reglas (opción por tipo, configurada, plato fuerte) con `ReglasRenglon.Validar` del dominio. |
| VII. Pipelines | ✅ | Consulta: Logging y Validation; Transaction no aplica. |
| VIII. EF Core | ✅ | Proyección `AsNoTracking`; sin cambios de esquema ni migraciones. |
| IX. Legado | ✅ | Sin accesos nuevos al legado: reutiliza los puertos de la 001 y `IConfiguracionOpciones` de la 002. |
| X. 5 decimales | ✅ | Delta y totales con `Cantidad`/`Monto`. |
| XI. Seguridad | ✅ | Sesión obligatoria; `ValidarDocumentoAsync` → 404 si el documento no existe o es de otra bodega; 422 si está aplicado. |
| XII–XIII | N/A | Sin fechas ni escrituras. |
| XIV. Test-first | ✅ | Test de dominio con las cifras exactas del 1053 (56.39063 / +30.81338 / 87.20401 / 87.20402 / faltan 3.62525) antes del constructor; tests de integración en rojo antes del slice. |
| XV | N/A | — |

**Resultado**: pasa. **Re-check post-diseño**: pasa.

## Project Structure

### Documentation (this feature)

```text
specs/003-vista-previa-materias-primas/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/api.md
└── checklists/requirements.md
```

### Source Code (repository root)

```text
Domain/
├── Ensamble/Documento/
│   ├── Renglon.cs              # + public static ItemsDe(idPlatillo, cantidad, opciones)  (cambio en código de la 002)
│   ├── ReglasRenglon.cs        # NUEVO: public static Validar(...) movido desde EnsambleCafeteria (cambio en la 002)
│   └── EnsambleCafeteria.cs    # usa Renglon.ItemsDe y ReglasRenglon.Validar (mismo comportamiento)
├── Ensamble/
│   ├── Resultados.cs           # + Existencias en ResultadoCalculo (cambio en la 001)
│   ├── CalculadoraEnsamble.cs  # llena Existencias
│   ├── ServicioCalculoEnsamble.cs  # + CalcularVistaPreviaAsync (cambio en la 001)
│   └── VistaPrevia/
│       ├── ResultadoVistaPrevia.cs · FilaAcumulado.cs · FilaItem.cs · FilaInsumo.cs
│       └── ConstructorVistaPrevia.cs   # puro: (documento, total, ítems del renglón) → VistaPrevia
Common/Security/
├── IAutorizacionCafeteria.cs   # + ValidarDocumentoAsync (cambio en la 002)
└── AutorizacionCafeteria.cs
Features/EnsambleCafeteria/VistaPrevia/
├── VistaPreviaEndpoint.cs · VistaPreviaQuery.cs · VistaPreviaHandler.cs · VistaPreviaValidator.cs
└── VistaPreviaDto.cs           # DTOs + mapeo manual Desde(ResultadoVistaPrevia)
tests/
├── Domain.Tests/EnsambleCafeteria/ReglasRenglonTests.cs · ItemsDeTests.cs
├── Domain.Tests/Ensamble/ConstructorVistaPreviaTests.cs · ServicioVistaPreviaTests.cs
└── Features.Tests/EnsambleCafeteria/VistaPreviaTests.cs
    └── Infraestructura/DoblesCalculo1053.cs · ApiFactoryVistaPrevia.cs
tests/Features.Tests/Esquema/legado-004.sql   # DDL (solo estructura) de las tablas de la 004, extraído de MIXJulio
```

**Structure Decision**: un slice de consulta; lógica nueva de dominio pura; cambios mínimos y sin
alterar comportamiento en código de la 001 y la 002 (aprobado por el usuario; avisar a Gemini).

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| Cambios en archivos de la 002 (Gemini): `Renglon`, `EnsambleCafeteria`, `IAutorizacionCafeteria` | Reutilizar reglas sin duplicarlas y validar el documento sin instanciar el agregado (principio IV). Aprobado por el usuario. | Duplicar la conversión y validar con `CargarDocumentoAsync` (instancia el agregado). |
| Dobles de puertos del cálculo en los tests de integración | El cálculo y el SP ya se prueban en la 001 (dominio y manual contra `MIXJulio`); la 003 prueba la composición. Decisión del usuario. | Reproducir `Pro_ObtenerFormulacion` y sus tablas en el contenedor. |
