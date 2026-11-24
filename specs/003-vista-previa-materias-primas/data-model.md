# Data Model: Vista previa de materias primas

Tipos de solo lectura; nada se persiste. Formas C# de referencia.

## Cambios en tipos existentes

| Tipo | Cambio | Regla |
|---|---|---|
| `Renglon` (002) | `public static IReadOnlyList<ItemSolicitado> ItemsDe(int idPlatillo, Cantidad cantidad, IEnumerable<OpcionElegida> opciones)` | Plato fuerte × cantidad y cada opción × cantidad. `EnsambleCafeteria.ItemsAEnsamblar` la usa. |
| `ReglasRenglon` (nuevo, 002) | `public static void Validar(int idPlatillo, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config)` | Mismo cuerpo y mensajes que el actual `ValidarOpciones` del agregado. |
| `ResultadoCalculo` (001) | + `IReadOnlyDictionary<int, Cantidad> Existencias` | Existencia por artículo usada en el cálculo (ausente = 0). |
| `ServicioCalculoEnsamble` (001) | + `Task<(ResultadoCalculo Documento, ResultadoCalculo Total)> CalcularVistaPreviaAsync(int idBodega, IEnumerable<ItemSolicitado> itemsDocumento, IEnumerable<ItemSolicitado> itemsRenglon, CancellationToken ct = default)` | Una lectura por (artículo, cantidad); catálogo y existencias una vez; conjuntos vacíos → resultado vacío. |
| `IAutorizacionCafeteria` (002) | + `Task<(int IdBodega, EstadoDocumento Estado)> ValidarDocumentoAsync(int idDocumento, CancellationToken ct = default)` | No existe o bodega no permitida → `NoEncontradoException`. Sin instanciar el agregado. |

## Vista previa (`Domain/Ensamble/VistaPrevia/`)

| Tipo | Campos | Reglas |
|---|---|---|
| `EstadoFila` | enum `Ok`, `Faltante` | — |
| `FilaAcumulado` | `IdArticulo`, `Nombre`, `Gasto`, `EnDocumento:Cantidad`, `EsteRenglon:Cantidad`, `Total:Cantidad`, `Costo:Monto`, `Monto:Monto`, `Existencia:Cantidad?`, `Estado`, `Falta:Cantidad?` | `EsteRenglon` = A5(Total − EnDocumento). `Existencia` null en la línea de gasto. `Falta` solo si `Faltante`. |
| `FilaInsumo` | `IdArticulo`, `Nombre`, `Gasto`, `Cantidad`, `Costo`, `Monto`, `ConFaltante:bool` | De `ItemEnsamblado.Insumos`. |
| `FilaItem` | `IdArticulo`, `Nombre`, `Cantidad`, `Estado:EstadoItem`, `SoloIngreso:bool`, `CostoUnitario`, `SumaInsumos`, `EsDelRenglon:bool`, `TieneFaltante:bool`, `Insumos:IReadOnlyList<FilaInsumo>` | `SoloIngreso` = `SinFormula`. |
| `ResultadoVistaPrevia` | `Acumulado`, `PorItem`, `MontoDocumento`, `MontoRenglon`, `MontoTotal`, `SumaPorItem`, `NumeroLineas:int`, `Faltantes:IReadOnlyList<Faltante>`, `EsAplicable:bool`, `Motivos` | Totales de R5 en research. |
| `ConstructorVistaPrevia` | `static ResultadoVistaPrevia Construir(ResultadoCalculo documento, ResultadoCalculo total, IReadOnlyCollection<int> idsArticulosRenglon)` | Puro, determinista. |

## Entrada del slice

| Tipo | Campos | Validación (forma) |
|---|---|---|
| `VistaPreviaQuery : IQuery<VistaPreviaDto>` | `IdDocumento:int`, `Renglon:RenglonEnCapturaDto?`, `IdRenglonEditado:int?` | `IdDocumento > 0`; `IdRenglonEditado > 0` si viene; si viene `IdRenglonEditado`, `Renglon` es obligatorio. |
| `RenglonEnCapturaDto` | `IdPlatillo:int`, `Cantidad:decimal`, `Opciones:IReadOnlyList<OpcionEntradaDto>` | `IdPlatillo > 0`; `Cantidad > 0`; `Opciones` no null; cada opción con `OpcionEntradaValidator` (002). |

Reglas de negocio (dominio): `ReglasRenglon.Validar` con la `ConfiguracionPlatillo` del platillo.

## Salida (DTO, mapeo manual)

`VistaPreviaDto { acumulado[], porItem[], montoDocumento, montoRenglon, montoTotal, sumaPorItem,
numeroLineas, faltantes[], esAplicable, motivos[] }` con los mismos campos de `VistaPrevia`; cantidades y
montos como `decimal` con 5 decimales; `estado` como texto (`"ok"`, `"faltante"`).
