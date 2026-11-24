---

description: "Tareas de la feature 004 · Aplicar el documento de consumo"
---

# Tasks: Aplicar el documento de consumo

**Input**: `specs/004-aplicar-documento-consumo/` (plan.md, spec.md, research.md, data-model.md,
contracts/api.md, quickstart.md). Fuente de verdad: `docs/Ensamble_de_Combos_POS.md`.

**Tests**: TDD estricto (constitución XIV). Cada tarea de test se ejecuta y se confirma **en rojo** (falla
de aserción, de compilación por el tipo que falta o 404 porque la ruta aún no existe) antes de la tarea
que la pone en verde. Las tareas marcadas **[Regresión]** cubren comportamiento que ya existe cuando se
escriben (nacen en verde); no se exige rojo, solo que pasen y queden como protección. Las cifras salen
del documento; si una no cuadra, detenerse y preguntar.

**Precio de Limonada en las pruebas** (decisión del usuario): los dobles usan el catálogo de la 001 tal cual, con Limonada cardamomo a precio sintético 3.00000, así que el precio total del ingreso, la recepción y la entrega es 418.00000 (el documento, con Limonada a 0.00000, da 400.00000). Los costos (90.27024) y el egreso (90.27025 / 20.53600) no cambian.

**Reglas para quien implementa**:
- No modificar `CalculadoraEnsamble`, `ServicioCalculoEnsamble` ni `Resultados.cs` (feature 001). Si un
  test lo exige, detenerse y preguntar.
- Archivos de la 002 (Gemini) que sí se pueden tocar (aprobado): `EnsambleCafeteria.cs`,
  `EnsambleCafeteriaConfiguration.cs`, `GlobalExceptionHandler.cs`, `Domain/Model/Movimiento.cs`,
  `Domain/Model/DetalleMovimiento.cs`. Ningún otro.
- No se registran pedidos: la tabla de pedidos no forma parte del microservicio. La única SQL en string
  nueva es la lectura `WITH (UPDLOCK, HOLDLOCK)`.
- Sin paquetes nuevos. Rutas relativas a la raíz del repo (no hay carpeta `src/`).
- Usuarios de prueba (`mix3-minimo.sql`): usuario A = bodega 59 (Cafeteria Esperanza); usuario B =
  bodega 269 (Cafeteria Parque Central).

## Format: `[ID] [P?] [Story] Descripción (requisito)`

---

## Phase 1: Setup (infraestructura de pruebas y datos semilla)

