# Implementation Plan: Ajustes de integración con el front (retroactivo)

**Branch**: `009-ajustes-integracion-front` | **Date**: 2026-10-29 | **Spec**: [spec.md](./spec.md)

**Input**: `specs/009-ajustes-integracion-front/spec.md`

**Naturaleza**: documenta decisiones ya implementadas y probadas; no rediseña. Los contratos JSON están en las
features 002, 003, 004, 005 y 008.

## Summary

Nueve ajustes aditivos, todos en el código actual:

1. CORS por entorno (`Program.cs`).
2. Origen y destino por tipos de entidad configurables, leídos de `IConfiguration` en cada solicitud.
3. Código en mayúscula para bodega y destino (`Common/Presentacion/CodigoEntidad`).
4. Búsqueda de platos fuertes en el servidor (`Contains`, orden por `Nombre.Length`, `Take` en SQL).
5. Detalle con `opcionTipo` y `observacionTexto`.
6. Vista previa con `renglones[]` calculados con los costos unitarios por ítem ya calculados (sin consultas extra) y
   `faltantes[].unidad`.
7. Listado con `resumen` (una consulta agregada `GroupBy(Estado)`) y filtro `usuario`.
8. `IFormulaciones.ObtenerVariasAsync`: un conteo y una lectura de precios por lote; el SP sigue por (artículo,
   cantidad).
9. Observación de movimientos «Ensamble {n} …».

Las unidades salen de `UnidadesArticulo` (feature 007).

## Technical Context

**Language/Version**: C# 14 / .NET 10. **Dependencies**: las existentes; ninguna nueva.

**Storage**: sin cambios de esquema ni migraciones. Lecturas de MIX3 ya permitidas por la constitución.

**Testing**: xUnit + Shouldly + Testcontainers. Cifras de referencia: 1052 → 90.27024 y 14 líneas / 90.27025;
1053 con R3 → 87.20401 / 87.20402.

**Performance Goals**: vista previa del 1053 con R3 de 47 a 21 consultas (mediana 221.5 ms → 94.4 ms en contenedor).

**Constraints**: aditivo para el front; sin `Math.Round` fuera del helper; solo lectura en consultas.

## Constitution Check (3.6.2)

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | Cambios dentro de los slices de catálogos, consultas y vista previa; `CodigoEntidad` es un helper de presentación compartido. |
| II–III. Dominio | ✅ | `FilaRenglon`, `ConstructorVistaPrevia` y `IFormulaciones` no referencian infraestructura. |
| IV. CQRS | ✅ | Solo se tocan consultas y la vista previa (consulta). |
| V. AutoMapper | ✅ | Perfiles con `AssertConfigurationIsValid`; la vista previa conserva mapeo manual. |
| VI. Forma vs negocio | ✅ | Validadores de forma: `buscar` y `usuario` ≤ 100 caracteres. |
| VIII. EF Core | ✅ | `AsNoTracking`; sin migraciones; el resumen es una consulta agregada traducida a SQL. |
| IX. Tablas compartidas | ✅ | Solo lecturas de tablas ya listadas (incluye `Gen_Multiplos` y `Gen_UnidadMedida`, 3.6.0). SP de fórmula sin cambios. |
| X. 5 decimales | ✅ | Costo por renglón y `costoAplicado` con `Redondeo.A5`/`Monto`; ningún `Math.Round` fuera del helper. |
| XI. Seguridad | ✅ | Origen limitado por tipo y por asignación del usuario; documentos de bodegas ajenas siguen siendo 404. |
| XIV. Test-first | ✅ | Cada cambio nació con prueba en rojo (ver `tasks.md`); pendientes marcados. |

**Resultado**: pasa. Excepciones en Complexity Tracking.

## Project Structure

```text
Program.cs                                                        # CORS
Common/Presentacion/CodigoEntidad.cs                              # formato del código (Trim + mayúscula)
Common/Security/AutorizacionCafeteria.cs                          # Origen:TiposEntidad
Common/Exceptions/GlobalExceptionHandler.cs                       # faltantes[].unidad en el 422
Features/Catalogos/ObtenerBodegasUsuario|ObtenerBodegasDestino/   # código + orden
Features/Catalogos/ObtenerPlatosFuertes/                          # buscar, 5/10, orden por largo
Features/EnsambleCafeteria/Consultas/NombresConsulta.cs           # bodega/destino por código; tipos de opción
Features/EnsambleCafeteria/Consultas/ObtenerDetalle|ListarEnsamblesPos/
Features/EnsambleCafeteria/VistaPrevia/                           # renglones[], faltantes[].unidad
Domain/Calculo/VistaPrevia/FilaRenglon.cs · ConstructorVistaPrevia.cs
Domain/Calculo/Aplicacion/PlanAplicacion.cs                       # «Ensamble {n}»
Domain/Puertos/IFormulaciones.cs · Infrastructure/Persistence/Formulaciones.cs
Infrastructure/Persistence/UnidadesArticulo.cs                    # unidades (007)
```

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| `GlobalExceptionHandler` resuelve las unidades de los faltantes con `RequestServices` | El handler de excepciones no recibe dependencias de consulta; si falla la lectura responde 422 con unidad vacía y un warning. | Inyectar el lector en el handler (cambia su ciclo de vida). |
| Orden de los catálogos de bodega en memoria (`ParaMostrar()`) | El orden depende del código ya formateado (`Trim` y mayúscula), que EF no traduce igual en todos los casos. | Ordenar por `Codigo` en SQL (orden distinto si hay espacios o minúsculas). |
| `IFormulaciones` gana `ObtenerVariasAsync` y `ObtenerAsync` se conserva | Reduce de 47 a 21 consultas sin perder la llamada individual que usan pruebas manuales. | Reemplazar `ObtenerAsync` (rompe usos existentes). |
| `PaginaDto<T>` reemplazado por `ListadoEnsamblesPosDto` | El listado ahora incluye `resumen`; `PaginaDto<T>` solo se usaba ahí. | Mantener `PaginaDto<T>` y agregar el resumen aparte. |
