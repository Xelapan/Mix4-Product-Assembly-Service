# Research: Cálculo de materias primas y costos

Fuente de verdad: `docs/Ensamble_de_Combos_POS.md`. Cada decisión cita la sección que la respalda.

## R1 · Proyecto de dominio separado

- **Decision**: crear `Domain/Domain.csproj` (classlib `net10.0`, sin paquetes, `RootNamespace`
  `mix4_product_assembly_service.Domain`). El proyecto web excluye `Domain/**` y `tests/**` de su
  compilación (`<Compile Remove=…>`) y referencia el proyecto. `ReglaNegocioException` se mueve a
  `Domain/Comun`; `IFeatureModule` (contrato de endpoints ASP.NET) se mueve a `Common/Discovery`.
- **Rationale**: el principio III habla del *proyecto* de dominio; solo con un proyecto aparte se
  verifica por referencias. El SDK Web compila por glob todo subdirectorio, de ahí la exclusión.
- **Alternatives**: carpeta dentro del proyecto web con un test de arquitectura que revise `using`
  (más frágil); proyecto en `src/` (rompe la ruta `Domain/Ensamble` pedida).

## R2 · Calculadora pura + orquestador con puertos

- **Decision**: la entrada son ítems (`IdArticulo`, `Cantidad`) ya armados; la conversión de renglones
  es de la feature 002. `CalculadoraEnsamble.Calcular(EntradaCalculo)` es síncrona y pura: recibe ítems,
  insumos por ítem, catálogo y existencias ya leídos. `ServicioCalculoEnsamble.CalcularAsync(idBodega,
  items, adicionales?)` llama a los puertos y luego a la calculadora.
- **Rationale**: el principio II exige un servicio de dominio puro «sin E/S»; los puertos son E/S.
  Separarlos permite probar las reglas con datos fijos y el orquestador con NSubstitute.
- **Alternatives**: una sola clase con puertos inyectados (deja de ser pura); que el handler arme la
  entrada (repetiría la orquestación en 002, 003 y aplicación).

## R3 · Ítems adicionales para la vista previa (003)

- **Decision**: `CalcularAsync` acepta `adicionales` (lista de `ItemSolicitado`); se concatenan con
  `items` y se agrupan por artículo antes de calcular, igual que `Calcular(..., extra)` del documento.
- **Rationale**: la vista previa reutiliza el mismo cálculo sin conocer renglones ni persistencia.

## R4 · Regla de 5 decimales

- **Decision**: `Redondeo.A5(decimal) => Math.Round(x, 5, MidpointRounding.AwayFromZero)` es el único
  punto de redondeo. `Cantidad` y `Monto` son `readonly record struct` que redondean al construirse.
  Pasos (sección «Regla de 5 decimales»):
  1. cantidad del ítem = A5(Σ cantidades del artículo);
  2. cantidad de insumo = A5(CantidadMP del SP) → 0.004976 → 0.00498;
  3. monto insumo = A5(cantidad × costo);
  4. costo unitario = A5(A5(Σ montos) ÷ cantidad del ítem);
  5. monto ítem = A5(cantidad × costo unitario);
  6. MP consolidada: cantidad = A5(Σ cantidades redondeadas); monto = A5(cantidad × costo).
- **Rationale**: es lo que hace `ROUND(x,5)` en SQL y el `R5` del código de referencia. El
  `Math.Round` por defecto de .NET es *ToEven* y daría otros resultados.
- **Corrección incluida**: `Domain/Model/Movimiento.cs` pasa a usar `Redondeo.A5`.

## R5 · Qué es «sin fórmula»

- **Decision**: un ítem es *sin fórmula* cuando, tras filtrar insumos sin control de existencias y
  cantidades 0.00000, no le queda ningún insumo (incluye «no devuelve filas»). Entra a costo y precio de
  catálogo redondeados.
- **Rationale**: `Calcular` del documento usa `if (insumos.Count == 0)` después de los filtros
  (spec FR-005).
- **Precio y costo (FR-014)**: el precio de todo ítem es el de catálogo (`Gen_Articulo.Precio`, como
  `PrecioCatalogo(i)` del documento al insertar el ingreso); el costo es el formulado o, sin fórmula,
  el de catálogo. Por eso `ICatalogoArticulos` se consulta para **todos** los ítems.

## R6 · Consolidación, existencias y faltantes

