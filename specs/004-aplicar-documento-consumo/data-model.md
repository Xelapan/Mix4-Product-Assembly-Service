# Data Model: Aplicar el documento de consumo

## Dominio

### EnsambleCafeteria (agregado, cambios aprobados)

| Miembro | Regla |
|---|---|
| `VerificarAplicable()` | Estado Borrador (si no: «El documento ya fue aplicado.»); al menos un renglón; `Destino` no nulo («Debe elegir la bodega destino para aplicar.»). |
| `VerificarCalculo(ResultadoCalculo c)` | `c.Faltantes` no vacío → `FaltanteExistenciasException`; `!c.EsAplicable` → `ReglaNegocioException` con `c.Motivos`. |
| `Aplicar(ResultadoCalculo c, MovimientosAplicados ids, DateTime fecha)` | Repite ambas verificaciones; `Estado = Aplicado`, `FechaAplicado = fecha`, `IdEgreso`, `IdIngreso`, `IdEnsamble`, `IdRecepcion`, `IdEntrega`. Reemplaza `MarcarAplicado()`. |

Transición: `Borrador (0) → Aplicado (1)`; sin vuelta atrás. `Estado` es token de concurrencia.

### MovimientosAplicados (nuevo)

`record MovimientosAplicados(int IdEgreso, int IdIngreso, int IdEnsamble, int IdRecepcion, int IdEntrega)`.

### Movimiento / DetalleMovimiento (`Domain/Model`, cambios aprobados)

| Campo | Tipo | Regla |
|---|---|---|
| Fecha | DateTime | fecha de aplicación (Guatemala) |
| IdBodega | int | bodega cuya existencia se mueve |
| IdEntidad | int | contraparte (cafetería en 23/22; origen en 50; destino en 51) |
| IdTipoMov | int | de `TipoOperacion` (23, 22, 50, 51) |
| Sentido | Entrada / Salida | 23 y 51 salida; 22 y 50 entrada |
| Observaciones | string | «Documento {n} · {observación final}» |
| IdUsuario | Guid | `UserMix3Id` de la sesión |
| Renglones | DetalleMovimiento | un artículo por renglón; cantidad > 0; precio y costo ≥ 0 |
| TotalCosto / TotalPrecio | Monto | Σ A5(cantidad × costo) / Σ A5(cantidad × precio) |

### PlanAplicacion (nuevo, puro)

`Armar(EnsambleCafeteria, ResultadoCalculo, TipoOperacion, Guid idUsuario, DateTime fecha)` →
`(Movimiento Egreso, Movimiento Ingreso, Movimiento Recepcion, Movimiento Entrega)`.

### FaltanteExistenciasException (nuevo)

`Exception` con `IReadOnlyList<Faltante> Faltantes` (tipo de la 001) y mensaje «faltan {falta} {nombre}».

### IMovimientosInventario (puerto nuevo)

```text
Task ValidarDestinoAsync(int idDestino, int idCafeteria, CancellationToken ct)   // existe, Debaja null, tipo en Destinos:TiposEntidad, ≠ cafetería
Task<int> RegistrarAsync(Movimiento movimiento, CancellationToken ct)            // cabecera + detalle + existencias + bitácora; devuelve IdMovInventario
Task<int> RegistrarEnsambleAsync(int idIngreso, int idEgreso, CancellationToken ct)
```

## Legado (modelos de escritura, `ExcludeFromMigrations`)

| Modelo | Tabla | Columnas usadas |
|---|---|---|
| MovimientoLegado | Inv_Movimiento | IdMovInventario (identity), Fecha (date), TotalCosto, TotalPrecio, IdBodega, IdEntidad, IdTipoMov, Estado, Observaciones (text), IdUsuario (uniqueidentifier), NoFactura, Serie, Iva, Isr, Reclasificado (bit), IdArea |
| MovimientoDetalleLegado | Inv_MovimientoDetalle | PK (IdMovInventario, IdArticulo), Cantidad, Precio, Costo (decimal 18,9) |
| ExistenciaLegado | Inv_Existencias | PK (IdEntidad, IdArticulo), Cantidad (decimal 18,5); `HasTrigger("ActualizarFechaU")` |
| EnsambleLegado | Pro_Ensamble | IdEnsamble (identity), IdIngreso, IdEgreso |
| BitacoraNegativaLegado | Inv_BitacoraExistenciasNegativas | Id (identity), IdMovInventario, IdArticulo, IdEntidad, Cantidad, FechaOperacion |

No se registran pedidos: la tabla de pedidos no forma parte del microservicio.

## Cifras de referencia (1052, Esperanza → GTH)

| Movimiento | Tipo | IdBodega | IdEntidad | Líneas | TotalCosto | TotalPrecio |
|---|---|---|---|---|---|---|
| Egreso | 23 | 59 | 59 | 14 | 90.27025 | 20.53600 |
| Ingreso | 22 | 59 | 59 | 10 | 90.27024 | 400.00000 |
| Recepción | 50 | 70373 | 59 | 10 | 90.27024 | 400.00000 |
| Entrega | 51 | 59 | 70373 | 10 | 90.27024 | 400.00000 |

Sandía de Los altos (1053): una línea del egreso, 0.03314 × 18.94743 = 0.62792.

En las pruebas la Limonada cardamomo tiene precio sintético 3.00000 (catálogo de la 001), por lo que el precio total del ingreso, la recepción y la entrega es 418.00000; las cifras de la tabla son las del documento.