- [X] T001 Enlazar en `tests/Features.Tests/Features.Tests.csproj` (con `<Compile Include="..\Domain.Tests\Datos\Fabrica.cs;..\Domain.Tests\Datos\Documento1052.cs;..\Domain.Tests\Datos\ParqueCentral.cs" Link="Datos\%(Filename)%(Extension)" />`) los datos del 1052 sin copiarlos; compilar `Features.Tests` (SC-001, R10)
- [X] T002 Crear `tests/Features.Tests/Infraestructura/BaseDatos004Fixture.cs`: reutiliza el arranque de `BaseDatosFixture` (composición o herencia, sin modificar ese archivo) y además ejecuta `tests/Features.Tests/Esquema/legado-004.sql` partido por `GO` con `SqlConnection` antes de `MigrateAsync`; colección xUnit `"Aplicar"` (R10)
- [X] T003 [P] Crear `tests/Features.Tests/Infraestructura/DoblesCalculo1052.cs`: `FormulacionesDoble1052 : IFormulaciones` (devuelve `Documento1052.Formulaciones[idArticulo]`, `FormulacionArticulo.SinFormula` para los 4 sin fórmula) y `CatalogoArticulosDoble1052 : ICatalogoArticulos` (`Documento1052.Catalogo`). Ambos aceptan en el constructor un diccionario opcional de reemplazos por artículo (fórmulas y catálogo) para los casos de T019 (R4, R10)
- [X] T004 Crear `tests/Features.Tests/Infraestructura/Siembra1052.cs` con métodos estáticos que usan `SqlConnection` y el dominio: `ExistenciasEsperanzaAsync(panQ050 = 50.00000m)` (columna «Antes» de §4 Existencias: pechuga 2.90000, tocino 4.00000, chuleta ahumada 1.65625, esencia limón 7.51625, lechuga 7.50000, Pan Q0.50 50.00000, tomate 4.29080, aderezo 5.73324, relleno 0.46875, cebolla 10.73467, aceite 3.00000, zanahoria 3.40788, arroz precocido 27.19937, salsa vino 11.96875; los 10 ítems en 0.00000; GTH sin filas), `ExistenciasParqueCentralAsync` (`ParqueCentral.Existencias`, Pan Q0.50 0.00000) y `Documento1052Async(idBodega, idUsuario, idDestino?, conRenglones = true)` que crea el documento con `EnsambleCafeteria.Crear(idBodega, idUsuario, fecha)` + `CambiarEncabezado(Motivo.De(43), "Almuerzo personal turno mañana", destino)` + renglones R1 Pollo ×4 (Porción ensalada, Limonada, Pan con ajo), R2 Pollo ×2 (Porción ensalada, Jugo Papaya, Pan sin mantequilla), R3 Chuleta ×2 (Arroz, Ensalada mixta, Limonada, Pan con ajo, Pan con mantequilla) usando una `ConfiguracionPlatillo` permisiva, y lo guarda con un `EnsambleCafDbContext` sobre el contenedor; devuelve `IdDocumento`. Esperanza (59) con `TokenPruebas.UsuarioAId`; Parque Central (269) con `TokenPruebas.UsuarioBId` (SC-001, SC-002)
- [X] T005 Crear `tests/Features.Tests/Infraestructura/ApiFactoryAplicar.cs : ApiFactory` que reemplaza solo `IFormulaciones` y `ICatalogoArticulos` por los dobles de T003 (con reemplazos opcionales); existencias y escrituras reales. Crear helper `Verificacion.cs` en la misma carpeta con `SumaVerificacionAsync(connectionString)` = `CHECKSUM_AGG(BINARY_CHECKSUM(*))` + `COUNT(*)` de `Inv_Movimiento`, `Inv_MovimientoDetalle`, `Inv_Existencias`, `Inv_BitacoraExistenciasNegativas`, `Pro_Ensamble` y `Pro_EnsambleCaf` (SC-003)

---

## Phase 2: Foundational (dominio y legado que bloquean todas las historias)

### Tests (rojo primero)

- [X] T006 [P] Test `tests/Domain.Tests/Ensamble/MovimientoTests.cs`: costo 0.00000 y precio 0.00000 aceptados; cantidad 0 y negativa → `ReglaNegocioException`; segundo renglón del mismo `IdArticulo` → `ReglaNegocioException`; `TotalCosto` = Σ A5(cantidad × costo) (p. ej. Pollo 6 × 9.19548 = 55.17288 + Chuleta 2 × 8.99391 = 17.98782 → 73.16070); `IdUsuario` es `Guid`; la observación es la recibida (nunca «Ensamble Ingreso: Movimiento No.»); `Sentido` Salida para egreso y entrega, Entrada para ingreso y recepción (FR-007, FR-008, FR-016, FR-017)
- [X] T007 [P] Test `tests/Domain.Tests/EnsambleCafeteria/AplicarTests.cs`: `VerificarAplicable()` rechaza aplicado («El documento ya fue aplicado.»), sin renglones y sin destino («Debe elegir la bodega destino para aplicar.»); `VerificarCalculo` con el cálculo de Parque Central (`CalculadoraEnsamble.Calcular` con `Documento1052.Entrada(ParqueCentral.Existencias)`) lanza `FaltanteExistenciasException` con un faltante Pan Q0.50 24.00000 / 0.00000 / 24.00000; con un cálculo no aplicable sin faltantes lanza `ReglaNegocioException` con los motivos; `Aplicar(calculo, new MovimientosAplicados(1,2,3,4,5), fecha)` deja `Estado = Aplicado`, `FechaAplicado = fecha` y los cinco números (FR-002, FR-006, FR-010, FR-011)
- [X] T008 [P] Test `tests/Domain.Tests/Ensamble/PlanAplicacionTests.cs` con el 1052 (`CalculadoraEnsamble.Calcular(59, Documento1052.Entrada(Documento1052.ExistenciasEsperanza))`), destino 70373, tipos 23/22/50/51, fecha y usuario fijos: egreso tipo 23, IdBodega 59, IdEntidad 59, 14 líneas, 90.27025 / 20.53600; ingreso tipo 22, 59/59, 10 líneas, 90.27024 / 418.00000, Pollo costo 9.19548 precio 39.00000, sin fórmula costo 0.00000; recepción tipo 50, IdBodega 70373, IdEntidad 59; entrega tipo 51, IdBodega 59, IdEntidad 70373; ambas con las líneas del ingreso; observación «Documento {n} · Consumo Personal - Almuerzo personal turno mañana» y «Documento {n}» sin motivo ni texto. Con el 1053 (`Documento1053.Entrada()`): la sandía normal + gasto es una sola línea del egreso 0.03314 / costo 18.94743 / monto 0.62792 (FR-003, FR-004, FR-006, FR-007, FR-008)

