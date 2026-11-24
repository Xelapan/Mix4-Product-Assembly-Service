# Tasks: Captura del documento de consumo en borrador

**Input**: `specs/002-captura-documento-consumo/` — plan.md, spec.md, research.md, data-model.md,
contracts/api.md, quickstart.md

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` §2, §«Vista previa», §6, §«Tablas nuevas». El
código C# del documento y de los anexos es referencia.

**TDD estricto (constitución XIV)**: cada test se escribe, se ejecuta y **debe fallar** antes de su
implementación. Para que compile en rojo, se crean los tipos con miembros que lanzan
`NotImplementedException`.

**Fuera de alcance**: cálculo de materias primas (feature 001; aquí solo se produce la lista de ítems),
vista previa (003), aplicación y consulta.

**Convenciones**: namespaces `mix4_product_assembly_service.Domain.Ensamble.Documento` (agregado),
`mix4_product_assembly_service.Features.<Area>.<CasoDeUso>` (slices). Cantidades con `Cantidad` de
`Domain/Comun`. xUnit + Shouldly; validadores con `FluentValidation.TestHelper` (`TestValidate`);
integración con `WebApplicationFactory` + Testcontainers.MsSql. Requisito entre paréntesis al final de
cada tarea.

## Format: `[ID] [P?] [Story] Description (requisito)`

---

## Phase 1: Setup (configuración y piezas comunes)

- [x] T001 Agregar a `appsettings.json` las secciones `"Jwt": { "Issuer": "https://mix4.xelapan.net", "Audience": "https://mix4.xelapan.net", "Key": "" }`, `"Destinos": { "TiposEntidad": [1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,21] }`, `"Mix3": { "IdEmpresa": 1 }` y `"MediatR": { "LicenseKey": "" }`; los secretos (`Jwt:Key`, `MediatR:LicenseKey`, cadena `Mix`) solo en user-secrets (FR-013, FR-015)
- [x] T002 [P] Crear `Common/Mediator/ICommand.cs` (`public interface ICommand<out T> : IRequest<T>`) e `Common/Mediator/IQuery.cs` (`public interface IQuery<out T> : IRequest<T>`) (constitución IV)
- [x] T003 [P] Crear `Common/Exceptions/AccesoDenegadoException.cs` y `Common/Exceptions/NoEncontradoException.cs` (mensaje en el constructor) (FR-013)
- [x] T004 [P] Escribir `tests/Features.Tests/Comun/RelojGuatemalaTests.cs` (el reloj vive en el proyecto web): con un `FakeTimeProvider` propio (clase de prueba que hereda `TimeProvider` y devuelve `2026-10-26T18:40:00Z`), `RelojGuatemala.Ahora()` devuelve `2026-10-26 12:40:00` (UTC−6). Crear `Common/Time/IRelojGuatemala.cs` y `Common/Time/RelojGuatemala.cs` con `Ahora()` que lanza `NotImplementedException`; ejecutar: **rojo** (FR-002, constitución XII)
- [x] T005 Implementar `RelojGuatemala` con `TimeProvider` inyectado y `TimeZoneInfo.FindSystemTimeZoneById("America/Guatemala")`; registrar `TimeProvider.System` e `IRelojGuatemala` en DI. T004 en **verde** (FR-002)

---

## Phase 2: Value objects (Domain)

### Tests primero (rojo)

- [x] T006 [P] [US2] Escribir `tests/Domain.Tests/EnsambleCafeteria/OpcionElegidaTests.cs`: `IdOpcionTipo` se normaliza a mayúsculas y sin espacios; vacío o > 36 caracteres → `ReglaNegocioException`; `IdArticulo <= 0` → excepción; igualdad por valor. Crear `Domain/Ensamble/Documento/OpcionElegida.cs` vacío; **rojo** (FR-006, FR-007)
- [x] T007 [P] [US2] Escribir `tests/Domain.Tests/EnsambleCafeteria/FirmaRenglonTests.cs`: `FirmaRenglon.De(15709, [ (G1, 6469), (BEB, 18182), (PAN, 6545) ])` = `"15709|6469,18182,6545"` cuando los tipos ordenan G1 < BEB < PAN por `IdOpcionTipo` ordinal (docs §11 L894); el orden de captura no cambia la firma; sin opciones = `"15709|"`; opciones en tipos intercambiados tienen firmas distintas; > 400 caracteres → excepción. Crear `Domain/Ensamble/Documento/FirmaRenglon.cs` vacío; **rojo** (FR-008)
- [x] T008 [P] [US3] Escribir `tests/Domain.Tests/EnsambleCafeteria/EncabezadoTests.cs`: `Observacion.De("  Almuerzo personal turno mañana  ")` recorta; `""`/espacios → `Texto == null`; > 500 → excepción. `Motivo.De(43)` = Consumo Personal, `Motivo.De(46)` = Capacitaciones, `Motivo.De(44)` → excepción. `BodegaDestino(0)` → excepción. Crear `Observacion.cs`, `Motivo.cs`, `BodegaDestino.cs` en `Domain/Ensamble/Documento/` vacíos; **rojo** (FR-004, FR-005)
- [x] T009 [P] [US2] Escribir `tests/Domain.Tests/EnsambleCafeteria/ConfiguracionPlatilloTests.cs`: `EsPlatoFuerte` es true solo si `TieneFormulaAutorizada` y al menos un tipo; `PermiteOpcion(tipo, articulo)` respeta el diccionario (comparación de tipo sin distinguir mayúsculas). Crear `Domain/Ensamble/Documento/ConfiguracionPlatillo.cs` vacío; **rojo** (FR-006, FR-014)

### Implementación (verde)

- [x] T010 [P] [US2] Implementar `OpcionElegida` («`IdOpcionTipo` normalizado a mayúsculas sin espacios»; `public sealed record OpcionElegida` para mapeo owned en EF Core). T006 verde
- [x] T011 [P] [US2] Implementar `FirmaRenglon` («`"{IdPlatillo}|{articulo},{articulo},…"` con los artículos ordenados por `IdOpcionTipo` (igual al documento §11 L894); ≤ 400»). T007 verde
- [x] T012 [P] [US3] Implementar `Observacion` («Recortada; ≤ 500; vacía → null»), `Motivo` (`enum MotivoConsumo { ConsumoPersonal = 43, Capacitaciones = 46 }` + record con `Nombre`: «Consumo Personal», «Capacitaciones») y `BodegaDestino` («> 0»). T008 verde
- [x] T013 [P] [US2] Implementar `ConfiguracionPlatillo(int IdPlatillo, bool TieneFormulaAutorizada, IReadOnlyDictionary<string, IReadOnlySet<int>> OpcionesPorTipo)` con `EsPlatoFuerte` y `PermiteOpcion`; y `EstadoDocumento` (`Borrador = 0`, `Aplicado = 1`). T009 verde

---

## Phase 3: Agregado `EnsambleCafeteria` e invariantes (Domain)

- [x] T014 [US1] Crear `tests/Domain.Tests/EnsambleCafeteria/Datos/Configuraciones.cs` con `ConfiguracionPlatillo` de docs §1 (ids de tipo sintéticos legibles, comentario R14): **Pollo 15709** — G1: {6469}; BEBIDA: {6584, 6608, 9248, 18182, 15393, 27949}; PAN16: {6545, 27739, 27738}. **Chuleta 25523** — G1: {6540}; G2: {18817}; BEBIDA_FRIA: {6584, 9248, 18182, 15393, 27949}; PAN14: {6545, 27739, 27738}; PAN16: {27739, 27738}. **Cordon Bleu 6508** — G1 y G2: {6540, 6541, 6469}; BEBIDA: {6584, 18182, 15393, 27949}; PAN16: {27739, 27738}; PAN: {6545, 80601}; SOPA: {80602, 80603, 80604}. **Sin fórmula 80600** (`TieneFormulaAutorizada = false`)
- [x] T015 [US1] Escribir `tests/Domain.Tests/EnsambleCafeteria/EnsambleCafeteriaTests.cs` (rojo): `Crear(59, "87101adf-…", fecha)` deja `Estado == Borrador`, sin renglones, `IdBodega`/`IdUsuario`/`Fecha` sin setter público; agregar R1/R2/R3 del 1052 deja 3 renglones con sus opciones; Cordon Bleu con 4 de 6 tipos (G1 6540, G2 6541, BEBIDA 18182, PAN16 27738) se guarda con 4 opciones; renglón sin opciones es válido. Crear `Domain/Ensamble/Documento/EnsambleCafeteria.cs` y `Renglon.cs` con constructor privado, fábrica `Crear` y métodos que lanzan `NotImplementedException` (FR-001, FR-002, FR-006)
- [x] T016 [US2] Agregar al mismo archivo los tests de invariantes de renglón (rojo): Pollo × 3.00000 + Pollo × 1.00000 con las mismas opciones → un renglón en 4.00000 (SC-002); dos opciones en el mismo tipo → `ReglaNegocioException` y el documento no cambia; opción no configurada para el platillo o para ese tipo → excepción; platillo con `EsPlatoFuerte == false` → excepción; cantidad 1.234565 se guarda 1.23457; Arroz en G1 y luego Arroz en G2 como única opción del Cordon Bleu → se fusionan por tener la misma firma "6508|6540" (FR-006, FR-007, FR-008)
- [x] T017 [US3] Agregar tests de encabezado (rojo): `CambiarEncabezado(Motivo 43, "Almuerzo personal turno mañana", null)` → `ObservacionFinal == "Consumo Personal - Almuerzo personal turno mañana"`; motivo 46 sin texto → `"Capacitaciones"`; sin motivo con texto → el texto; sin motivo ni texto → vacía; destino igual a `IdBodega` → excepción; destino null → sin destino (FR-004, FR-005)
- [x] T018 [US4] Agregar tests de edición y bloqueo (rojo): `EditarRenglon` cambia cantidad y opciones con las mismas validaciones; si queda con la firma de otro, se fusiona y el editado desaparece (FR-009); `EliminarRenglon` quita el renglón; id inexistente → `ReglaNegocioException`; con `Estado == Aplicado` (marcar con un método `internal MarcarAplicado()` visible a tests) `CambiarEncabezado`, `AgregarRenglon`, `EditarRenglon` y `EliminarRenglon` lanzan excepción y no cambian nada (FR-010, SC-005)
- [x] T019 [US1] Implementar `EnsambleCafeteria` y `Renglon` según data-model.md (constructor privado, `List<Renglon>` privada expuesta como `IReadOnlyList`, sin setters públicos, `ValidarOpciones` con `ConfiguracionPlatillo`, fusión por `FirmaRenglon`, `ObservacionFinal`, chequeo de borrador en cada método). T015–T018 en **verde** (FR-001–FR-010)

---

## Phase 4: Producción de ítems del 1052 (Domain)

- [x] T020 [US1] Escribir `tests/Domain.Tests/EnsambleCafeteria/ItemsAEnsamblarTests.cs` (rojo): con R1 Pollo × 4 (6469, 18182, 6545), R2 Pollo × 2 (6469, 6608, 27738), R3 Chuleta × 2 (6540, 18817, 18182, 6545, 27739), `ItemsAEnsamblar()` devuelve `ItemSolicitado` (tipo de la feature 001) que, sumados por artículo, dan exactamente: 15709 6, 25523 2, 6469 6, 6540 2, 18182 6, 6545 6, 6608 2, 27738 2, 18817 2, 27739 2 (10 ítems, SC-001); renglón sin opciones aporta solo el platillo; Arroz elegido en G1 y G2 del mismo renglón aporta 2 × cantidad. Agregar `ItemsAEnsamblar()` que lanza `NotImplementedException` (FR-012)
- [x] T021 [US1] Implementar `ItemsAEnsamblar()`: por renglón, `new ItemSolicitado(IdPlatillo, Cantidad)` y uno por opción elegida con la cantidad del renglón. T020 verde (FR-012)

---

## Phase 5: Persistencia, migraciones e infraestructura de pruebas

- [x] T022 [US1] Crear `Infrastructure/Persistence/Configuraciones/EnsambleCafeteriaConfiguration.cs` y `RenglonConfiguration.cs` (`IEntityTypeConfiguration`): `Pro_EnsambleCaf` («IdDocumento int identity PK, IdBodega int not null, IdDestino int null, Fecha datetime not null, IdUsuario varchar(36) not null, Estado tinyint not null default 0, IdMotivo int null, Observaciones varchar(500) null, IdEgreso/IdIngreso/IdEnsamble/IdRecepcion/IdEntrega int null, FechaAplicado datetime null»); `Pro_EnsambleCafDetalle` («IdRenglon int identity PK, IdDocumento int not null FK, IdPlatillo int not null, Cantidad decimal(18,5) not null CHECK (Cantidad > 0), Firma varchar(400) not null»); `Pro_EnsambleCafDetalleOpcion` como colección owned de `OpcionElegida` («IdRenglon, IdOpcionTipo varchar(36), IdArticulo int, PK de las 3»). Mapeo por backing fields; value objects con conversiones (FR-001, constitución VIII)
- [x] T023 [US1] Agregar `DbSet<EnsambleCafeteria> Documentos` a `Infrastructure/Persistence/EnsambleCafDbContext.cs`, aplicar las configuraciones y en `AddLegado` configurar `o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf")`
- [x] T024 [US1] Crear la migración vacía `dotnet ef migrations add EnsambleCaf_Baseline -o Infrastructure/Persistence/Migraciones`, vaciar `Up`/`Down` dejando solo el snapshot; luego `dotnet ef migrations add EnsambleCaf_CrearTablasDocumento`. Verificar con `dotnet ef migrations script EnsambleCaf_Baseline EnsambleCaf_CrearTablasDocumento` que solo crea las 3 tablas `Pro_EnsambleCaf*` y ninguna tabla legada (constitución VIII)
- [x] T025 [P] Crear modelos de lectura del legado en `Infrastructure/Legado/Modelos/` con configuraciones `ExcludeFromMigrations` en `Infrastructure/Legado/Configuraciones/`: `EntidadLegado` (`Gen_Entidad`: llave `IdEntidad`, `Nombre?`, `Codigo?`, `IdTipoEntidad int?`, `Debaja datetime?`), `TipoMovLegado` (`Inv_TipoMov`: `IdTipoMov`, `Nombre`, `Debaja?`), `OpcionPosLegado` (`Pos_Opcion`: llave `IdOpcion varchar`, `IdArticulo varchar`, `IdOpcionTipo varchar`, `IdArticuloPadre varchar?`, `Debaja?`); ampliar `ArticuloLegado` con `AliasPos char?` e `IdCategoriaArticulo int?`; filas sin llave (`HasNoKey().ToView(null)`) `BodegaUsuarioFila` (`IdEntidad`, `Nombre?`, `Codigo?`), `TipoOpcionFila` (`OpcionTipo`, `IdOpcionTipo`) y `OpcionFila` (`IdOpcion`, `IdArticulo`, `Nombre?`, `AliasPos?`) (research R2–R5)
- [x] T026 Crear `tests/Features.Tests/Esquema/mix3-minimo.sql`: con lecturas a `MIXJulio` (`sp_helptext`, `sys.columns`) copiar el texto **real** de `Gen_BusquedaBodegas` y `Pos_BusquedaOpcion`, y `CREATE TABLE` mínimos de `Gen_Entidad`, `Gen_TipoEntidad`, `Gen_empresa`, `Sis_UsuarioEntidades`, `Gen_Articulo`, `Pro_Formulacion`, `Pos_Opcion`, `Pos_OpcionTipo`, `Inv_TipoMov` con **todas las columnas que referencian los dos SPs**. Semilla: tipos de entidad reales (1–21), empresa 1, bodegas 59 «Cafeteria Esperanza» y 269 «Cafeteria Parque Central» (tipo 5), 70373 «GTH» (tipo 19), una entidad tipo 20 y una dada de baja; usuario A (GUID) con 59 asignada (`IdTipo = 2`), usuario B con 269; platillos 15709, 25523 y 6508 con fórmula autorizada, `IdCategoriaArticulo = 19`, `AliasPos`, tipos y opciones reales de docs §1 (leídos de `MIXJulio`); un platillo sin fórmula; motivos 43, 46 y otro (44). Nunca credenciales en el archivo (research R12)
- [x] T027 Crear `tests/Features.Tests/Infraestructura/BaseDatosFixture.cs` (`IAsyncLifetime`, `MsSqlBuilder` con `mcr.microsoft.com/mssql/server:2022-latest`, ejecuta `mix3-minimo.sql` y `Database.MigrateAsync()`), `ApiFactory.cs` (`WebApplicationFactory<Program>` que reemplaza `ConnectionStrings:Mix`, `Jwt:Key` con una clave de prueba de 64 bytes y `MediatR:LicenseKey`) y `TokenPruebas.cs` (firma HS512 con `UserMix3Id` de los usuarios A y B); agregar `public partial class Program;` al final de `Program.cs` (research R12)

