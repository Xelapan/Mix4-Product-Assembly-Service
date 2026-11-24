# Contract: API de captura del documento de consumo

Todos los endpoints exigen `Authorization: Bearer {JWT de Mix4 Core}` → sin token o token inválido: **401**.
Crear en una bodega fuera de las bodegas de cafetería del usuario: **403**. Operar sobre un documento
que no existe o cuya bodega no está permitida para el usuario: **404** (los documentos ajenos son
invisibles). Los catálogos globales solo exigen token. Error de forma (FluentValidation):
**400** `ValidationProblemDetails`. Regla de negocio (agregado): **422** `ProblemDetails`. No encontrado:
**404**. Prefijo: `/api/ensambles`.

> [!NOTE]
> **Actualización EnsamblePOS (feature 008)**: Las rutas `/api/ensambles/documentos` se renombraron a `/api/ensambles/pos` y el identificador `idDocumento` a `idEnsamblePos`. Ver [contrato consolidado](../../008-renombrar-ensamblepos/contracts/api.md).

## Comandos (`Features/EnsambleCafeteria`)

| Caso de uso | Método y ruta | Cuerpo | Respuesta |
|---|---|---|---|
| CrearEnsamblePos | `POST /api/ensambles/pos` | `{ "idBodega": 59 }` | 201 `{ "idEnsamblePos": 1052 }` |
| CambiarEncabezado | `PUT /api/ensambles/pos/{id}/encabezado` | `{ "idMotivo": 43, "observaciones": "Almuerzo personal turno mañana", "idDestino": 70373 }` | 204 |
| AgregarRenglon | `POST /api/ensambles/pos/{id}/renglones` | `{ "idPlatillo": 15709, "cantidad": 1.00000, "opciones": [ { "idOpcionTipo": "…", "idArticulo": 6469 } ] }` | 200 `{ "idRenglon": 1 }` (el existente si se agrupó) |
| EditarRenglon | `PUT /api/ensambles/pos/{id}/renglones/{idRenglon}` | igual que agregar | 200 `{ "idRenglon": n }` (el sobreviviente si se fusionó) |
| EliminarRenglon | `DELETE /api/ensambles/pos/{id}/renglones/{idRenglon}` | — | 204 |
| EliminarEnsamblePos | `DELETE /api/ensambles/pos/{id}` | — | 204 (ver [006-eliminar-documento-borrador](../../006-eliminar-documento-borrador/contracts/api.md)) |

**Validadores (forma)**: `idBodega > 0`; `idMotivo` ∈ {43, 46} o null; `observaciones` ≤ 500;
`idDestino > 0` o null; `idPlatillo > 0`; `cantidad > 0`; `opciones` no null; cada opción con
`idOpcionTipo` no vacío (≤ 36) e `idArticulo > 0`.

**Fecha y usuario** nunca se reciben: los pone el servidor.

## Consultas (`Features/Catalogos`)

| Consulta | Método y ruta | Respuesta |
|---|---|---|
| ObtenerBodegasUsuario | `GET /api/ensambles/catalogos/bodegas` | `[ { "idEntidad": 59, "nombre": "…", "codigo": "111CAF" } ]` (solo cafeterías del usuario; ver «Código de bodegas y destinos») |
| ObtenerBodegasDestino | `GET /api/ensambles/catalogos/destinos` | `[ BodegaDto ]` (tipos configurados, sin baja; ver «Código de bodegas y destinos») |
| ObtenerMotivos | `GET /api/ensambles/catalogos/motivos` | `[ { "idMotivo": 43, "nombre": "Consumo Personal" }, { "idMotivo": 46, "nombre": "Capacitaciones" } ]` |
| ObtenerPlatosFuertes | `GET /api/ensambles/catalogos/platos-fuertes?buscar=` | `[ { "idArticulo": 15709, "nombre": "Pollo a la Plancha", "precio": 39.00000 } ]`; ver «Búsqueda de platos fuertes» |
| ObtenerOpcionesPlatillo | `GET /api/ensambles/catalogos/platos-fuertes/{idPlatillo}/opciones` | `[ { "idOpcionTipo": "…", "nombre": "Guarnicion 1", "opciones": [ { "idArticulo": 6469, "nombre": "Porcion ensalada mixta" } ] } ]`; 404 si no es plato fuerte |

### Código de bodegas y destinos

`codigo` de `BodegaDto` es el texto a mostrar: el código de `Gen_Entidad` sin espacios a los lados y en mayúscula
(`"  gth2 "` → `"GTH2"`); si la entidad no tiene código, el nombre con el mismo formato. `nombre` se conserva sin
cambios. Ambos catálogos vienen ordenados por `codigo`.

### Búsqueda de platos fuertes

`buscar` (opcional, máximo 100 caracteres tras quitar espacios; si no, 400):

- Sin `buscar` (ausente, vacío o solo espacios): los **5** primeros platos fuertes válidos.
- Con `buscar`: las **10** primeras coincidencias cuyo `nombre` contiene el texto, sin distinguir mayúsculas.
- En ambos casos el orden es por largo del `nombre` ascendente y, a igual largo, por `nombre`.
- Los filtros de plato fuerte no cambian (activo, categoría 19, fórmula autorizada, opciones POS) y la forma de la
  respuesta tampoco.

## Configuración (`appsettings.json`, secretos fuera del repositorio)

```json
{
  "Jwt": { "Issuer": "https://mix4.xelapan.net", "Audience": "https://mix4.xelapan.net", "Key": "" },
  "Destinos": { "TiposEntidad": [1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,21] },
  "Mix3": { "IdEmpresa": 1 },
  "MediatR": { "LicenseKey": "" }
}
```