### Implementación

- [X] T009 Ajustar `Domain/Model/Movimiento.cs` y `Domain/Model/DetalleMovimiento.cs` hasta poner T006 en verde: `Guid IdUsuario`; `enum SentidoMovimiento { Entrada, Salida }`; fábricas `EnsambleEgreso(fecha, idBodega, observacion, idUsuario, idTipoMov)`, `EnsambleIngreso(...)`, `RecepcionProducto(fecha, idDestino, idOrigen, observacion, idUsuario, idTipoMov)`, `EntregaProducto(fecha, idOrigen, idDestino, observacion, idUsuario, idTipoMov)`; `IncluirRenglon(int idArticulo, Cantidad cantidad, Monto precio, Monto costo)` (cantidad > 0, precio y costo ≥ 0, un artículo por renglón); `TotalCosto`/`TotalPrecio` como `Monto`; `Reclasificado` bool. Sin `Math.Round` (FR-007, FR-008, FR-016, FR-017)
- [X] T010 [P] Crear `Domain/Comun/FaltanteExistenciasException.cs` (`Exception`, `IReadOnlyList<Faltante> Faltantes`, mensaje «faltan {Falta} {Nombre}» unido por «, » con 5 decimales) y `Domain/Ensamble/Aplicacion/MovimientosAplicados.cs` (`record MovimientosAplicados(int IdEgreso, int IdIngreso, int IdEnsamble, int IdRecepcion, int IdEntrega)`) (FR-002, FR-015)
- [X] T011 En `Domain/Ensamble/Documento/EnsambleCafeteria.cs` agregar `VerificarAplicable()`, `VerificarCalculo(ResultadoCalculo)` y `Aplicar(ResultadoCalculo, MovimientosAplicados, DateTime)`; eliminar `MarcarAplicado()` (sustituir sus usos si los hay) hasta T007 en verde; los tests de la 002 siguen en verde (FR-002, FR-010, FR-011)
- [X] T012 Crear `Domain/Ensamble/Aplicacion/PlanAplicacion.cs` (estático, puro) con `Armar(EnsambleCafeteria documento, ResultadoCalculo calculo, TipoOperacion tipos, Guid idUsuario, DateTime fecha)` → `record MovimientosPlaneados(Movimiento Egreso, Movimiento Ingreso, Movimiento Recepcion, Movimiento Entrega)`: egreso con `calculo.MateriasPrimas` agrupadas por `Clave.IdArticulo` (cantidad sumada, mismo costo y precio); ingreso, recepción y entrega con `calculo.Items` (`CostoUnitario`, `Precio`); observación desde `documento.IdDocumento` y `documento.ObservacionFinal`. Hasta T008 en verde (FR-003, FR-004, FR-006, FR-007, FR-008)
- [X] T013 Crear `Domain/Puertos/IMovimientosInventario.cs` con `Task ValidarDestinoAsync(int idDestino, int idCafeteria, CancellationToken ct)`, `Task<int> RegistrarAsync(Movimiento movimiento, CancellationToken ct)`, `Task<int> RegistrarEnsambleAsync(int idIngreso, int idEgreso, CancellationToken ct)` (FR-003–FR-006, FR-013)
- [X] T014 Crear modelos de escritura en `Infrastructure/Legado/Modelos/` (`MovimientoLegado`, `MovimientoDetalleLegado`, `EnsambleLegado`, `BitacoraNegativaLegado`) y sus configuraciones en `Infrastructure/Legado/Configuraciones/` según data-model.md: `ExcludeFromMigrations`; `Inv_Movimiento`: `IdMovInventario` identity, `Fecha` `date`, `Observaciones` `text` no Unicode, `IdUsuario` `uniqueidentifier`, `Reclasificado` `bit`, decimales `(18,5)`; `Inv_MovimientoDetalle`: PK (IdMovInventario, IdArticulo), decimales `(18,9)`; `Pro_Ensamble`: `IdEnsamble` identity; bitácora: `Id` identity, `FechaOperacion` `datetime2(3)`. `ExistenciaLegado` mapea **solo** `IdEntidad`, `IdArticulo` y `Cantidad` (la lectura con bloqueo de T021 devuelve exactamente esas tres columnas y `FromSql` exige todas las mapeadas); si hoy mapea más, quitar las demás sin romper la 001. En `ExistenciaConfiguration` agregar `HasTrigger("ActualizarFechaU")`. Registrar DbSets en `Infrastructure/Persistence/EnsambleCafDbContext.cs` (constitución VIII 3.3.0)
- [X] T015 Generar la migración `EnsambleCaf_AplicarDocumento` en `Infrastructure/Persistence/Migraciones/` con `dotnet ef migrations add`; verificar que `Up` y `Down` quedan **vacíos** (si aparece un `CreateTable`/`AlterTable` de una tabla legada, corregir T014); ejecutar todos los tests existentes (001/002/003) y confirmar verde (constitución VIII)
- [X] T016 En `Common/Exceptions/GlobalExceptionHandler.cs` mapear `FaltanteExistenciasException` → 422, `Title` «Regla de negocio no cumplida», `Detail` = mensaje, `Extensions["faltantes"]` = lista `{ idArticulo, nombre, requerido, existencia, falta }` (FR-015, contracts/api.md)