---

## Phase 6: Seguridad y servicio de autorización

- [x] T028 [US5] Escribir `tests/Features.Tests/Seguridad/AutorizacionCafeteriaTests.cs` (rojo) contra el contenedor: usuario A → `ValidarBodegaAsync(59)` ok, `ValidarBodegaAsync(269)` → `AccesoDenegadoException`; `CargarDocumentoAsync` de un documento de 269 con usuario A → `NoEncontradoException`; documento inexistente → `NoEncontradoException`; usuario sin bodegas asignadas → solo cafeterías (tipo 5) de la empresa 1. Crear `Common/Security/IUsuarioActual.cs`, `UsuarioActual.cs` y `AutorizacionCafeteria.cs` con métodos que lanzan `NotImplementedException` (FR-013, FR-015)
- [x] T029 [US5] Implementar `UsuarioActual` (claims `UserMix3Id` y `name` del `HttpContext`; sin claim → `AccesoDenegadoException`) y `AutorizacionCafeteria`: bodegas permitidas con `db.Set<BodegaUsuarioFila>().FromSql($"exec Gen_BusquedaBodegas @TipoBusqueda = 2, @IdUsuario = {idUsuario}, @IdEmpresa = {idEmpresa}, @IdTipoEntidad = 5")` y filtro adicional LINQ a `IdTipoEntidad == 5` sobre `Gen_Entidad`; `CargarDocumentoAsync` con `Include` de renglones y opciones. T028 verde (FR-013, FR-015)
- [x] T030 [US5] Configurar en `Program.cs` autenticación JWT Bearer (`Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key`, HS512, `ValidateLifetime`) y `RequireAuthorization()` en el grupo `/api/ensambles`; mapear en `Common/Exceptions/GlobalExceptionHandler.cs` `AccesoDenegadoException` → 403 y `NoEncontradoException` → 404 como `ProblemDetails` (FR-013, research R2b)