- **Decision**: clave de consolidación (IdArticulo, Gasto); costo y precio de la primera línea. Las
  existencias se agrupan por IdArticulo: requerido = Σ cantidades de sus líneas (normal + gasto);
  existencia ausente = 0; faltante = A5(requerido − existencia) cuando requerido > existencia. Un
  `Faltante` por artículo; las líneas afectadas se marcan.
- **Rationale**: sección «Vista previa» (sandía y sandía (Gasto)) y `Calcular` del documento
  (`GroupBy(IdArticulo)`, `GetValueOrDefault`).

## R7 · Cuadre

- **Decision**: total MP = Σ montos de MP consolidadas; total formulado = Σ monto ítem de los ítems con
  fórmula; diferencia = |total MP − total formulado|; tolerancia = 0.00001 × nº ítems con fórmula;
  si diferencia > tolerancia → motivo «error de cálculo», no aplicable.
- **Valores esperados**: 1052 → 90.27025 vs 90.27024, dif 0.00001 ≤ 0.00006. 1053 →
  87.20401 vs 87.20404 (Σ de cantidad × costo unitario: Cordon Bleu 23.51710, Macedonia 2.88202,
  Jamón de pavo 1.20534, Frijol volteado 1.71963, Café Termo 8.40615, Frijol parado 6.18174 y el resto
  igual a su Σ montos), dif 0.00003 ≤ 0.00013.
- **Rationale**: sección «Regla de cuadre» y `Aplicar` del documento.

## R8 · Datos de prueba (casos dorados)

- **Decision**: fixtures en `tests/Domain.Tests/Datos`:
  - **1052**: la salida de `Pro_ObtenerFormulacion` por ítem se reconstruye de las recetas de la
    sección 1 con los múltiplos onza→libra 0.06250 y onza→galón 0.01244. Verificado: Pollo × 6 suma
    55.17289; lechuga 0.30000 + 0.10000 + 0.01875 = 0.41875; aceite 0.01866 + 0.00498 = 0.02364;
    Pan Q0.50 12 + 12 = 24; aderezo 0.24000 + 0.08000 + 0.01643 = 0.33643. Costos y existencias de la
    tabla «Materias primas consolidadas». Tras filtrar quedan 26 líneas (las 33 del documento incluyen
    las de `01BATCH`/`agua`); el fixture agrega una línea sin control para probar el filtro.
  - **Parque Central**: mismos insumos; Pan Q0.50 = 0.00000 y existencias sintéticas suficientes para
    las otras 13.
  - **1053**: tabla «Por ítem» de la sección «Vista previa» (cantidades, costos, gasto) y existencias de
    la vista «Acumulado»; se agregan líneas en 0.00000 (ajo, Pan Q0.50 de Los altos) para probar el filtro.
- **Rationale**: el principio XIV exige los números exactos del documento.

## R9 · Adaptadores con EF Core y LINQ (constitución 3.0.0, principios VIII y IX)

- **Decision**: las tablas legadas que se leen se mapean en `EnsambleCafDbContext` como **modelos de
  solo lectura** (`Infrastructure/Legado/Modelos`, solo columnas usadas, `ExcludeFromMigrations`) y se
  consultan con **LINQ** + `AsNoTracking`. El redondeo lo hace el dominio al construir `Cantidad`/`Monto`
  (no hay `round()` en las consultas). Si hay transacción ambiente, EF la usa automáticamente.
  - `IFormulaciones` (`FormulacionesLegado`): conteo LINQ sobre `Formulaciones` (R12); si es 1, el SP
    (única excepción, ver abajo); precios de los insumos con LINQ sobre `Articulos`.
  - `ICatalogoArticulos` (`CatalogoArticulosLegado`): `db.Articulos.AsNoTracking().Where(a =>
    ids.Contains(a.IdArticulo))`.
  - `IExistencias` (`ExistenciasLegado`): `db.Existencias.AsNoTracking().Where(e => e.IdEntidad ==
    idBodega && ids.Contains(e.IdArticulo))`.