**Checkpoint**: dominio en verde; esquema listo; ninguna historia aún expuesta.

---

## Phase 3: User Story 1 - Aplicar con existencias suficientes (P1) 🎯 MVP

**Goal**: egreso 23 + ingreso 22 + `Pro_Ensamble`, existencias de la cafetería, documento aplicado y
rechazo de lo que no se puede aplicar.

**Independent Test**: aplicar el 1052 (Esperanza → GTH) y verificar egreso, ingreso, ensamble, totales,
existencias de Esperanza y estado del documento.

### Tests (rojo: la ruta aún no existe)

- [X] T017 [US1] Test de integración `tests/Features.Tests/EnsambleCafeteria/AplicarDocumentoTests.cs` (colección `"Aplicar"`, `ApiFactoryAplicar`): siembra T004 en Esperanza con destino 70373 y usuario A, `POST /api/ensambles/documentos/{id}/aplicar` con token del usuario A → 200; en BD: un movimiento tipo 23 (IdBodega 59, IdEntidad 59, 14 líneas, TotalCosto 90.27025, TotalPrecio 20.53600, Estado 1, `IdUsuario` = `TokenPruebas.UsuarioAId`, `Fecha` = fecha de hoy en Guatemala, Observaciones «Documento {id} · Consumo Personal - Almuerzo personal turno mañana»); un tipo 22 (10 líneas, 90.27024, 418.00000; Pollo 6.00000 / 39.00000 / 9.19548; 4 sin fórmula con costo 0.00000); `Pro_Ensamble` con IdIngreso/IdEgreso; existencias de las 14 materias primas de Esperanza = columna «Después» de §4 (Pan Q0.50 26.00000, pechuga 1.68140, …); documento con Estado 1, `FechaAplicado`, `IdEgreso`, `IdIngreso`, `IdEnsamble`; respuesta según contracts/api.md. **En US1 esta prueba solo revisa egreso, ingreso y ensamble**: no revisa recepción, entrega, `IdRecepcion`, `IdEntrega` ni existencias de ítems, que se agregan en T025. Confirmar rojo (404 de ruta) (US1 1–5, FR-003–FR-005, FR-007, FR-008, FR-010, FR-012, FR-015, FR-017, SC-001, SC-002)
- [X] T018 [P] [US1] Test en `AplicarDocumentoTests.cs`: 1052 sembrado en Parque Central (269) con destino GTH y usuario B, aplicado con **token del usuario B** → 422, `detail` «faltan 24.00000 Pan Q0.50», `faltantes` = `[{ idArticulo 6374, requerido 24.00000, existencia 0.00000, falta 24.00000 }]`, suma de verificación igual y documento en borrador. Confirmar rojo (US3 1, FR-002, FR-015, SC-003)
- [X] T019 [P] [US1] Test en `AplicarDocumentoTests.cs` con `ApiFactoryAplicar` y reemplazos de los dobles, cada caso → 422 y suma de verificación igual: (a) **error de configuración**: Pollo con `FormulacionArticulo` de `FormulasAutorizadas = 2` → `detail` con el motivo de la 001; (b) **descuadre**: un ítem con fórmula doble sintética de 6 unidades cuyo único insumo da monto 0.00003 (costo unitario A5(0.000005) = 0.00001; ingreso 0.00006 contra egreso 0.00003; diferencia 0.00003 > tolerancia 0.00001) → motivo «el costo formulado no cuadra con las materias primas» (verificar el caso contra `tests/Domain.Tests/Ensamble/CuadreTests.cs`; si no reproduce el descuadre, detenerse y preguntar); (c) documento **sin renglones** → 422. Confirmar rojo (US3 2–3, FR-002, FR-012, SC-003)
- [X] T020 [P] [US1] Test en `AplicarDocumentoTests.cs`: dos documentos distintos de Esperanza con la misma composición del 1052 y Pan Q0.50 sembrado en 30.00000, aplicados en paralelo → uno 200 y otro 422 con faltante Pan Q0.50 requerido 24.00000, existencia 6.00000, falta 18.00000; Pan Q0.50 final 6.00000 y un solo juego de movimientos. Confirmar rojo (US4 3, FR-001, FR-011)