---

## Phase 7: Pipeline y configuración de opciones

- [x] T031 Escribir `tests/Features.Tests/Comun/PipelineTests.cs` (rojo): enviar por `IMediator` un request de prueba inválido con su validador registrado → `ValidationException` sin ejecutar el handler (contador en el handler = 0); un `ICommand` exitoso hace commit y uno que lanza hace rollback (constitución VII, research R9)
- [x] T032 Corregir `Common/Pipelines/ValidationBehavior.cs` a `IPipelineBehavior<TRequest, TResponse> where TRequest : notnull`; crear `LoggingBehavior.cs` (nombre del request, duración, éxito/error con `ILogger`) y `TransactionBehavior.cs` (solo si `TRequest` implementa `ICommand<TResponse>`: transacción del `EnsambleCafDbContext`, `SaveChangesAsync`, commit; rollback ante excepción); registrar en `FeatureDiscoveryExtensions.AddVerticalSlices` en orden Logging → Validation → Transaction y `cfg.LicenseKey = configuration["MediatR:LicenseKey"]`. T031 verde
- [x] T033 [US2] Escribir `tests/Features.Tests/Legado/ConfiguracionOpcionesTests.cs` (rojo): `IConfiguracionOpciones.ObtenerAsync(15709)` → 3 tipos con sus opciones de la semilla; Cordon Bleu → 6 tipos; platillo sin fórmula → `TieneFormulaAutorizada == false`. Crear `Domain/Puertos/IConfiguracionOpciones.cs` y `Infrastructure/Legado/ConfiguracionOpcionesLegado.cs` que lanza `NotImplementedException` (FR-006, FR-014)
- [x] T034 [US2] Implementar `ConfiguracionOpcionesLegado`: `AliasPos` (recortado) y fórmula autorizada con LINQ; `Pos_BusquedaOpcion @TipoBusqueda = 1` y `= 2` por tipo con `FromSql`; registrar en `AddLegado`. T033 verde (research R4)

