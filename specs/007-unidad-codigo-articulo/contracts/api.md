# Contrato: Unidad de medida (cambios aditivos)

> [!NOTE]
> **Actualización EnsamblePOS (feature 008)**: Rutas migradas a `/api/ensambles/pos/...` y campos `idDocumento`/`enDocumento` a `idEnsamblePos`/`enEnsamblePos`. Ver [contrato consolidado](../../008-renombrar-ensamblepos/contracts/api.md).

No hay rutas nuevas. Se agrega `unidad` (string, nombre de la unidad por defecto del artículo; `""` si no está
configurada) en las listas de estas dos rutas. Ningún campo existente cambia.

## POST /api/ensambles/pos/{id}/vista-previa (003)

```json
{
  "acumulado": [
    { "idArticulo": 0, "nombre": "aceite girasol", "unidad": "galón", "gasto": false, "enEnsamblePos": 0.01978,
      "esteRenglon": 0.01244, "total": 0.03222, "costo": 0, "monto": 1.43267, "existencia": 5.00000,
      "estado": "ok", "falta": null }
  ],
  "porItem": [
    { "idArticulo": 0, "nombre": "Cordon Bleu", "cantidad": 2.00000, "estado": "ConFormula", "...": "...",
      "insumos": [
        { "idArticulo": 0, "nombre": "pr cordon blue", "unidad": "unidad", "gasto": false,
          "cantidad": 2.00000, "costo": 10.97377, "monto": 21.94754, "conFaltante": false }
      ] }
  ]
}
```

## GET /api/ensambles/pos/{id}/materias-primas (005)

```json
{
  "idEnsamblePos": 1052, "idEgreso": 20000201, "descargado": true, "total": 90.27025,
  "lineas": [
    { "idArticulo": 0, "articulo": "pechuga pollo bandeja", "unidad": "libra",
      "cantidad": 0.00000, "costo": 0.00000, "monto": 29.67535 }
  ]
}
```

Los valores de ejemplo de `idArticulo` y cantidades son ilustrativos; las cifras reales son las del documento de
referencia. El código del artículo es `idArticulo`.