### Implementación

- [X] T021 [US1] Crear `Infrastructure/Legado/ExistenciasConBloqueo.cs : IExistencias`: `db.Existencias.FromSql($"SELECT IdEntidad, IdArticulo, Cantidad FROM Inv_Existencias WITH (UPDLOCK, HOLDLOCK)").Where(e => e.IdEntidad == idBodega && ids.Contains(e.IdArticulo)).OrderBy(e => e.IdArticulo).AsNoTracking()`; comentario que justifica la SQL (constitución IX, XIII; FR-001)
- [X] T022 [US1] Crear `Infrastructure/Legado/MovimientosInventarioLegado.cs : IMovimientosInventario` con `RegistrarAsync` (inserta `MovimientoLegado` con `Estado` 1, `NoFactura`/`Serie` '', `Iva`/`Isr` 0, `Reclasificado` false, `IdArea` 0 y totales del `Movimiento`; `SaveChangesAsync` para el identity; inserta el detalle; bloquea las existencias de `IdBodega` con la misma consulta de T021 y por línea calcula `nuevo = saldo + delta` con `Cantidad` (delta negativo si `Sentido` es Salida): `ExecuteUpdateAsync` si la fila existe, `Add` de `ExistenciaLegado` si no; devuelve `IdMovInventario`) y `RegistrarEnsambleAsync` (inserta `EnsambleLegado`). Registrar en `Infrastructure/Legado/LegadoServiceCollectionExtensions.cs`: `IMovimientosInventario`, `ExistenciasConBloqueo` y `AddKeyedScoped<ServicioCalculoEnsamble>("aplicar", …)` con `IFormulaciones`, `ICatalogoArticulos` y `ExistenciasConBloqueo` (FR-001, FR-003, FR-004, FR-005, R2–R4, R8)
- [X] T023 [P] [US1] Crear `Features/EnsambleCafeteria/AplicarDocumento/AplicarDocumentoCommand.cs` (`record AplicarDocumentoCommand(int IdDocumento) : ICommand<AplicarDocumentoDto>`), `AplicarDocumentoValidator.cs` (`IdDocumento > 0`), `AplicarDocumentoDto.cs` (DTO de contracts/api.md con mapeo manual `Desde(...)`) y `AplicarDocumentoEndpoint.cs` (`IFeatureModule`, `MapPost("/documentos/{id:int}/aplicar")`, sin cuerpo) (FR-015)
- [X] T024 [US1] Crear `Features/EnsambleCafeteria/AplicarDocumento/AplicarDocumentoHandler.cs`: `CargarDocumentoAsync` → `VerificarAplicable()` → `[FromKeyedServices("aplicar")] ServicioCalculoEnsamble.CalcularAsync(documento.IdBodega, documento.ItemsAEnsamblar())` → `VerificarCalculo` → `fecha = reloj.Ahora()`, `idUsuario = Guid.Parse(usuarioActual.IdUsuarioMix3)` (si no es Guid: `AccesoDenegadoException` → 403) → `PlanAplicacion.Armar(..., IOptions<TipoOperacion>.Value, ...)` → `RegistrarAsync(Egreso)`, `RegistrarAsync(Ingreso)`, `RegistrarEnsambleAsync` → `documento.Aplicar(...)` → `SaveChangesAsync` → DTO. **Entre T024 y T029** el handler aún no registra recepción ni entrega: pasa `IdRecepcion = 0` e `IdEntrega = 0` a `MovimientosAplicados`, la respuesta no incluye esos movimientos y T017 no los revisa; T029 los reemplaza por los reales. Hasta T017–T020 en verde (FR-001–FR-005, FR-010, FR-012, FR-014)

