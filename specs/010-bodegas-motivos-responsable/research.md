# Research: 010 Bodegas, destinos, motivos y responsable

## R1 — Factor del tipo de movimiento (pendiente de verificar)

- **Hecho**: `MovimientoDomain` tiene un `Sentido` (Entrada/Salida) que hoy se fija en cada fábrica (23 y 51 salen; 22 y 50
  entran). El esquema mínimo de pruebas (`mix3-minimo.sql`) define `Inv_TipoMov` solo con `IdTipoMov`, `Nombre`, `Debaja`.
- **Pedido**: el movimiento del motivo respeta «su tipo de factor».
- **Decisión**: leer el factor de `Inv_TipoMov` y derivar el sentido (factor positivo = entrada, negativo = salida). Antes de
  codificar (primera tarea) se consulta `sys.columns` de `Inv_TipoMov` en MIXJulio, solo lectura, y se confirma el nombre de la
  columna y los valores de 1116, 16, 1129, 46 y 43. Si no hay columna de factor, se detiene y se pregunta.
- **Alternativa rechazada**: fijar el sentido en `Salida` para todos los motivos. No respeta el factor y fallaría si un motivo
  es de entrada.

## R2 — Configuración «vacía» frente a «ausente»

- **Hecho**: `GetSection(...).Get<int[]>()` devuelve `null` para `[]`, y hoy los handlers usan 20 tipos por defecto.
- **Decisión**: una clase `ConfiguracionEntidades` (en `Common/Configuration`, sin caché, lee `IConfiguration` en cada
  solicitud) con defectos explícitos: origen `[5, 3, 6, 7]`, destinos tipos `[]`, destinos entidades `[]`, motivos
  `[1116, 16, 1129, 46, 43]`. Los cuatro puntos que hoy duplican el defecto (`AutorizacionCafeteria`,
  `ObtenerBodegasDestinoHandler`, `CambiarEncabezadoHandler`, `MovimientosInventario`) pasan a usarla.
- **Compatibilidad**: se mantienen las claves `Origen:TiposEntidad` y `Destinos:TiposEntidad`; se agregan
  `Destinos:Entidades` y `Motivos:Ids`. En binding de lista de enteros por variable de entorno se usa `Destinos__Entidades__0`, etc.

## R3 — Filtro de formulación en el catálogo de opciones

- **Hecho**: `ObtenerPlatosFuertesHandler` ya exige `Pro_Formulacion` con `IdEstado == 4` y `Debaja == null`; las opciones
  vienen de `Pos_BusquedaOpcion` (SP), cada `OpcionFila` trae `IdArticulo`.
- **Decisión**: tras leer las opciones del SP, una sola consulta LINQ trae los `IdArticulo` con formulación autorizada y
  se descartan las demás. Los tipos de opción se mantienen aunque queden sin opciones (cambio mínimo).
- **Alternativa rechazada**: modificar el SP (prohibido por IX).

## R4 — Motivos configurables

- **Hecho**: `ObtenerMotivosHandler` tiene 43 y 46 fijos; `CambiarEncabezadoHandler` no valida el motivo.
- **Decisión**: el catálogo muestra los motivos de `Motivos:Ids` que existen y están de alta en `Inv_TipoMov`
  (orden de la lista). El encabezado rechaza un motivo fuera de esa lista (422). Aplicar exige motivo.
- **Pendiente**: los nombres de los motivos nuevos salen de `Inv_TipoMov`; si algún ID no existe, el catálogo no lo ofrece y
  la prueba de integración lo revela. No se crean ni modifican motivos en MIX3.

## R5 — Movimiento del motivo

- **Decisión**: nueva fábrica `MovimientoDomain.MovimientoMotivo(fecha, idDestino, observacion, idUsuario, idTipoMov, sentido)`
  con `IdBodega = IdEntidad = destino`. Se registra con `RegistrarAsync` después de la entrega, que ya va después de la
  recepción; el orden de escritura es: egreso, ingreso, ensamble, recepción, entrega, movimiento del motivo. Las líneas se copian
  de la recepción (mismos `IncluirRenglon`). Observación igual a la de la recepción.
- **Existencias**: se mueven con el mismo bloqueo `UPDLOCK, HOLDLOCK` y la misma bitácora de negativos; el destino recibe y
  luego consume, así que el neto normal es cero.
- **Persistencia**: `Pro_EnsambleCaf.IdMovimientoMotivo` (`int NULL`) guarda el id para el listado y la auditoría.

## R6 — Responsable

- **Decisión**: columna `IdResponsable int NULL` en `Pro_EnsambleCaf` (migración con `AddColumn`; ensambles viejos quedan
  en `NULL`). Consulta `POST /api/ensambles/catalogos/responsables` con cuerpo `{ "dpi": "..." }` (el DPI no va en la ruta para que no quede en los registros de peticiones; cuerpo ausente o `dpi` vacío = 400): recorta, compara con `Gen_Entidad.Codigo` (tipo 10, `Debaja == null`)
  y devuelve `{ idEntidad, dpi, nombre }`; 404 si no existe.
- **Aplicar**: cuerpo `{ "dpiResponsable": "..." }`. Validador de forma: obligatorio, sin espacios a los lados, máx. 50 caracteres
  (400). Si no existe como tipo 10 de alta: 422 sin escribir nada. Solo se guarda el `IdEntidad`.
- **Privacidad**: la consulta exige al menos una bodega de origen permitida (403 si no) y, si varias entidades tipo 10 de alta
  comparten el DPI, usa la de mayor `IdEntidad`. El listado y el detalle devuelven solo el nombre, nunca el DPI; ningún registro de la
  aplicación contiene el DPI. La regla de búsqueda vive en `Infrastructure/Persistence` (puerto `IResponsables`).

## R7 — Pruebas existentes afectadas

- Las fábricas de prueba fijan destinos `[4, 5]`; deben usar `Destinos:Entidades` o los tipos 4/5 explícitos.
- Los flujos que aplican sin motivo o sin cuerpo deben enviar motivo y DPI. El esquema de pruebas agrega `Inv_TipoMov` con factor,
  los motivos 1116, 16 y 1129 y una entidad tipo 10 con código de DPI.