---

## Phase 8: Comandos con validadores (cada uno: validador → integración → handler)

> Cada slice en `Features/EnsambleCafeteria/<CasoDeUso>/`: `<CasoDeUso>Endpoint.cs` (implementa `IFeatureModule`), `<CasoDeUso>Command.cs` (`ICommand<T>`), `<CasoDeUso>Handler.cs`, `<CasoDeUso>Validator.cs`. Handlers sin AutoMapper. Validación de forma en el validador; reglas en el agregado.

- [x] T035 [P] [US1] Escribir `tests/Features.Tests/Validadores/CrearEnsambleCafValidatorTests.cs` con `TestValidate` («idBodega > 0») y crear el validador vacío; rojo → implementar `CrearEnsambleCafValidator`; verde (FR-001)
- [x] T036 [US1] Escribir `tests/Features.Tests/EnsambleCafeteria/CrearEnsambleCafTests.cs` (rojo): usuario A crea en 59 → 201 con `idDocumento`, fila con `Estado 0`, `IdUsuario` = `UserMix3Id`, `Fecha` del reloj; sin token → 401; en 269 → 403; `idBodega = 0` → 400; el cuerpo no acepta fecha, usuario ni tipo de movimiento (campos extra ignorados); crear dos documentos el mismo día en 59 → dos ids distintos (FR-001, FR-002, FR-003, FR-011, FR-013)
- [x] T037 [US1] Implementar el slice `CrearEnsambleCaf` (`POST /api/ensambles/documentos`): `ValidarBodegaAsync`, `EnsambleCafeteria.Crear(idBodega, usuario.IdUsuarioMix3, reloj.Ahora())`, `db.Add`. T036 verde
- [x] T038 [P] [US3] `tests/Features.Tests/Validadores/CambiarEncabezadoValidatorTests.cs` («idMotivo ∈ {43, 46} o null; observaciones ≤ 500; idDestino > 0 o null») → validador; rojo → verde (FR-004, FR-005)
- [x] T039 [US3] Escribir `tests/Features.Tests/EnsambleCafeteria/CambiarEncabezadoTests.cs` (rojo): motivo 43 + texto + destino 70373 → 204 y fila guardada; destino 59 (igual a la bodega) → 422; destino tipo 20 o dado de baja → 422; documento de 269 con usuario A → 404; sin token → 401; documento aplicado (actualizar `Estado = 1` por SQL en el test) → 422 (FR-004, FR-005, FR-010, FR-013, FR-015)
- [x] T040 [US3] Implementar el slice `CambiarEncabezado` (`PUT /api/ensambles/documentos/{id}/encabezado`): `CargarDocumentoAsync`; si hay destino, validar con LINQ sobre `Gen_Entidad` que `Debaja == null` y su tipo esté en `Destinos:TiposEntidad` (si no → `ReglaNegocioException`); `CambiarEncabezado` del agregado. T039 verde
- [x] T041 [P] [US2] `tests/Features.Tests/Validadores/RenglonValidatorTests.cs` para Agregar y Editar («idPlatillo > 0; cantidad > 0; opciones no null; idOpcionTipo no vacío y ≤ 36; idArticulo > 0») → validadores; rojo → verde (FR-006)
- [x] T042 [US2] Escribir `tests/Features.Tests/EnsambleCafeteria/AgregarRenglonTests.cs` (rojo): agregar Pollo × 3 y luego Pollo × 1 con las mismas opciones → un renglón en 4.00000 (mismo `idRenglon`); dos opciones en un tipo → 422; opción no configurada → 422; platillo sin fórmula → 422; cantidad 0 → 400; documento de 269 con usuario A → 404; sin token → 401; documento aplicado → 422; tiempo de respuesta < 500 ms (FR-006–FR-008, FR-010, FR-013, SC-002, SC-006)
- [x] T043 [US2] Implementar el slice `AgregarRenglon` (`POST /api/ensambles/documentos/{id}/renglones`): `CargarDocumentoAsync`, `IConfiguracionOpciones.ObtenerAsync`, `AgregarRenglon` del agregado; devuelve el `idRenglon` resultante. T042 verde
- [x] T044 [US4] Escribir `tests/Features.Tests/EnsambleCafeteria/EditarRenglonTests.cs` (rojo): cambiar cantidad y opciones → 200; editar hasta quedar igual a otro → se fusionan (queda un renglón con la suma); editar seleccionando una opción dada de baja posteriormente (Debaja != null) → 422 mientras el renglón no editado permanece intacto; renglón inexistente → 422; documento de 269 → 404; sin token → 401; aplicado → 422 (FR-009, FR-010, FR-013)
- [x] T045 [US4] Implementar el slice `EditarRenglon` (`PUT /api/ensambles/documentos/{id}/renglones/{idRenglon}`). T044 verde
- [x] T046 [US4] Escribir `tests/Features.Tests/EnsambleCafeteria/EliminarRenglonTests.cs` (rojo): elimina → 204 y quedan los demás; documento de 269 → 404; sin token → 401; aplicado → 422 (FR-009, FR-010, FR-013)
- [x] T047 [US4] Implementar el slice `EliminarRenglon` (`DELETE /api/ensambles/documentos/{id}/renglones/{idRenglon}`). T046 verde

