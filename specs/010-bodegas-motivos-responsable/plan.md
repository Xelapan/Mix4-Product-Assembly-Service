# Implementation Plan: Bodegas, destinos, motivos y responsable al aplicar un EnsamblePOS

**Branch**: `010-bodegas-motivos-responsable` | **Date**: 2026-11-10 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/010-bodegas-motivos-responsable/spec.md`

## Summary

Cinco cambios sobre el flujo existente, sin tocar tablas ni SPs de MIX3:

1. **Configuración de entidades y motivos** leída de `IConfiguration` en cada solicitud, centralizada en una sola clase
   (hoy la lee cada handler con su propio valor por defecto): `Origen:TiposEntidad` (por defecto 5, 3, 6, 7),
   `Destinos:TiposEntidad` (por defecto vacío), `Destinos:Entidades` (179, 188, 14140, 169) y `Motivos:Ids`
   (1116, 16, 1129, 46, 43).
2. **Catálogo de opciones** (guarniciones, bebida, pan): se descartan los artículos sin formulación autorizada con una
   consulta LINQ sobre `Pro_Formulacion` (el catálogo de platos ya filtra por formulación; no cambia).
3. **Motivos**: el catálogo y la validación del encabezado usan `Motivos:Ids`; aplicar exige motivo.
4. **Movimiento del motivo**: al aplicar se escribe, después de la recepción y en la misma transacción, un movimiento
   en el destino (bodega y entidad = destino) del tipo de movimiento del motivo, con las líneas de la recepción y el
   sentido que dicta el factor del tipo.
5. **Responsable**: `Pro_EnsambleCaf.IdResponsable` (columna nueva, `int NULL`); consulta por DPI (`Gen_Entidad.Codigo`,
   tipo 10, de alta) y aplicar con el DPI; el listado y el detalle devuelven al responsable.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: EF Core 10.0.14, MediatR 14.2.0, FluentValidation 12.2.0, AutoMapper 14.0.0 (sin dependencias nuevas)

**Storage**: SQL Server (MIX3). Tabla propia `Pro_EnsambleCaf` (1 columna nueva por migración); `Gen_Entidad` e `Inv_TipoMov` en lectura; `Inv_Movimiento*`, `Inv_Existencias` e `Inv_BitacoraExistenciasNegativas` en escritura como hoy

**Testing**: xUnit + Shouldly + NSubstitute (`Domain.Tests`); Testcontainers.MsSql + Mvc.Testing (`Features.Tests`). TDD estricto

**Target Platform**: Linux/Windows server, contenedor Docker (`appsettings.json` lo coloca el usuario en el servidor)

**Project Type**: web-service (vertical slice)

**Performance Goals**: sin cambio; la consulta de formulaciones del catálogo de opciones es una sola consulta por llamada

**Constraints**: EF LINQ (SQL en string solo para SPs y `UPDLOCK`); comentarios del «porqué» (skill `documentacion-comentarios`); MIXJulio solo lectura para mí; cifras del documento intactas

**Scale/Scope**: 4 slices tocados + 1 nuevo (responsable), 1 migración, ~12 archivos de prueba

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.* Constitución vigente **3.6.2**.

| Principio | Evaluación |
|---|---|
| I Vertical slice | PASA. Slice nuevo `Catalogos/ObtenerResponsable`; el resto son cambios dentro de slices existentes |
| II/III Dominio libre de infraestructura | PASA. El dominio solo gana `IdResponsable` y una fábrica de movimiento; la config y la consulta de factor viven en `Common`/`Infrastructure` |
| IV/V/VI CQRS, AutoMapper solo lectura, validación de forma vs negocio | PASA. DPI vacío o muy largo = 400 (validador); DPI inexistente = 422 (regla de negocio, hecha en el handler) |
| VII Behaviors | PASA. Sin cambios en el pipeline |
| VIII EF propio | PASA. Una migración solo con `AddColumn` en `Pro_EnsambleCaf`; `Gen_Entidad` e `Inv_TipoMov` se siguen leyendo con `ExcludeFromMigrations` |
| IX Tablas de MIX3 | PASA. `Gen_Entidad` (`Codigo`, `IdTipoEntidad`, `Debaja`) e `Inv_TipoMov` ya están en la lista; solo se lee una columna más de `Inv_TipoMov` (factor, ver research R1). No se modifican SPs ni tablas |
| X 5 decimales | PASA. El movimiento del motivo copia cantidades y costos ya redondeados de la recepción |
| XI Seguridad | PASA. Los catálogos globales exigen solo sesión; la consulta de responsable es más estricta: exige una bodega de origen permitida. Aplicar sigue validando bodega y rol |
| XII Reloj | PASA. Misma `fecha` de la aplicación |
| XIII Transacción única + UPDLOCK | PASA. El movimiento del motivo usa `RegistrarAsync` (mismo bloqueo y bitácora) dentro del `TransactionBehavior` |
| XIV TDD con cifras | PASA. Pruebas primero; cifras 1052 y 1053 con R3 intactas |
| XV Análisis de solo lectura | PASA |

**Enmienda de constitución**: no hace falta. `Gen_Entidad` ya está en IX y solo se lee. La columna del responsable va en
una tabla propia. Si la verificación de R1 muestra que el factor vive fuera de `Inv_TipoMov`, se reevalúa antes de codificar.

## Project Structure

### Documentation (this feature)

```text
specs/010-bodegas-motivos-responsable/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/api.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
Common/Configuration/
└── ConfiguracionEntidades.cs            # NUEVO: origen, destinos (tipos y entidades) y motivos, leídos en cada solicitud

