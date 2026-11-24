# Contrato: Eliminar EnsamblePOS en borrador

> [!NOTE]
> **Actualización EnsamblePOS (feature 008)**: Ruta actualizada a `DELETE /api/ensambles/pos/{id}`. Ver [contrato consolidado](../../008-renombrar-ensamblepos/contracts/api.md).

Base: `/api/ensambles`. Bearer JWT de Mix4 Core obligatorio.

| Operación | Ruta | Cuerpo | Respuesta |
|---|---|---|---|
| EliminarEnsamblePos | `DELETE /api/ensambles/pos/{id}` | — | 204 sin cuerpo |

## Errores (ProblemDetails)

| Código | Cuándo |
|---|---|
| 400 | `id` ≤ 0 (validación de forma). |
| 401 | Sin token o token inválido. |
| 403 | `Eliminacion:SoloCreador = true` y el usuario no creó el ensamble; o el claim de Mix4 no es numérico. |
| 404 | El ensamble no existe, es de una bodega no asignada o ya fue eliminado. |
| 422 | El ensamble está aplicado («El ensamble ya fue aplicado.» o regla de borrador). |

## Efecto en otras rutas

Un ensamble eliminado responde 404 en `GET /pos/{id}`, `GET /pos/{id}/materias-primas`,
`PUT /pos/{id}/encabezado`, `POST/PUT/DELETE /pos/{id}/renglones…`, `POST /pos/{id}/vista-previa`
y `POST /pos/{id}/aplicar`, y no aparece en `GET /pos` (tampoco cuenta en `total`). Las formas de
respuesta no cambian.

## Cliente (Mix4Front)

Botón «Eliminar» solo cuando `estado == "Borrador"`, en la tabla del listado y en la edición, con confirmación. Si
responde 204, refresca el listado o vuelve a él; si responde 404 o 422, muestra el `detail` y refresca.
