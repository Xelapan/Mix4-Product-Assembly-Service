# Data Model: 009

Sin cambios de esquema ni migraciones. Campos agregados a las respuestas (aditivos):

| Respuesta | Campo nuevo |
|---|---|
| Catálogos de bodega y destino | `codigo` en mayúscula (y `nombre` se conserva) |
| Listado y detalle | `bodega` y `destino` como código en mayúscula |
| Detalle | `renglones[].opciones[].opcionTipo`, `observacionTexto` |
| Vista previa | `renglones[]` (`idRenglon?`, `idPlatillo`, `cantidad`, `costo`, `estado`, `tieneFaltante`, `opciones[]`), `faltantes[].unidad` |
| 422 de aplicar | `faltantes[].unidad` |
| Listado | `resumen` (`totalBorradores`, `totalAplicados`, `costoAplicado`) y parámetro `usuario` |
| Platos fuertes | parámetro `buscar` |

Contratos: `specs/002…/contracts/api.md`, `specs/003…`, `specs/004…`, `specs/005…` y `specs/008…`.
