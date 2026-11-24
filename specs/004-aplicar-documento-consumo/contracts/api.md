# Contrato: aplicar documento

> [!WARNING]
> **Reemplazado por la feature 013**: `POST /api/ensambles/pos/{id}/aplicar` **se retiró** (responde 404). La cafetería envía el ensamble con `POST /pos/{id}/enviar-revision` y el destino lo aplica con `POST /pos/{id}/validar` (sin cuerpo; el responsable ya queda guardado al enviar). Las reglas de cálculo, los cinco movimientos y sus cifras no cambian. Ver [contrato de la 013](../../013-revision-destino-ensamble/contracts/api.md).

> [!NOTE]
> **Actualización EnsamblePOS (feature 008)**: Ruta actualizada a `/api/ensambles/pos/{id}/aplicar` y campo `idDocumento` renombrado a `idEnsamblePos`. Ver [contrato consolidado](../../008-renombrar-ensamblepos/contracts/api.md).

## `POST /api/ensambles/pos/{id}/aplicar`

Requiere JWT de Mix4 Core. Sin cuerpo: fecha, usuario y tipos de movimiento los pone el servidor.

### 200 OK

```json
{
  "idEnsamblePos": 1052,
  "estado": "Aplicado",
  "fechaAplicado": "2026-10-27T12:30:00",
  "idEnsamble": 4000101,
  "egreso":    { "idMovInventario": 20000201, "tipo": 23, "lineas": 14, "totalCosto": 90.27025, "totalPrecio": 20.53600 },
  "ingreso":   { "idMovInventario": 20000202, "tipo": 22, "lineas": 10, "totalCosto": 90.27024, "totalPrecio": 400.00000 },
  "recepcion": { "idMovInventario": 20000203, "tipo": 50, "lineas": 10, "totalCosto": 90.27024, "totalPrecio": 400.00000 },
  "entrega":   { "idMovInventario": 20000204, "tipo": 51, "lineas": 10, "totalCosto": 90.27024, "totalPrecio": 400.00000 }
}
```

### Errores (ProblemDetails)

| Código | Cuándo | Detalle |
|---|---|---|
| 400 | `id` ≤ 0 | errores de validación |
| 401 | sin sesión | — |
| 403 | la sesión no trae un `UserMix3Id` válido (Guid) | «Acceso denegado» |
| 404 | documento inexistente o de bodega no permitida | «El documento {id} no fue encontrado.» |
| 422 | faltantes | `detail`: «faltan 24.00000 Pan Q0.50»; `faltantes`: `[{ "idArticulo": 6374, "nombre": "Pan Q0.50", "unidad": "unidad", "requerido": 24.00000, "existencia": 0.00000, "falta": 24.00000 }]` |
| 422 | ya aplicado (incluida la solicitud concurrente que pierde) | «El documento ya fue aplicado.» |
| 422 | sin destino; destino inexistente, de baja, de tipo no permitido o igual a la cafetería | mensaje de la regla |
| 422 | sin renglones, ítem en error de configuración o descuadre | motivos del cálculo |

En todo rechazo no se escribe nada.

> **Extensión**: `faltantes[].unidad` (string, unidad por defecto del artículo; `""` si no hay), igual que en la vista previa
> ([specs/003-vista-previa-materias-primas/contracts/api.md](../../003-vista-previa-materias-primas/contracts/api.md)).
