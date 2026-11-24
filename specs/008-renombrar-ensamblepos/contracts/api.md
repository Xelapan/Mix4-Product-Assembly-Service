# Contrato: rutas y campos nuevos (cambio de golpe)

Base `/api/ensambles`. Auth sin cambios. Comportamiento, códigos de estado y cifras sin cambios.

## Rutas

| Antes | Después |
|---|---|
| `POST /documentos` | `POST /pos` |
| `GET /documentos` | `GET /pos` |
| `GET /documentos/{id}` | `GET /pos/{id}` |
| `DELETE /documentos/{id}` | `DELETE /pos/{id}` |
| `PUT /documentos/{id}/encabezado` | `PUT /pos/{id}/encabezado` |
| `POST /documentos/{id}/renglones` | `POST /pos/{id}/renglones` |
| `PUT /documentos/{id}/renglones/{idRenglon}` | `PUT /pos/{id}/renglones/{idRenglon}` |
| `DELETE /documentos/{id}/renglones/{idRenglon}` | `DELETE /pos/{id}/renglones/{idRenglon}` |
| `POST /documentos/{id}/vista-previa` | `POST /pos/{id}/vista-previa` |
| `POST /documentos/{id}/aplicar` | `POST /pos/{id}/aplicar` |
| `GET /documentos/{id}/materias-primas` | `GET /pos/{id}/materias-primas` |
| `/catalogos/...` | sin cambio |

## Campos JSON

| Antes | Después | Dónde |
|---|---|---|
| `idDocumento` | `idEnsamblePos` | respuestas de crear, aplicar, listado, detalle y materias primas; filtro del listado |
| `enDocumento` | `enEnsamblePos` | `vista-previa` → `acumulado[]` |
| `montoDocumento` | `montoEnsamblePos` | `vista-previa` |

Todos los demás campos se conservan: `idEnsamble`, `idEgreso`, `idIngreso`, `idRecepcion`, `idEntrega`, `estado`,
`renglones`, `unidad`, etc. Los valores de `estado` siguen siendo «Borrador» y «Aplicado».

## Mensajes

Redacción genérica, sin «documento» ni «POS». Por ejemplo: «El ensamble ya fue aplicado.», «El ensamble 1052 no fue
encontrado.». El `detail` del ProblemDetails cambia de texto; el `status` no cambia.

## Coordinación

Este contrato se envía a `ensamble-front` antes de cambiar el servicio. No hay rutas duales.

## Bodega y destino como código

En el listado (`GET /pos`) y el detalle (`GET /pos/{id}`), los textos `bodega` y `destino` son el código de
`Gen_Entidad` sin espacios a los lados y en mayúscula (por ejemplo `"111CAF"`, `"GTH"`); si la entidad no tiene código,
el nombre con el mismo formato. `idBodega` e `idDestino` no cambian. En los catálogos `catalogos/bodegas` y
`catalogos/destinos`, `codigo` se devuelve con ese mismo formato y `nombre` se conserva.

## Extensiones aditivas posteriores

Sin renombrar ni quitar campos; solo se agregan.

| Dónde | Campo nuevo | Contrato |
|---|---|---|
| `POST /pos/{id}/vista-previa` | `renglones[]` (`idRenglon`, `idPlatillo`, `cantidad`, `costo`, `estado`, `tieneFaltante`, `opciones[]`) | [003](../../003-vista-previa-materias-primas/contracts/api.md) |
| `POST /pos/{id}/vista-previa` | `faltantes[].unidad` | [003](../../003-vista-previa-materias-primas/contracts/api.md) |
| `POST /pos/{id}/aplicar` (422) | `faltantes[].unidad` | [004](../../004-aplicar-documento-consumo/contracts/api.md) |
| `GET /pos` | `resumen` (`totalBorradores`, `totalAplicados`, `costoAplicado`) y filtro `usuario` | [005](../../005-consultas-documentos-ensambles/contracts/api.md) |

## Nota: ver 010

`POST /pos/{id}/aplicar` ahora lleva cuerpo `{ "dpiResponsable": "…" }` y su respuesta agrega `movimientoMotivo` y
`responsable`; el listado y el detalle agregan `idResponsable`, `responsable` e `idMovimientoMotivo`. Ver
[010](../../010-bodegas-motivos-responsable/contracts/api.md).