- **Modelos de lectura y llaves** (llaves primarias verificadas en `MIXJulio`, 2026-10-26):

  | Modelo | Tabla | Llave | Columnas mapeadas |
  |---|---|---|---|
  | `ArticuloLegado` | `Gen_Articulo` | `IdArticulo` | `Nombre varchar null`, `Costo decimal(18,5)`, `Precio decimal(18,5)`, `Debaja datetime null` |
  | `FormulacionLegado` | `Pro_Formulacion` | `IdFormulacion` | `IdArticulo int`, `IdEstado int null`, `Debaja datetime null`; navegación `Articulo` → `ArticuloLegado` |
  | `ExistenciaLegado` | `Inv_Existencias` | (`IdEntidad`, `IdArticulo`) | `Cantidad decimal(18,5)` |
  | `LineaFormulacionLegado` | resultado de `Pro_ObtenerFormulacion` | sin llave (`HasNoKey().ToView(null)`) | `IdItemMP`, `ItemMp`, `CantidadMP`, `Costo`, `Gasto`, `ControlExistencias` |

- **Única excepción con SQL en string**: `Pro_ObtenerFormulacion` (EF no puede consultar un SP con
  LINQ): `db.LineasFormulacion.FromSql($"exec Pro_ObtenerFormulacion @IdArticulo = {id}, @Cantidad =
  {cantidad}").AsNoTracking().ToListAsync(ct)`, sin componer más operadores. Interpolado →
  parametrizado. Justificación: principio IX (SPs) y para no reimplementar rendimiento y unidades.
- **Columnas reales de `Pro_ObtenerFormulacion`** (verificado 2026-10-26 con `sp_helptext` y una
  ejecución de lectura en `MIXJulio`, `@TipoBusqueda = 1` por defecto):
  - Parámetros: `@IdArticulo int`, `@Cantidad decimal(18,5)`, `@IdEntidadSolicita int = null`,
    `@TipoBusqueda int = 1`, `@IdFormulacionFamilia`, `@IdOrden`, `@Gasto int = null`,
    `@ControlExistencias int = null`.
  - Resultado: `IdPadre int`, `Padre`, `CantidadSolicitada`, `IdItemMP int`, `ItemMp varchar` (el
    nombre ya trae el sufijo « (Gasto)» cuando aplica), `CantidadMP decimal` (sin redondear, p. ej.
    0.004976; `isnull(…, 0)` → 0 cuando falta el múltiplo de unidad), `UnidadMedidaDefault`,
    `CantidadFormula`, `UnidadMedidaFormula`, `EsPr bit`, `IdTurnoElabora`, `CodigoTurnoElabora`,
    `Costo decimal` (= `Gen_Articulo.Costo`, decimal(18,5)), `IdCategoria`, `IdTipoArticulo`,
    `TipoArticulo`, `Gasto bit`, `ControlExistencias bit` (de `Gen_TipoArticulo`).
  - Ya filtra `IdEstado = 4` (autorizada) y `Debaja is null`; escala por `Rendimiento` y convierte con
    `Gen_Multiplos`.
- **Decision (precio del insumo)**: el SP **no devuelve Precio**. `FormulacionesLegado` lo completa con
  LINQ sobre `Articulos` filtrando por los `IdItemMP`.
- **Decision (`@IdEntidadSolicita`)**: no se envía (null), igual que los ejemplos del documento
  (`exec Pro_ObtenerFormulacion @IdArticulo = 15709, @Cantidad = 6.00000`). Con un valor, el SP excluye
  los insumos que esa entidad tiene en `Pro_Estandar` tipo 16, lo que cambiaría el consumo; si el
  negocio lo requiere, se decide en una enmienda de la spec.
- **Decision (`@Gasto`, `@ControlExistencias`)**: no se envían; el dominio filtra `ControlExistencias`
  para que la regla sea visible y testeable.
- **Filtro por lista de artículos**: `ids.Contains(...)` en EF Core 10 se traduce con `OPENJSON`, que
  exige nivel de compatibilidad ≥ 130. `MIXJulio` está en **130** (verificado); se configura
  `UseCompatibilityLevel` desde `Legado:CompatibilityLevel` con valor 130.
- **Nota de datos**: los costos en `MIXJulio` difieren de los del documento (p. ej. aceite girasol
  44.46515 vs 44.46531, chuleta ahumada 35.26782 vs 26.78551). Los tests de dominio usan las cifras del
  documento; la validación manual solo coincide contra la BD de la que salió el documento (`mix`,
  26 oct 2026).
- **Alternatives**: Dapper / `SqlConnection` (prohibidos); `SqlQuery` con SQL en string para las
  tablas (descartado por la constitución 3.0.0 y por preferencia del equipo); reescribir el SP en LINQ
  (duplica lógica legada y puede divergir).

## R10 · DbContext