---

## Phase 9: Consultas de catálogos con perfiles de AutoMapper

> Cada slice en `Features/Catalogos/<Consulta>/`: endpoint, `<Consulta>Query.cs` (`IQuery<T>`), handler, perfil (fila → DTO) y, si recibe parámetros, validador. Todas con `AsNoTracking`; ninguna instancia el agregado; solo exigen token (constitución XI, 3.2.0).

- [x] T048 [P] Escribir `tests/Features.Tests/Perfiles/PerfilesAutoMapperTests.cs`: un `[Fact]` por perfil (`BodegaProfile`, `MotivoProfile`, `PlatoFuerteProfile`, `OpcionesPlatilloProfile`) con `AssertConfigurationIsValid`; rojo hasta crear los perfiles (constitución V)
- [x] T049 [US5] `tests/Features.Tests/Catalogos/ObtenerBodegasUsuarioTests.cs` (rojo): usuario A → solo [59]; usuario B → solo [269]; sin token → 401. Implementar slice `ObtenerBodegasUsuario` (`GET /api/ensambles/catalogos/bodegas`) con `AutorizacionCafeteria` y `BodegaProfile`; verde (FR-015)
- [x] T050 [US3] `tests/Features.Tests/Catalogos/ObtenerBodegasDestinoTests.cs` (rojo): incluye 70373 (tipo 19) y 59; excluye tipo 20 y la dada de baja; sin token → 401. Implementar slice `ObtenerBodegasDestino` (`GET /api/ensambles/catalogos/destinos`, LINQ + `ProjectTo<BodegaDto>`); verde (FR-005, FR-015)
- [x] T051 [P] [US3] `tests/Features.Tests/Catalogos/ObtenerMotivosTests.cs` (rojo): exactamente 43 «Consumo Personal» y 46 «Capacitaciones»; sin token → 401. Implementar slice `ObtenerMotivos` (LINQ sobre `TipoMovLegado` + `MotivoProfile`); verde (FR-004)
- [x] T052 [P] [US1] `tests/Features.Tests/Catalogos/ObtenerPlatosFuertesTests.cs` (rojo): incluye 15709, 25523 y 6508 con precio a 5 decimales; excluye el platillo sin fórmula y uno sin opciones; sin token → 401. Implementar slice `ObtenerPlatosFuertes` (LINQ de research R5 + `PlatoFuerteProfile`); verde (FR-014)
- [x] T053 [US1] `tests/Features.Tests/Catalogos/ObtenerOpcionesPlatilloTests.cs` (rojo): 15709 → 3 tipos; Cordon Bleu → 6 tipos con sus opciones; platillo que no es plato fuerte → 404; `idPlatillo = 0` → 400; sin token → 401. Implementar slice `ObtenerOpcionesPlatillo` (`GET /api/ensambles/catalogos/platos-fuertes/{idPlatillo}/opciones`) reutilizando `IConfiguracionOpciones` + nombres de `Pos_BusquedaOpcion`, `OpcionesPlatilloProfile` y validador; verde (FR-014)

