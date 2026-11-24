# Implementation Plan: Consultas de documentos de consumo

**Branch**: `005-consultas-documentos-ensambles` | **Date**: 2026-10-27 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/005-consultas-documentos-ensambles/spec.md`

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` §«5 · Consulta» (05.01–05.03, 04.05) y §«6 ·
Seguridad». La sección 05.04 (ensambles del día) se quitó del documento por indicación del usuario: una sola vista.

## Summary

Tres consultas (`IQuery`) en `Features/EnsambleCafeteria/Consultas/`, de solo lectura, con validador de
forma:

| Slice | Ruta | Qué devuelve |
|---|---|---|
| `ListarDocumentos` | `GET /api/ensambles/documentos` | Página de documentos con fechas, bodegas y filtros por columna |
| `ObtenerDetalle` | `GET /api/ensambles/documentos/{id}` | Encabezado + renglones con opciones |
| `ObtenerMateriasPrimasDescargadas` | `GET /api/ensambles/documentos/{id}/materias-primas` | Líneas del egreso 23 y total |

LINQ con `AsNoTracking`. `ProjectTo` donde la fuente es solo legado (materias primas); donde intervienen los
objetos de valor del documento (`Destino`, `Motivo`, `Observacion`) se proyecta a una fila y se mapea en
memoria con `IMapper.Map` (research R2b). Nombres (bodega, destino, motivo, usuario de Mix3 en
`aspnet_Users`) en una consulta por página. Montos de línea con `Monto`. Bodegas: una, varias o todas las
asignadas (`ObtenerBodegasPermitidasAsync`). Ninguna consulta instancia el agregado.

Además (FR-011, aprobado): el documento guarda el id de usuario de Mix4 (claim `nameidentifier`) en una
columna nueva `IdUsuarioMix4 int NULL`.

## Technical Context

**Language/Version**: C# 14 / .NET 10

**Primary Dependencies**: las existentes. Sin paquetes nuevos.

**Storage**: lectura de `Pro_EnsambleCaf*`, `Inv_Movimiento`, `Inv_MovimientoDetalle`, `Gen_Articulo`,
`Gen_Entidad`, `Inv_TipoMov` y `aspnet_Users` (`UserId`, `UserName`; nuevo modelo de solo lectura,
constitución 3.4.0). Columna nueva `IdUsuarioMix4` (migración `EnsambleCaf_IdUsuarioMix4`).

**Testing**: `tests/Features.Tests` con contenedor propio de la colección `"Consultas"`
(`BaseDatos004Fixture` + `legado-005.sql` con `aspnet_Users` mínima); el 1052 se aplica con el endpoint de
la 004 con reloj fijo del 26/10/2026; «1048» y «1057» por SQL. Tests de perfiles.

**Performance Goals**: SC-004 < 2 s por página de un mes de una bodega.

**Constraints**: cero escrituras en consultas; `AsNoTracking`; 5 decimales; sin SQL en string; sin
instanciar el agregado.

**Scale/Scope**: 3 slices, 3 perfiles, 1 modelo legado nuevo, 1 columna nueva, ajustes aprobados en 5
archivos de la 002.

## Constitution Check

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | Un slice por consulta en `Features/EnsambleCafeteria/Consultas/<Consulta>/`. |
| II–III | ✅ | El dominio solo recibe `int? idUsuarioMix4` en `Crear`. |
| IV. CQRS | ✅ | Tres `IQuery<T>`; proyectan, no instancian `EnsambleCafeteria`. |
| V. AutoMapper solo lectura | ✅ (3.5.0) | `ProjectTo` o `Map` en memoria de filas de lectura a DTO; test `AssertConfigurationIsValid` por perfil. |
| VI. Forma vs negocio | ✅ | Validadores de forma; bodegas asignadas con el servicio de seguridad. |
| VII | ✅ | Logging → Validation. |
| VIII. EF Core | ✅ | `AsNoTracking`; migración solo con `AddColumn IdUsuarioMix4`; `aspnet_Users` excluida de migraciones. |
| IX. Legado | ✅ (3.5.0) | Modelos mapeados en `Infrastructure/Legado`; los slices de consulta los leen con LINQ y `AsNoTracking`, sin escribir; `aspnet_Users` en la lista (solo lectura). |
| X. 5 decimales | ✅ | `Monto.De` y suma de `Monto` en memoria. |
| XI. Seguridad | ✅ | Sesión obligatoria; bodega no asignada → 403; documento ajeno → 404. |
| XII | ✅ | El id de Mix4 viene del token. |
| XIII | N/A | Sin escrituras de existencias. |
| XIV. Test-first | ✅ | Tests en rojo con las cifras del 1052 (90.27024; 14 líneas / 90.27025). |

**Resultado**: pasa.

## Project Structure

```text
Common/Security/IUsuarioActual.cs · UsuarioActual.cs        # CAMBIO 002: int? IdUsuarioMix4
Domain/Ensamble/Documento/EnsambleCafeteria.cs              # CAMBIO 002: IdUsuarioMix4; Crear(..., idUsuarioMix4)
Infrastructure/
├── Persistence/Configuraciones/EnsambleCafeteriaConfiguration.cs   # CAMBIO 002: columna
├── Persistence/Migraciones/*_EnsambleCaf_IdUsuarioMix4.cs
└── Legado/Modelos/UsuarioLegado.cs (+ Configuración)       # aspnet_Users: UserId, UserName (solo lectura)
Features/EnsambleCafeteria/
├── CrearEnsambleCaf/CrearEnsambleCafHandler.cs             # CAMBIO 002: pasa IdUsuarioMix4
└── Consultas/
    ├── ListarDocumentos/                  Query · Validator · Handler · Endpoint · Dto · Profile
    ├── ObtenerDetalle/                    …
    └── ObtenerMateriasPrimasDescargadas/  …
tests/Features.Tests/
├── Esquema/legado-005.sql                                  # aspnet_Users mínima
├── EnsambleCafeteria/Consultas/*Tests.cs
├── EnsambleCafeteria/CrearEnsambleCafIdMix4Tests.cs
├── Perfiles/PerfilesConsultasTests.cs
└── Infraestructura/ApiFactoryConsultas.cs · ConsultasFixture.cs · SiembraConsultas.cs · RelojFijo.cs
```

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| Cambios en archivos de la 002 | FR-011 (id de Mix4). Aprobado. | No guardarlo. |
| Mapeo en memoria para filas con objetos de valor | EF no traduce partes de los objetos convertidos (R2b). | Segundo mapeo de `Pro_EnsambleCaf`. |
| Constitución 3.4.0 (`aspnet_Users`) | Nombre de usuario de Mix3 en el listado (pedido del usuario). | Mostrar solo ids. |