**Checkpoint**: el 1052 aplica egreso, ingreso y ensamble con las cifras del documento; faltantes, error de configuración, descuadre y sin renglones se rechazan sin escribir.

---

## Phase 4: User Story 2 - Enviar los ítems al destino (P1)

**Goal**: recepción 50 en el destino y entrega 51 en la cafetería; destino obligatorio y validado; sin pedidos.

**Independent Test**: el 1052 → GTH crea los cuatro movimientos y mueve existencias en ambas bodegas.

### Tests (rojo primero)

- [X] T025 [US2] Ampliar `AplicarDocumentoTests.cs` (prueba de T017): un tipo 50 (IdBodega 70373, IdEntidad 59) y un tipo 51 (IdBodega 59, IdEntidad 70373), 10 líneas cada uno con 90.27024 / 418.00000 y las mismas cantidades, precios y costos del ingreso; los 10 ítems de Esperanza en 0.00000; en GTH filas nuevas Pollo 6.00000, Chuleta 2.00000, Limonada/Pan con ajo/Porción 6.00000, Arroz/Jugo/Pan sin y con mantequilla/Ensalada 2.00000; documento con `IdRecepcion` e `IdEntrega` distintos de 0. Confirmar rojo (US2 1–2, FR-006, FR-010, SC-001, SC-002)
- [X] T026 [P] [US2] Test en `AplicarDocumentoTests.cs`: con un destino tienda (`IdTipoEntidad` 4) el flujo es el mismo: recepción 50 y entrega 51 con las líneas del ingreso, y el documento guarda `IdRecepcion` e `IdEntrega`; agregar la entidad tienda en la siembra si `mix3-minimo.sql` no tiene una. Confirmar rojo (US2 3, FR-006)
- [X] T027 [P] [US2] Test en `AplicarDocumentoTests.cs`: destino de baja (`Debaja` con fecha), de tipo no permitido y igual a la cafetería (poner `IdDestino = 59` con SQL directo, porque el agregado no lo permite) → 422 con el motivo y suma de verificación igual. Confirmar rojo: sin la validación hoy aplica con 200 (Edge Cases, FR-013, SC-003)