---

## Phase 10: Integración, verificación y cierre

- [x] T054 Ejecutar `dotnet test --filter "Category!=Manual"` en la solución (Docker en marcha): Domain.Tests y Features.Tests en verde, incluidos los 64 tests de la feature 001
- [x] T055 [P] Verificar reglas: `Domain/Domain.csproj` sin paquetes; búsqueda de `IMapper`/`Mapper.Map` en `Features/EnsambleCafeteria/**` → 0 resultados (handlers de comandos sin AutoMapper); `FromSql` solo para `Gen_BusquedaBodegas`, `Pos_BusquedaOpcion` y `Pro_ObtenerFormulacion`; ningún `Math.Round` fuera de `Domain/Comun/Redondeo.cs`; ninguna consulta de `Features/Catalogos` instancia `EnsambleCafeteria` (constitución III, IV, V, IX, X)
- [x] T056 [P] Verificar que todos los endpoints de `Features/EnsambleCafeteria` y `Features/Catalogos` cuelgan del grupo con `RequireAuthorization()` y que cada comando llama a `ValidarBodegaAsync` o `CargarDocumentoAsync` (FR-013)
- [x] T057 Ejecutar quickstart.md §2 (`dotnet ef migrations list` muestra `EnsambleCaf_Baseline` y `EnsambleCaf_CrearTablasDocumento`; el script de la segunda solo crea `Pro_EnsambleCaf*`) y, si hay base de pruebas de Mix3 autorizada, §3; registrar resultado

