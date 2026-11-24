# Contrato: 011 Ticket del ensamble aplicado

> **Cambio posterior:** el ticket también se imprime en **borrador** (200 en lugar de 422). Lleva la marca centrada «\*\*\* BORRADOR - SIN APLICAR \*\*\*» debajo del número, el encabezado de la tabla es solo `CANT  DESCRIPCION` y no trae costos, `TOTAL COSTO`, movimientos ni fecha de aplicado. Ver `docs/Ensamble_de_Combos_POS.md` («Ticket y costo por renglón»).

## `GET /api/ensambles/pos/{id}/ticket`

JWT de Mix4 Core. El ticket lo imprime el front (no es automático) y el servicio no devuelve el logo, que es una imagen que pone el front. Errores ProblemDetails: 401 sin sesión, 403 acceso denegado, 404 no existe, 422 no está aplicado.

```json
{ "ancho": 40, "lineas": ["========================================", "                 MIX 4", "..."] }
```

Las `lineas` de un ensamble aplicado, a 40 columnas (fuente monoespaciada):

```
========================================
                 MIX 4
         ENSAMBLE POS  No. 1052
========================================
Fecha   : 26/10/2026 12:40
Origen  : 111CAF
Destino : GTH
Motivo  : Consumo Personal
Usuario : cajero.esperanza
----------------------------------------
CANT  DESCRIPCION                  COSTO
----------------------------------------
4.00  Pollo a la Plancha        36.78192
      Guarnicion 1: Porcion ensalada
        mixta
      Bebida: Limonada cardamomo
----------------------------------------
                   TOTAL COSTO: 90.27024
----------------------------------------
Responsable: Responsable Alta
Observacion: Entrega para turno de la
  tarde
----------------------------------------
Mov: Egreso 20000201  Ingreso 20000202
     Recepcion 20000203
     Entrega 20000204  Motivo 20000205
----------------------------------------
Aplicado: 26/10/2026 12:41
========================================
```

- Las líneas de título (`Ticket:Encabezado`, arreglo de textos, defecto `["MIX 4"]`, y «ENSAMBLE POS  No. {id}») van centradas.
- Los campos sin dato (destino, motivo, responsable, observación, movimientos, total, fecha de aplicado) se omiten; un renglón sin costo omite el valor.

- Ninguna línea supera `ancho` (`Ticket:Ancho`, defecto 40, mínimo 16; un valor ausente, ilegible o menor que 16 usa 40; TM-U220 de 76 mm). El front imprime una línea por renglón de papel.
- Incluye el nombre del responsable, nunca el DPI.

## `GET /api/ensambles/pos/{id}`: costo por renglón (aditivo)

Cada renglón del detalle trae `costo` (decimal con 5 decimales, o `null`):

```json
{ "idRenglon": 1, "idPlatillo": 15709, "platillo": "Pollo a la Plancha", "cantidad": 4, "costo": 36.78192, "opciones": [ "…" ] }
```

- `costo` = Σ sobre [platillo + cada opción del renglón] de A5(cantidad del renglón × costo unitario del artículo), con el
  costo unitario de la línea del movimiento de ingreso del ensamble.
- `null` si el ensamble no está aplicado (sin ingreso) o si falta la línea de algún artículo del renglón; nunca 0 por falta de dato.
- Con varias líneas del mismo artículo en el ingreso se toma la de menor costo (orden explícito), para que el resultado no cambie entre consultas.
- La suma de los `costo` coincide con el `costo` del encabezado dentro de 0.00001 por ítem (redondeo). No hay estado por renglón.
- El ticket muestra el costo del renglón bajo sus guarniciones.

## `GET /api/ensambles/pos`: `fechaAplicado` (aditivo)

Cada elemento del listado trae `fechaAplicado` (`null` en borradores), el mismo valor que el detalle, para mostrarlo sin pedir cada ensamble.

## `GET /api/ensambles/pos`: `tipoFecha` (aditivo)

Parámetro opcional `tipoFecha` (`creacion` por defecto o `aplicacion`): elige si el rango de fechas, el orden y el `resumen` usan `Fecha` o `FechaAplicado`. Con `aplicacion` no aparecen borradores. Valor inválido o vacío (`tipoFecha=`): 400; el front no debe enviar el parámetro sin valor, solo omitirlo. Este parámetro y `fechaAplicado` amplían el contrato del listado de la 005 (aditivos).


## Configuración

```json
"Ticket": { "Ancho": 40, "Encabezado": [ "MIX 4" ] }
```

Ambos valores son opcionales y se leen en cada solicitud. `Ticket:Encabezado` ignora las líneas en blanco; sin ninguna usa `["MIX 4"]`.
