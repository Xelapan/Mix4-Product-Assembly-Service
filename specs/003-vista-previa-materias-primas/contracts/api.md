# Contract: Vista previa de materias primas

> [!NOTE]
> **Actualización EnsamblePOS (feature 008)**: Ruta actualizada a `/api/ensambles/pos/{id}/vista-previa`, y campos renombrados a `montoEnsamblePos` y `enEnsamblePos`. Ver [contrato consolidado](../../008-renombrar-ensamblepos/contracts/api.md).

`POST /api/ensambles/pos/{id}/vista-previa` — requiere `Authorization: Bearer {JWT de Mix4 Core}`.

## Solicitud

```json
{
  "renglon": {
    "idPlatillo": 6508,
    "cantidad": 2.00000,
    "opciones": [
      { "idOpcionTipo": "…GUARNICION1…", "idArticulo": 6540 },
      { "idOpcionTipo": "…GUARNICION2…", "idArticulo": 6541 },
      { "idOpcionTipo": "…BEBIDA…",      "idArticulo": 18182 },
      { "idOpcionTipo": "…PAN16…",       "idArticulo": 27738 }
    ]
  },
  "idRenglonEditado": null
}
```

- `renglon` opcional (sin él: solo el documento). `idRenglonEditado` opcional (al editar; exige `renglon`).

## Respuesta 200

```json
{
  "montoEnsamblePos": 56.39063, "montoRenglon": 30.81338, "montoTotal": 87.20401,
  "sumaPorItem": 87.20402, "numeroLineas": 23,
  "esAplicable": false, "motivos": ["faltan 3.62525 frijol colorado"],
  "acumulado": [
    { "idArticulo": 80401, "nombre": "pr cordon blue", "unidad": "unidad", "gasto": false, "enEnsamblePos": 0.00000,
      "esteRenglon": 2.00000, "total": 2.00000, "costo": 10.97377, "monto": 21.94754,
      "existencia": 21.00000, "estado": "ok", "falta": null }
  ],
  "porItem": [
    { "idArticulo": 6508, "nombre": "Cordon Bleu", "cantidad": 2.00000, "estado": "ConFormula",
      "soloIngreso": false, "costoUnitario": 11.75855, "sumaInsumos": 23.51709, "esDelRenglon": true,
      "tieneFaltante": false, "insumos": [ { "idArticulo": 80401, "nombre": "pr cordon blue", "unidad": "unidad", "gasto": false,
      "cantidad": 2.00000, "costo": 10.97377, "monto": 21.94754, "conFaltante": false } ] }
  ],
  "faltantes": [ { "idArticulo": 80412, "nombre": "frijol colorado", "unidad": "libra", "requerido": 0.37500,
                   "existencia": -3.25025, "falta": 3.62525 } ],
  "renglones": [
    { "idRenglon": 21, "idPlatillo": 6528, "cantidad": 3.00000, "costo": 29.21784, "estado": "ConFormula",
      "tieneFaltante": false,
      "opciones": [ { "idOpcionTipo": "EMBUTIDO", "idArticulo": 20093, "estado": "ConFormula", "tieneFaltante": false } ] },
    { "idRenglon": null, "idPlatillo": 6508, "cantidad": 2.00000, "costo": 30.81340, "estado": "ConFormula",
      "tieneFaltante": false,
      "opciones": [ { "idOpcionTipo": "PAN_16", "idArticulo": 27738, "estado": "SinFormula", "tieneFaltante": false } ] }
  ]
}
```

## Errores

| Código | Cuándo |
|---|---|
| 401 | Sin token o token inválido. |
| 404 | Documento inexistente o de una bodega no permitida para el usuario. |
| 400 | Forma inválida (`id` ≤ 0, cantidad ≤ 0, opción sin tipo, `idRenglonEditado` sin `renglon`). |
| 422 | Documento aplicado; renglón editado que no existe; reglas del renglón (dos opciones en un tipo, opción no configurada, platillo que no es plato fuerte). |

La vista previa **no escribe** nada (ni documento, ni renglones, ni existencias).

> **Extensión feature 007**: campo `unidad` (string, nombre de la unidad por defecto del artículo; `""` si no hay) agregado a `acumulado[]` e `insumos[]`. Ver [specs/007-unidad-codigo-articulo/contracts/api.md](../../007-unidad-codigo-articulo/contracts/api.md).

> **Extensión (costo y estado por renglón, unidad en faltantes)**: cambios aditivos; ningún campo existente cambia.
>
> - `renglones[]`: un elemento por cada renglón guardado del ensamble, en orden de `idRenglon`, y al final el renglón en
>   captura con `idRenglon: null`. Si la solicitud trae `idRenglonEditado`, ese renglón guardado no aparece: lo reemplaza el
>   renglón en captura (con `idRenglon: null`). Sin ensamble guardado ni renglón en captura, la lista es `[]`.
> - `renglones[].costo` = `cantidad × (costo unitario del platillo + Σ costo unitario de cada opción)`, con los
>   `costoUnitario` de `porItem` del cálculo total y un único redondeo a 5 decimales. No hay lecturas adicionales.
>   La suma de `costo` de los renglones puede diferir de `sumaPorItem` y de `montoTotal` por el redondeo de cada ítem, dentro
>   de la tolerancia del cuadre (0.00001 × ítems con fórmula). Con el 1053 y el renglón 3: Σ renglones 87.20404 contra
>   `sumaPorItem` 87.20402 y `montoTotal` 87.20401; el costo del renglón 3 es 30.81340 y su `montoRenglon` 30.81338.
> - `renglones[].estado` y `opciones[].estado` son el `estado` del ítem en `porItem` (`"ConFormula"`, `"SinFormula"`,
>   `"ErrorConfiguracion"`); `tieneFaltante` es el del ítem y el del renglón es verdadero si el platillo o alguna opción
>   tiene faltante.
> - `faltantes[].unidad` (string): unidad por defecto del artículo; `""` si no hay. Es por artículo, no lleva `gasto`.
>   La misma extensión aplica a los `faltantes` del 422 de aplicar (ver
>   [specs/004-aplicar-documento-consumo/contracts/api.md](../../004-aplicar-documento-consumo/contracts/api.md)).
> - Cambios de la 008: ver [specs/008-renombrar-ensamblepos/contracts/api.md](../../008-renombrar-ensamblepos/contracts/api.md).