- **Decision**: `EnsambleCafDbContext` en `Infrastructure/Persistence` con los `DbSet` de solo lectura
  `Articulos`, `Formulaciones`, `Existencias` y `LineasFormulacion`, configurados con
  `IEntityTypeConfiguration` en `Infrastructure/Legado/Configuraciones` y `ExcludeFromMigrations`.
  002 agrega `Pro_EnsambleCaf*` y la migración inicial, que no debe contener tablas legadas.
  Cadena de conexión `ConnectionStrings:Mix`.
- **Rationale**: los adaptadores de legado deben compartir la transacción del DbContext (principio IX)
  cuando la aplicación los use.

## R12 · Fórmula múltiple (FR-015)

- **Hallazgo**: `Pro_ObtenerFormulacion` no devuelve `IdFormulacion` y no limita a una fórmula: con dos
  fórmulas autorizadas mezcla sus líneas, y el dominio no puede distinguirlas.
- **Decision**: `IFormulaciones.ObtenerAsync` devuelve `FormulacionArticulo(int FormulasAutorizadas,
  IReadOnlyList<Insumo> Insumos)`. El adaptador cuenta antes con LINQ y los mismos filtros del SP:
  `db.Formulaciones.AsNoTracking().CountAsync(f => f.IdArticulo == id && f.IdEstado == 4 &&
  f.Debaja == null && f.Articulo.Debaja == null, ct)`. Si el conteo es > 1 no ejecuta el SP y devuelve
  insumos vacíos. El dominio
  marca el ítem `ErrorConfiguracion` (spec FR-015: sin insumos, costo 0.00000, precio de catálogo,
  fuera de MP, cuadre y existencias) y agrega el motivo «el artículo {Nombre} tiene {N} fórmulas
  autorizadas».
- **Verificación (MIXJulio, 2026-10-26, solo lectura)**: 0 artículos con más de una fórmula autorizada;
  los 9 artículos con fórmula de los documentos 1052/1053 tienen exactamente 1. El caso se prueba con
  datos sintéticos (R14).
- **Alternatives**: deducir duplicados por líneas repetidas (no fiable); `TOP 1` por fecha (suma
  silenciosamente una fórmula elegida al azar, contrario a la spec).

## R13 · Test manual de forma contra MIXJulio

- **Decision**: `tests/Features.Tests/Legado/LegadoManualTests.cs` con
  `[Trait("Category", "Manual")]`, que construye `EnsambleCafDbContext` con la cadena de la variable de
  entorno `MIX_LEGADO_CONNECTION` (nunca en archivos) y ejecuta `FormulacionesLegado` para Chuleta
  (25523) × 2.00000. Verifica la **forma**, no montos: mapeo sin error de las columnas `IdItemMP`,
  `ItemMp`, `CantidadMP`, `Costo`, `Gasto` (bit), `ControlExistencias` (bit); presencia del aceite 635
  con `CantidadMP` cruda 0.004976 → `Insumo.Cantidad` 0.00498; `01BATCH` (1578) con
  `ControlExistencias = false`; `FormulasAutorizadas == 1`. Además verifica que los modelos de lectura
  (`Articulos`, `Formulaciones`, `Existencias`) consultan sin error contra el esquema real (p. ej.
  existencias de la bodega 59 para los Ids del 1052). CI: `dotnet test --filter "Category!=Manual"`.
- **Rationale**: es el único punto no cubierto por los tests de dominio (nombres y tipos reales del SP)
  y no requiere `SqlConnection` directo.
- **Paquetes**: xUnit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk y Shouldly. Testcontainers.MsSql
  se agrega cuando una feature lo use (002 con `Pro_EnsambleCaf*`).

## R14 · Datos sintéticos en tests

- **Decision**: permitidos solo como complemento cuando el documento no trae el caso (normal + gasto
  con faltante, cuadre fuera de tolerancia, fórmula múltiple, ítem con todas sus líneas omitidas,
  existencias de las 13 MP de Parque Central). Ids ≥ 80000 y comentario en el test:
  `// Complemento sintético: la regla también se prueba con cifras del documento en <test>.`
- **Rationale**: principio XIV.

## R11 · Paquetes de prueba

- **Decision**: `tests/Domain.Tests` con xUnit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk,
  Shouldly y NSubstitute en la versión estable vigente al crear el proyecto, fijada en el csproj. Solo
  referencia `Domain/Domain.csproj`.
- **Rationale**: el stack los aprueba sin fijar versión; licencias MIT/BSD/Apache.
