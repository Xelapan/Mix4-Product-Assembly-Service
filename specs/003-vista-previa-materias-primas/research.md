# Research: Vista previa de materias primas

Fuente de verdad: `docs/Ensamble_de_Combos_POS.md` §«Vista previa». Estado del código verificado por
exploración el 2026-10-27 (002 implementada por Gemini, 57/57 tareas; build sin errores).

## R1 · Reutilizar reglas de la 002 sin duplicarlas

- **Hallazgo**: la conversión renglón → ítems vive en `EnsambleCafeteria.ItemsAEnsamblar()` (instancia) y
  la validación en `EnsambleCafeteria.ValidarOpciones` (`private static`).
- **Decision (aprobada)**: extraer
  - `Renglon.ItemsDe(int idPlatillo, Cantidad cantidad, IEnumerable<OpcionElegida> opciones)` → `IReadOnlyList<ItemSolicitado>` (público, estático);
  - `ReglasRenglon.Validar(int idPlatillo, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config)` (público, estático; mismo cuerpo y mensajes).
  El agregado pasa a usarlos; sus tests existentes deben seguir en verde (no hay cambio de comportamiento).
- **Coordinación**: son archivos de Gemini; se le avisa del cambio.

## R2 · Validar el documento sin instanciar el agregado

- **Decision (aprobada)**: `IAutorizacionCafeteria.ValidarDocumentoAsync(int idDocumento, CancellationToken)`
  → `(int IdBodega, EstadoDocumento Estado)` por proyección `AsNoTracking` sobre `Documentos`. No existe o
  la bodega no está permitida → `NoEncontradoException` (404). La vista previa además rechaza
  `Estado == Aplicado` con `ReglaNegocioException` (422), como `ObtenerBorrador` del documento.

## R3 · Leer renglones guardados

- **Decision**: proyección `db.Documentos.AsNoTracking().Where(d => d.IdDocumento == id).SelectMany(d =>
  d.Renglones).Select(r => new { r.IdRenglon, r.IdPlatillo, r.Cantidad, Opciones = r.Opciones.ToList() })`.
  Si viene `IdRenglonEditado`, se excluye; si no existe en el documento → `ReglaNegocioException` (422).

## R4 · Dos cálculos con una sola lectura

- **Hallazgo**: el documento de referencia llama a `Calcular` dos veces (`antes` sin el renglón y `con`
  el renglón). `Pro_ObtenerFormulacion` escala por cantidad, así que un artículo presente en ambos
  conjuntos con cantidades distintas necesita dos lecturas.
- **Decision**: `ServicioCalculoEnsamble.CalcularVistaPreviaAsync(int idBodega,
  IEnumerable<ItemSolicitado> itemsDocumento, IEnumerable<ItemSolicitado> itemsRenglon, CancellationToken)`
  → `(ResultadoCalculo Documento, ResultadoCalculo Total)`:
  - agrupa ambos conjuntos; lee formulaciones con caché por `(IdArticulo, Cantidad)` (sin duplicar
    llamadas); catálogo y existencias **una vez** para la unión;
  - ejecuta `CalculadoraEnsamble.Calcular` dos veces;
  - conjuntos vacíos: un cálculo sin ítems devuelve un resultado vacío (sin lanzar), para permitir la vista
    previa del primer renglón y la de un documento sin renglón en captura.
- `ResultadoCalculo` agrega `IReadOnlyDictionary<int, Cantidad> Existencias` (la vista muestra la
  existencia de todas las líneas, no solo de las faltantes). Solo la calculadora construye el record.

## R5 · Construcción de las vistas (pura)

- **Acumulado** (por `ClaveMateriaPrima` del total): `EnDocumento` = cantidad en `Documento` (0 si no
  está); `EsteRenglon` = A5(Total − EnDocumento); `Total`; `Costo`; `Monto` (del total); `Existencia` =
  existencia del artículo para la línea normal y `null` para la línea de gasto (como la tabla del
  documento); `Estado` = `Faltante` si el artículo está en `Total.Faltantes`, con `Falta`. Orden: monto
  descendente, artículo, gasto.
- **Totales**: `MontoDocumento` = `Documento.TotalMateriasPrimas` (56.39063); `MontoTotal` =
  `Total.TotalMateriasPrimas` (87.20401); `MontoRenglon` = A5(total − documento) (30.81338).
- **Por ítem**: de `Total.Items`; `EsDelRenglon` = el artículo aparece en los ítems del renglón;
  `SoloIngreso` = `SinFormula`; `TieneFaltante` = algún insumo en faltante; `SumaPorItem` =
  Σ `SumaInsumos` (87.20402).
- `EsAplicable` y `Motivos` de `Total`.

## R6 · Mapeo y filtro

- **Decision (usuario)**: sin AutoMapper; `VistaPreviaDto.Desde(ResultadoVistaPrevia)` con constructores.
- **Filtro «Solo faltantes»**: en la pantalla; el servicio devuelve todas las filas con `Estado` y
  `TieneFaltante` (spec FR-006).

## R7 · Endpoint

- **Decision**: `POST /api/ensambles/documentos/{id}/vista-previa` (consulta con cuerpo: renglón en
  captura y renglón editado). Es `IQuery`: sin transacción ni escritura.

## R8 · Tests de integración

- **Decision (usuario)**: dobles de `IFormulaciones`, `ICatalogoArticulos`, `IExistencias` e
  `IConfiguracionOpciones` con los datos del 1053 (tabla «Por ítem» y vista «Acumulado» del documento;
  ids reales de `MIXJulio` donde se conocen: Tipico 6528, Los altos 17672, Cordon Bleu 6508, Jamon de
  pavo 20093, Frijol volteado 6537, Frijol parado 6538, Champurrada 17925, Cafe 6570, Chorizo 15405,
  Platano frito 16164, Huevos revueltos 6514, Macedonia 6541, Arroz 6540, Limonada 18182, Pan sin
  mantequilla 27738; materias primas sin id en el documento con ids ≥ 80000). Base real (fixture
  existente de la 002) solo para documento, renglones y seguridad.
- **Cero escrituras**: conteo y suma de verificación (`CHECKSUM_AGG(BINARY_CHECKSUM(*))`) de las 3 tablas
  `Pro_EnsambleCaf*` antes y después; iguales.
- **No se reproduce** `Pro_ObtenerFormulacion` en el contenedor: el cálculo y el SP ya están probados en la
  001 (dominio y manual contra `MIXJulio`).

## R9 · Preparación para la 004

- `tests/Features.Tests/Esquema/legado-004.sql`: DDL solo de estructura de `Inv_Movimiento`,
  `Inv_MovimientoDetalle`, `Inv_Existencias`, `Pro_Ensamble`, `Inv_BitacoraExistenciasNegativas` y
  `Pro_PedidoMovInventario`, extraído de `MIXJulio` (pedido del usuario). No lo usa la 003.
