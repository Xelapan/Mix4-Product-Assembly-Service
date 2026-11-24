# Data Model: Cálculo de materias primas y costos

Tipos de dominio en `Domain/` (sin persistencia en esta feature). Todos inmutables. Toda cifra
decimal pasa por `Redondeo.A5` (research R4). Las formas en C# son referencia.

## Comun

| Tipo | Forma | Reglas |
|---|---|---|
| `Redondeo` | `static decimal A5(decimal)` | Único punto de redondeo: 5 decimales, `MidpointRounding.AwayFromZero`. |
| `Cantidad` | `readonly record struct (decimal Valor)` | Se construye redondeada. `+`, `-` devuelven valores redondeados. |
| `Monto` | `readonly record struct (decimal Valor)` | Igual que `Cantidad`; para costos, precios, montos y totales. `Monto.De(Cantidad, Monto costo)` = A5(c × costo). |
| `ReglaNegocioException` | excepción | Movida desde `Common/Exceptions`. |

## Entrada

| Tipo | Campos | Reglas |
|---|---|---|
| `ItemSolicitado` | `IdArticulo:int`, `Cantidad:Cantidad` | Cantidad > 0; si no, `ReglaNegocioException`. Puede repetirse; se suma por artículo (FR-001). |
| `Insumo` | `IdArticulo:int`, `Nombre:string`, `Cantidad:Cantidad`, `Costo:Monto`, `Precio:Monto`, `Gasto:bool`, `ControlExistencias:bool?` | Cantidad ya escalada por `Pro_ObtenerFormulacion` (`CantidadMP`) y redondeada al construir. `Nombre` = `ItemMp` (trae « (Gasto)»); si viene NULL, «Artículo {IdArticulo}». `ControlExistencias` NULL = artículo sin tipo (FR-016). `Precio` de `Gen_Articulo` (el SP no lo devuelve). |
| `FormulacionArticulo` | `FormulasAutorizadas:int`, `Insumos:IReadOnlyList<Insumo>` | `FormulasAutorizadas` con los filtros del SP. Si es > 1, `Insumos` vacío (research R12). |
| `ArticuloCatalogo` | `IdArticulo`, `Nombre`, `Costo:Monto`, `Precio:Monto` | De `Gen_Articulo`; se pide para todos los ítems. |
| `EntradaCalculo` | `Items:IReadOnlyList<ItemSolicitado>` (agrupados), `Formulaciones:IReadOnlyDictionary<int, FormulacionArticulo>`, `Catalogo:IReadOnlyDictionary<int, ArticuloCatalogo>`, `Existencias:IReadOnlyDictionary<int, Cantidad>` | Existencia ausente = 0. Artículo ausente del catálogo → `ReglaNegocioException`. |

## Resultado

| Tipo | Campos | Reglas |
|---|---|---|
| `EstadoItem` | enum `ConFormula`, `SinFormula`, `ErrorConfiguracion` | — |
| `LineaInsumo` | `IdArticulo`, `Nombre`, `Gasto`, `Cantidad`, `Costo`, `Monto` | Monto = A5(cantidad × costo). Solo insumos con control de existencias y cantidad ≠ 0. |
| `ItemEnsamblado` | `IdArticulo`, `Nombre`, `Cantidad`, `Estado:EstadoItem`, `FormulasAutorizadas:int`, `CostoUnitario:Monto`, `Precio:Monto`, `SumaInsumos:Monto`, `Monto:Monto`, `Insumos` | **Precio siempre de catálogo** (FR-014). `ConFormula`: SumaInsumos = A5(Σ montos), CostoUnitario = A5(SumaInsumos ÷ Cantidad). `SinFormula` (FR-005: ningún insumo tras filtros): CostoUnitario de catálogo, Insumos vacío, SumaInsumos 0. `ErrorConfiguracion` (FR-015: FormulasAutorizadas > 1): Insumos vacío, CostoUnitario 0.00000, SumaInsumos 0. Monto = A5(Cantidad × CostoUnitario). |
| `ClaveMateriaPrima` | `IdArticulo`, `Gasto` | Clave de consolidación. |
| `LineaMateriaPrima` | `Clave`, `Nombre`, `Cantidad`, `Costo`, `Precio`, `Monto`, `ConFaltante:bool` | Solo de ítems `ConFormula`. Cantidad = A5(Σ cantidades); Costo/Precio de la primera línea; Monto = A5(Cantidad × Costo). |
| `Faltante` | `IdArticulo`, `Nombre`, `Requerido:Cantidad`, `Existencia:Cantidad`, `Falta:Cantidad` | Por artículo (normal + gasto). Falta = A5(Requerido − Existencia) > 0. Existencia puede ser negativa. |
| `Cuadre` | `TotalMateriasPrimas`, `TotalFormulado`, `Diferencia`, `Tolerancia:Monto`, `NumeroItemsFormulados:int`, `Cuadra:bool` | Solo ítems `ConFormula`. Diferencia = A5(\|MP − Formulado\|); Tolerancia = 0.00001 × N; Cuadra = Diferencia ≤ Tolerancia. |
| `ResultadoCalculo` | `IdBodega`, `Items`, `MateriasPrimas`, `Faltantes`, `Cuadre`, `TotalItems:Monto`, `EsAplicable:bool`, `Motivos:IReadOnlyList<string>` | EsAplicable = sin faltantes, Cuadra y ningún ítem `ErrorConfiguracion`. Motivos: «faltan {Falta} {Nombre}», «el costo formulado no cuadra con las materias primas», «el artículo {Nombre} tiene {N} fórmulas autorizadas». |

## Estados del ítem

```text
FormulacionArticulo.FormulasAutorizadas > 1                          → ErrorConfiguracion (FR-015)
sino, algún insumo con Cantidad != 0 y ControlExistencias == null    → ErrorConfiguracion (FR-016)
sino, insumos tras filtros (FR-004) == 0                             → SinFormula
sino                                                                 → ConFormula
```

Motivo FR-016: «el artículo {Nombre} tiene el insumo {Insumo.Nombre} sin tipo de artículo» (uno por
insumo afectado).

## Orden y determinismo

- `Items`: orden de primera aparición en la entrada (ítems + adicionales).
- `MateriasPrimas`: monto descendente, luego IdArticulo, luego Gasto (orden de la vista «Acumulado»).
- `Motivos`: faltantes (orden de MP), luego errores de configuración (orden de ítems), luego cuadre.
- Mismo input → mismo resultado (FR-012).

## Relación con otras features

- 002 (`EnsambleCafeteria`) convierte renglones en `ItemSolicitado`.
- 003 (vista previa) pasa el renglón en captura como `adicionales`.
- Aplicación usa `ResultadoCalculo`: MP para el egreso 23; `Items` (cantidad, costo unitario, precio)
  para el ingreso 22 y la entrega/recepción 51/50.