---

## Dependencies & Execution Order

```text
Setup (T001–T005)
  → Value objects (T006–T013)
    → Agregado (T014–T019) → Ítems 1052 (T020–T021)
      → Persistencia y migraciones (T022–T024) + modelos legado (T025) + infraestructura de pruebas (T026–T027)
        → Seguridad (T028–T030) → Pipeline y opciones (T031–T034)
          → Comandos (T035–T047) → Catálogos (T048–T053)
            → Cierre (T054–T057)
```

- Rojo antes de verde en cada par: T004→T005, T006–T009→T010–T013, T015–T018→T019, T020→T021,
  T028→T029, T031→T032, T033→T034 y, en cada slice, test → implementación.
- T026 requiere lectura de `MIXJulio`; T027 y desde T028 requieren Docker.

## Parallel Examples

```text
Phase 1: T002, T003, T004
Phase 2: T006, T007, T008, T009 · luego T010, T011, T012, T013
Phase 5: T025 en paralelo con T022–T024
Phase 8: validadores T035, T038, T041 en paralelo
Phase 9: T048, T051, T052
Phase 10: T055, T056
```

## Implementation Strategy

1. **MVP de dominio**: Setup + value objects + agregado + ítems del 1052 (T001–T021): reglas completas y
   la entrada de la feature 001, sin base de datos.
