# Contrato: consultas de ensambles

> [!NOTE]
> **Actualización EnsamblePOS (feature 008)**: Rutas migradas de `/api/ensambles/documentos` a `/api/ensambles/pos`, y campo `idDocumento` a `idEnsamblePos`. Ver [contrato consolidado](../../008-renombrar-ensamblepos/contracts/api.md).

Todas requieren JWT de Mix4 Core. Montos con 5 decimales. Errores con ProblemDetails: 400 forma inválida,
401 sin sesión, 403 bodega no asignada, 404 ensamble ajeno o inexistente.

> [!NOTE]
> **Ensambles eliminados (feature 006)**: Los ensambles eliminados con borrado lógico (`Debaja IS NOT NULL`) no aparecen en `GET /pos` (no se incluyen en `elementos` ni en `total`) y responden **404** en `GET /pos/{id}` y `GET /pos/{id}/materias-primas`.

## `GET /api/ensambles/pos`

Query: `fechaInicio`, `fechaFin` (yyyy-MM-dd, requeridas), `bodegas` (repetible; vacío = todas las
asignadas), `estado`, `idEnsamblePos`, `idUsuarioMix3`, `idUsuarioMix4`, `idMotivo`, `idDestino`,
`renglonesMin`, `renglonesMax`, `costoMin`, `costoMax`, `idMovimiento`, `usuario`, `pagina` (1), `tamano` (20, máx 100).

```json
{ "pagina": 1, "tamano": 20, "total": 3,
  "elementos": [ { "idEnsamblePos": 1052, "idBodega": 59, "bodega": "111CAF",
    "fecha": "2026-10-26T12:40:00", "idUsuarioMix3": "…", "idUsuarioMix4": 3096, "usuario": "cajero.esperanza",
    "idMotivo": 43, "motivo": "Consumo Personal", "idDestino": 70373, "destino": "GTH",
    "renglones": 3, "costo": 90.27024, "estado": "Aplicado",
    "idEgreso": 20000201, "idIngreso": 20000202, "idRecepcion": 20000203, "idEntrega": 20000204 } ],
  "resumen": { "totalBorradores": 1, "totalAplicados": 2, "costoAplicado": 151.67024 } }
```

- `usuario` (opcional, máx 100 caracteres tras recortar espacios; más es 400): filtra los ensambles cuyo creador tiene un
  `UserName` de Mix3 (`aspnet_Users`) que contiene el texto, sin distinguir mayúsculas según la colación de la base. La
  búsqueda es `LIKE` en SQL con `%` y `_` tomados como texto literal. Se combina con el resto de los filtros; un ensamble
  cuyo creador no tiene fila en `aspnet_Users` no coincide.
- `resumen` se calcula sobre el filtro completo (todos los filtros, incluido `estado`), no sobre la página, con una consulta
  agregada por estado: `totalBorradores`, `totalAplicados` y `costoAplicado` (suma de `costo`, el `TotalCosto` del ingreso,
  de los aplicados del filtro, 5 decimales). Sin resultados: `{ "totalBorradores": 0, "totalAplicados": 0, "costoAplicado": 0 }`.
- `bodega` y `destino` (en el listado y en el detalle) son el código de `Gen_Entidad` sin espacios a los lados y en
  mayúscula (p. ej. `"111CAF"`, `"101CAF"`, `"GTH"`); si la entidad no tiene código, su nombre con el mismo formato. Los
  ejemplos de este documento anteriores a ese cambio pueden mostrar el nombre; el valor real es el código. `idBodega` e
  `idDestino` no cambian.
- Cambios de la 008: ver [specs/008-renombrar-ensamblepos/contracts/api.md](../../008-renombrar-ensamblepos/contracts/api.md).

## `GET /api/ensambles/pos/{id}`

Encabezado + `renglones[]` con `opciones[]` (data-model.md).

Campos relevantes del detalle:

- `observaciones`: observación final, motivo + `" - "` + texto (sin cambios).
- `observacionTexto`: solo el texto que escribió el usuario, sin el motivo; `""` si no hay. Sirve para editar el
  encabezado en la pantalla de captura.
- `renglones[].opciones[].idOpcionTipo`: id del tipo de opción, tal como lo guarda el ensamble (mayúsculas, sin espacios).
- `renglones[].opciones[].opcionTipo`: nombre del tipo de opción (p. ej. `"Guarnicion 1"`). Sale de
  `Pos_BusquedaOpcion @TipoBusqueda = 1` con el alias POS del platillo (una llamada por platillo distinto; comparación de
  `idOpcionTipo` sin distinguir mayúsculas ni espacios). Si no se encuentra (platillo sin alias o tipo ausente en el
  procedimiento) devuelve el mismo `idOpcionTipo`; la consulta nunca falla por esto.

```json
{ "idEnsamblePos": 1052, "observaciones": "Consumo Personal - Almuerzo personal turno mañana",
  "observacionTexto": "Almuerzo personal turno mañana",
  "renglones": [ { "idRenglon": 1, "idPlatillo": 15709, "platillo": "Pollo a la Plancha", "cantidad": 4,
    "opciones": [ { "idOpcionTipo": "GUARNICION_1", "opcionTipo": "Guarnicion 1", "idArticulo": 6469,
      "articulo": "Porcion ensalada mixta" } ] } ] }
```

## `GET /api/ensambles/pos/{id}/materias-primas`

```json
{ "idEnsamblePos": 1052, "idEgreso": 20000201, "descargado": true,
  "lineas": [ { "idArticulo": 19690, "articulo": "pechuga pollo bandeja", "unidad": "libra", "cantidad": 1.21860, "costo": 24.35200, "monto": 29.67535 } ],
  "total": 90.27025 }
```

> **Extensión feature 007**: campo `unidad` (string, nombre de la unidad por defecto del artículo; `""` si no hay) agregado a `lineas[]`. Ver [specs/007-unidad-codigo-articulo/contracts/api.md](../../007-unidad-codigo-articulo/contracts/api.md).

## Nota: ver 010

`GET /pos` y `GET /pos/{id}` agregan `idResponsable`, `responsable` (solo el nombre, nunca el DPI) e `idMovimientoMotivo`;
son `null` en borradores y en los aplicados antes de la 010. Ver [010](../../010-bodegas-motivos-responsable/contracts/api.md).

## Nota: `fechaAplicado` en el listado

Cada elemento de `GET /pos` agrega `fechaAplicado` (fecha y hora, igual que en el detalle); es `null` en los borradores.

## Nota: `tipoFecha` en el listado

`GET /pos` acepta `tipoFecha` (`creacion` por defecto, o `aplicacion`; sin distinguir mayúsculas). El rango `fechaInicio`/`fechaFin` filtra por `Fecha` con `creacion` y por `FechaAplicado` con `aplicacion` (los borradores quedan fuera). El orden descendente y el `resumen` usan la misma fecha. Otro valor responde 400.


## Nota: `responsable`, `ordenarPor` y `direccion` en el listado

`GET /pos` acepta `responsable` (texto contenido en el nombre, sin distinguir mayúsculas) y `ordenarPor` con `idEnsamblePos`, `fecha`, `fechaAplicado`, `bodega`, `usuario`, `responsable`, `motivo`, `destino`, `renglones`, `costo` o `estado`, junto con `direccion` (`asc` por defecto o `desc`). Los nombres se ordenan por su texto; los nulos quedan siempre al final; el desempate es `idEnsamblePos` descendente. Sin `ordenarPor` se conserva el orden por fecha descendente. Un valor inválido responde 400.