### Implementación

- [X] T028 [US2] Implementar `ValidarDestinoAsync` en `MovimientosInventarioLegado.cs` con LINQ sobre `Entidades`: existe, `Debaja == null`, `IdTipoEntidad` en `Destinos:TiposEntidad` (mismo valor por defecto que `CambiarEncabezadoHandler`), distinto de la cafetería; si no, `ReglaNegocioException` con el motivo (FR-013)
- [X] T029 [US2] En `AplicarDocumentoHandler.cs` llamar `ValidarDestinoAsync` antes del cálculo y registrar `Recepcion` y `Entrega` después del ensamble; pasar sus ids reales a `MovimientosAplicados` e incluirlos en la respuesta. Hasta T025–T027 en verde (FR-006, FR-013)
- [X] T030 [US2] [Regresión] Test en `AplicarDocumentoTests.cs`: documento 1052 **sin destino** → 422 «Debe elegir la bodega destino para aplicar.», suma de verificación igual y documento en borrador. Nace en verde por `VerificarAplicable()` (T011) (US2 4, FR-006, SC-003)

---

## Phase 5: User Story 3 - Bitácora y totales (P1)

**Goal**: existencias negativas registradas en la bitácora; totales de los cuatro movimientos a 5 decimales.

**Independent Test**: un ítem con existencia previa negativa deja una fila en la bitácora.

- [X] T031 [US3] Test en `AplicarDocumentoTests.cs` (bitácora de negativos): sembrar Pollo en Esperanza con −1.00000 antes de aplicar → después del ingreso 5.00000 y de la entrega −1.00000; existe una fila en `Inv_BitacoraExistenciasNegativas` con el `IdMovInventario` de la entrega, Pollo, 59, −1.00000 y `FechaOperacion` de hoy. Confirmar rojo (Edge Cases, FR-009)
- [X] T032 [US3] En `MovimientosInventarioLegado.RegistrarAsync` agregar `BitacoraNegativaLegado` cuando `nuevo < 0` (`Cantidad = nuevo`, `FechaOperacion` = `IRelojGuatemala.Ahora()`) hasta T031 en verde (FR-009, R8)
- [X] T033 [US3] [Regresión] Test de totales en `AplicarDocumentoTests.cs`: para cada uno de los cuatro movimientos, `TotalCosto` = Σ ROUND(Cantidad × Costo, 5) y `TotalPrecio` = Σ ROUND(Cantidad × Precio, 5) de su detalle (consulta SQL directa) y coinciden con 90.27025/20.53600 y 90.27024/418.00000. Nace en verde por T009 y T012 (FR-008)

---

## Phase 6: User Story 4 - Aplicación única (P1)

**Goal**: ni repetida ni concurrente duplica movimientos.

**Independent Test**: 100 solicitudes en paralelo → 1 éxito y un solo juego de movimientos.

