# Data Model: Unidad de medida

## Tablas de MIX3 (solo lectura, `ExcludeFromMigrations`)

| Tabla | Modelo | Columnas usadas | Notas |
|---|---|---|---|
| `Gen_Multiplos` | `UnidadArticulo` | `IdArticulo int`, `IdUnidadMedida int`, `IdTipoMultiplo int` (todas NOT NULL) | Llave del modelo: `(IdArticulo, IdUnidadMedida, IdTipoMultiplo)`. Se filtra `IdTipoMultiplo = 1` (unidad por defecto; única por artículo en MIXJulio). `Multiplo` y `FechaI` no se mapean. |
| `Gen_UnidadMedida` | `UnidadMedida` | `IdUnidadMedida int`, `Nombre varchar` | `Codigo`, `IdTipoUnidadMedida`, `FechaI` y `Debaja` no se mapean. No se filtra por `Debaja` (el SP tampoco lo hace). |

## Lector

`UnidadesArticulo.NombresAsync(db, IReadOnlyCollection<int> idsArticulo, ct) → Dictionary<int, string>`:
`Gen_Multiplos (tipo 1)` join `Gen_UnidadMedida`, con `AsNoTracking`. Un artículo sin fila tipo 1 no aparece, y quien
llama usa `""`.

## DTOs (campos nuevos, sin cambios en los existentes)

| DTO | Campo nuevo | Valor |
|---|---|---|
| `FilaAcumuladoDto` (vista previa, acumulado) | `Unidad : string` | Unidad del `IdArticulo`, o `""` |
| `FilaInsumoDto` (vista previa, insumos por ítem) | `Unidad : string` | Unidad del `IdArticulo`, o `""` |
| `LineaMateriaPrimaDto` (materias primas descargadas) | `Unidad : string` | Unidad del `IdArticulo`, o `""` |

Las líneas normal y de gasto de un mismo artículo (sandía) llevan la misma unidad.