2. **+ Persistencia y seguridad** (T022–T034).
3. **+ Comandos** (T035–T047): captura usable vía API.
4. **+ Catálogos** (T048–T053): todo lo que la pantalla necesita.
5. **Cierre** (T054–T057).

## Cobertura de requisitos

| Requisito | Tareas |
|---|---|
| FR-001 crear en bodega permitida | T015, T019, T035–T037 |
| FR-002 fecha y usuario del sistema | T004, T005, T015, T036, T037 |
| FR-003 tipos de movimiento fijos | sin campo en el documento ni en los requests (T036 verifica que el cuerpo no los acepta) |
| FR-004 motivo y observación final | T008, T012, T017, T038–T040, T051 |
| FR-005 destino distinto | T008, T012, T017, T039, T040, T050 |
| FR-006 renglón válido | T006, T009, T013, T015, T016, T033, T034, T041–T043 |
| FR-007 opción por tipo y configurada | T006, T016, T042 |
| FR-008 agrupación por firma | T007, T011, T016, T042 |
| FR-009 editar y eliminar con fusión | T018, T044–T047 |
| FR-010 aplicado solo lectura | T018, T039, T042, T044, T046 |
| FR-011 varios documentos por día | T036 (crear dos en 59 el mismo día) |
| FR-012 ítems para la 001 | T020, T021 |
| FR-013 sesión y bodega | T028–T030, T036, T039, T042, T044, T046, T056 |
| FR-014 platos fuertes y opciones | T009, T033, T034, T052, T053 |
| FR-015 origen y destino | T028, T029, T039, T049, T050 |
| SC-001–SC-005 | T016, T018, T020, T036–T047 |
| SC-006 (backend < 500 ms) | T042 |