- [X] T034 [US4] Test en `AplicarDocumentoTests.cs`: 100 `POST` concurrentes del mismo documento (`Task.WhenAll`, clientes independientes) → exactamente un 200, el resto 422; un solo movimiento de cada tipo con la observación del documento, un `Pro_Ensamble` y existencias de Esperanza = columna «Después». Confirmar rojo: sin el token de concurrencia, las solicitudes que cargaron el documento antes del primer commit también aplican (US4 2, FR-011, SC-004)
- [X] T035 [US4] En `Infrastructure/Persistence/Configuraciones/EnsambleCafeteriaConfiguration.cs` marcar `Estado` con `IsConcurrencyToken()`; generar la migración `EnsambleCaf_EstadoConcurrencia` y verificar `Up`/`Down` vacíos; en `AplicarDocumentoHandler.cs` capturar `DbUpdateConcurrencyException` en `SaveChangesAsync` y lanzar `ReglaNegocioException("El documento ya fue aplicado.")`, sin reintentos automáticos. Hasta T034 en verde (FR-011, R3, R5)
- [X] T036 [US4] [Regresión] Test en `AplicarDocumentoTests.cs`: aplicar dos veces seguidas → la segunda 422 «El documento ya fue aplicado.» y la suma de verificación no cambia entre la primera y la segunda. Nace en verde por `VerificarAplicable()` (US4 1, FR-011)

---

## Phase 7: User Story 5 - Seguridad (P1)

- [X] T037 [US5] [Regresión] Test en `AplicarDocumentoTests.cs`: sin token → 401; documento de Esperanza (59) aplicado con token del usuario B o de `UsuarioSinBodegas` → 404 «El documento {id} no fue encontrado.»; en ambos la suma de verificación no cambia. Nace en verde por la autenticación y `CargarDocumentoAsync` (US5 1–2, FR-013, SC-003)

---

## Phase 8: Polish

- [X] T038 [P] Test de arquitectura o revisión con grep: ninguna tabla de pedidos mapeada ni escrita; la única SQL nueva en string es la de `ExistenciasConBloqueo`; ningún `Math.Round` fuera de `Redondeo`; `CalculadoraEnsamble`, `ServicioCalculoEnsamble` y `Resultados.cs` sin cambios (constitución IX, X)
- [X] T039 [P] Comentarios de documentación en los archivos nuevos según la skill `documentacion-comentarios`, con referencias a 04.03/04.04/04.06 y 03.07 del documento
- [X] T040 [P] Prueba manual de rendimiento `tests/Features.Tests/EnsambleCafeteria/AplicarDocumentoRendimientoTests.cs` con `[Trait("Category", "Manual")]`: contra el contenedor o una base de pruebas (nunca `MIXJulio`), aplicar un documento de 20 renglones y comprobar que la respuesta llega en menos de 3 s (`Stopwatch`), reportando el tiempo medido (SC-005)
- [X] T041 Ejecutar `dotnet build` sin advertencias nuevas y `dotnet test --filter "Category!=Manual"` completo; actualizar `quickstart.md` si algo cambió (gates de la constitución)

---

## Dependencies & Execution Order

- Setup (T001–T005) → Foundational (T006–T016) → US1 (T017–T024) → US2 (T025–T030) → US3 (T031–T033) →
  US4 (T034–T036) → US5 (T037) → Polish (T038–T041).
- Con el destino obligatorio, US2 completa el flujo de US1; US3–US5 dependen de ambos.
- Dentro de Foundational: T006 → T009; T007 → T010, T011; T008 → T012; T014 → T015.
- Las pruebas de cada historia se escriben y se confirman en rojo antes de su implementación; las
  [Regresión] (T030, T033, T036, T037) se escriben después y nacen en verde.

## Parallel Opportunities

- T003 con T002 y T004.
- T006, T007 y T008 (tests de dominio en archivos distintos); T010 en paralelo con T009.
- T018, T019 y T020 (mismo archivo: coordinar por regiones o en secuencia rápida); T023 en paralelo con T021–T022.
- T026 y T027.
- T038, T039 y T040.

## Implementation Strategy

1. MVP: Setup + Foundational + US1 + US2 (con destino obligatorio, el primer incremento útil es el 1052 →
   GTH con sus cuatro movimientos).
2. Luego bitácora y totales (US3), concurrencia (US4) y seguridad (US5).
3. Detenerse y preguntar si una cifra del documento no cuadra o si hay que modificar la 001.
