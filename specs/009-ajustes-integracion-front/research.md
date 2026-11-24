# Research: decisiones ya tomadas (009)

- **R1 · CORS**: política por defecto con `AllowAnyOrigin/Header/Method` en Development; fuera de Development solo
  `Cors:Origenes` (vacío por defecto). Sin credenciales: el token viaja en `Authorization`.
- **R2 · Tipos de entidad**: `Origen:TiposEntidad` (default `[5]`) y `Destinos:TiposEntidad` se leen de
  `IConfiguration` en cada solicitud, así que cambian editando `appsettings.json`. `Gen_BusquedaBodegas` recibe un solo
  tipo: una llamada por tipo y filtro LINQ final por tipo y `Debaja`.
- **R3 · Código**: `CodigoEntidad.Mostrar(codigo, nombre)` = `Trim().ToUpperInvariant()`; sin código, el nombre con el
  mismo formato; sin ninguno, `null`.
- **R4 · Búsqueda de platos**: `Contains` (LIKE) tras `Trim()`, orden `Nombre.Length` y luego `Nombre`, `Take` en SQL (5
  sin texto, 10 con texto); `buscar` ≤ 100 caracteres (validador).
- **R5 · Renglones de la vista previa**: costo = `A5(cantidad × (unitario del plato + Σ unitarios de opciones))` con los
  `CostoUnitario` de `porItem` del cálculo total; sin consultas extra. El renglón editado se reemplaza por el de captura
  (`idRenglon: null`). La suma de renglones difiere del total por redondeo dentro de la tolerancia de cuadre.
- **R6 · Resumen del listado**: una consulta `GroupBy(Estado)` con `SUM` sobre los mismos filtros, sin paginar.
- **R7 · Fórmulas por lote**: `IFormulaciones.ObtenerVariasAsync` hace un conteo agrupado y una lectura de precios; el SP
  sigue siendo una llamada por (artículo, cantidad). Medición: 47 → 21 comandos.
- **R8 · Unidades**: `UnidadesArticulo.NombresAsync` (feature 007) para `faltantes[].unidad`.
- **R9 · Observación**: `«Ensamble {n}»` / `«Ensamble {n} · {observación final}»` en `PlanAplicacion`.