Common/Security/AutorizacionCafeteria.cs                       # usa ConfiguracionEntidades (tipos de origen)
Domain/Model/MovimientoDomain.cs                               # fábrica MovimientoMotivo(...) con sentido
Domain/Calculo/Aplicacion/PlanAplicacion.cs                    # + MovimientoMotivo en MovimientosPlaneados
Domain/Calculo/Aplicacion/MovimientosAplicados (record)        # + IdMovimientoMotivo
Domain/EnsamblePos/EnsamblePos.cs                              # + IdResponsable, + IdMovimientoMotivo, Aplicar(...)
Infrastructure/Persistence/
├── Modelos/TipoMovimiento.cs                                  # + factor (columna a confirmar, R1)
├── Configuraciones/EnsamblePosConfiguration.cs                # + IdResponsable, IdMovimientoMotivo
├── MovimientosInventario.cs                                   # ValidarDestinoAsync con ConfiguracionEntidades
└── Migraciones/<fecha>_EnsambleCaf_Responsable.cs             # NUEVO (AddColumn x2)

Features/Catalogos/
├── ObtenerBodegasDestino/                                     # tipos + entidades
├── ObtenerMotivos/                                            # Motivos:Ids
├── ObtenerOpcionesPlatillo/                                   # filtro de formulación
└── ObtenerResponsable/                                        # NUEVO: POST con el DPI en el cuerpo

Features/EnsambleCafeteria/
├── CambiarEncabezado/                                         # destino por ConfiguracionEntidades; motivo ∈ Motivos:Ids
├── AplicarEnsamblePos/                                        # + dpiResponsable, movimiento del motivo
└── Consultas/{ListarEnsamblesPos,ObtenerDetalle}/             # + responsable

tests/Domain.Tests/    # fábrica, plan, agregado
tests/Features.Tests/  # un archivo por historia + migración en Testcontainers
appsettings.example.json                                       # claves nuevas
docs/Ensamble_de_Combos_POS.md                                 # movimiento del motivo y responsable
```

**Structure Decision**: se mantiene la estructura de la 008; solo se agrega la carpeta `Common/Configuration` y el slice
`ObtenerResponsable`.

## Complexity Tracking

Sin violaciones. Un único `SQL` no-LINQ nuevo: ninguno (el filtro de formulación y la consulta de responsable son LINQ).

## Riesgos y decisiones a vigilar

- **R1 (bloqueante para codificar el sentido)**: confirmar en MIXJulio (lectura) qué columna de `Inv_TipoMov` trae el
  factor y sus valores. El usuario debe proveer la conexión en la sesión; no se guarda en ningún archivo.
- Un arreglo `[]` en la configuración se enlaza como `null` y hoy cae al valor por defecto de 20 tipos de destino:
  `ConfiguracionEntidades` distingue «ausente» de «vacío» y el defecto de destinos pasa a vacío.
- Aplicar sin motivo deja de ser posible (el movimiento del motivo lo necesita). Se verifica contra las pruebas actuales.
- Cambio de contrato para el front: `aplicar` recibe cuerpo con el DPI; hay que avisar a ensamble-front.
