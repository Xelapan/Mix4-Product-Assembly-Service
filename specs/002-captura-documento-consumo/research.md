# Research: Captura del documento de consumo

Fuente de verdad: `docs/Ensamble_de_Combos_POS.md`. Datos de Mix3 verificados con lecturas en `MIXJulio`
el 2026-10-26.

## R1 · Autenticación y usuario

- **Decision**: JWT de Mix4 Core (HS512, `iss` y `aud` = `https://mix4.xelapan.net`) validado con
  `Microsoft.AspNetCore.Authentication.JwtBearer`. Todos los endpoints exigen token válido; tener acceso
  equivale al rol de cafetería (respuesta del usuario). Clave, emisor y audiencia en configuración
  `Jwt:*`; la clave solo en user-secrets o variables de entorno.
- **Claims usados**: `UserMix3Id` (GUID de Mix3) → `IdUsuario` del documento y `@IdUsuario` de
  `Gen_BusquedaBodegas`; `name` → nombre para mostrar. No se usa `IdsBodegasDisponibles` (el usuario
  pidió el SP como fuente; queda como alternativa si el SP resultara lento).
- **Rationale**: el microservicio es parte de Mix4; reutiliza su sesión.

## R2 · Bodegas de origen

- **Decision**: `Gen_BusquedaBodegas @TipoBusqueda = 2, @IdUsuario = {UserMix3Id},
  @IdEmpresa = {Mix3:IdEmpresa}, @IdTipoEntidad = 5` (5 = «Cafeteria» en `Gen_TipoEntidad`) con
  `FromSql` sobre `BodegaUsuarioFila` (`IdEntidad int`, `Nombre varchar` = Codigo, `Codigo varchar`).
  `Mix3:IdEmpresa = 1` en `appsettings.json` (decisión del usuario; el JWT no trae empresa).
- **Comportamiento verificado del SP**: con bodegas asignadas en `Sis_UsuarioEntidades` (`IdTipo = 2`),
  devuelve solo esas, filtradas por tipo. Sin bodegas asignadas, devuelve todas las bodegas de la
  empresa 1 (como el documento); en ese caso el handler filtra además a tipo 5 (Cafeteria) con LINQ sobre
  `Gen_Entidad`, porque esa rama del SP no filtra por tipo.
- `AutorizacionCafeteria` (principio XI, constitución 3.2.0):
  - `ValidarBodegaAsync(idBodega)`: lanza `AccesoDenegadoException` (→ 403) si la bodega no está. La usa
    `CrearEnsambleCaf`.
  - `CargarDocumentoAsync(idDocumento)`: carga el agregado y, si no existe **o su bodega no está entre las
    permitidas**, lanza `NoEncontradoException` (→ 404): los documentos ajenos son invisibles. La usan
    `CambiarEncabezado`, `AgregarRenglon`, `EditarRenglon` y `EliminarRenglon`.
  - Los catálogos globales solo exigen sesión válida; `ObtenerBodegasUsuario` ya está acotada al usuario.

## R2b · Errores 403 y 404

- **Decision**: `AccesoDenegadoException` y `NoEncontradoException` en `Common/Exceptions`;
  `GlobalExceptionHandler` las traduce a `ProblemDetails` con 403 y 404, igual que hoy traduce
  `ValidationException` (400) y `ReglaNegocioException` (422).

## R3 · Bodegas de destino

- **Decision**: LINQ sobre `EntidadLegado` (`Gen_Entidad`: `IdEntidad`, `Nombre`, `Codigo`,
  `IdTipoEntidad int?`, `Debaja datetime?`): `Debaja == null && tipos.Contains(IdTipoEntidad)`. Lista
  `Destinos:TiposEntidad` en `appsettings.json` = `[1..19, 21]`. Validación en `CambiarEncabezado`:
  existe en esa lista y ≠ bodega del documento (el «≠» es invariante del agregado).

## R4 · Configuración de opciones

- **Decision**: `Pos_BusquedaOpcion` con `FromSql`, igual que la pantalla actual:
  - `@TipoBusqueda = 1, @idarticulo = {AliasPos del platillo}` → `OpcionTipo varchar`, `IdOpcionTipo varchar(36)`.
  - `@TipoBusqueda = 2, @idarticulo, @idopciontipo` → `IdOpcion`, `IdArticulo int`, `Nombre`, `AliasPos`.
- `ConfiguracionOpcionesLegado` (puerto `IConfiguracionOpciones`): busca `AliasPos` y si el platillo tiene
  fórmula autorizada (LINQ), llama SP 1 y SP 2 por tipo y arma `ConfiguracionPlatillo`. La misma fuente
  alimenta `ObtenerOpcionesPlatillo`, así lo que se muestra es lo que se valida.
- `AliasPos` es `char`: se recorta antes de usarlo.

## R5 · Platos fuertes y motivos

- **Platos fuertes**: LINQ equivalente al SQL del documento: `Gen_Articulo` con `Debaja == null`,
  `IdCategoriaArticulo == 19`, fórmula autorizada (`IdEstado == 4`, `Debaja == null`) y al menos una
  `Pos_Opcion` vigente con `IdArticuloPadre == AliasPos`. Precio redondeado con `Monto`.
- **Motivos**: LINQ sobre `TipoMovLegado` (`Inv_TipoMov`): `IdTipoMov in (43, 46) && Debaja == null`.

## R6 · Firma del renglón

- **Decision (usuario, igual al documento)**: `FirmaRenglon = "{IdPlatillo}|{IdArticulo},{IdArticulo},…"`
  con los artículos de las opciones ordenados por `IdOpcionTipo` (ordinal, mayúsculas), como
  `AgregarRenglon` del documento. Máximo 400 caracteres (columna `Firma varchar(400)`).
- **Consecuencia aceptada**: la firma ordena estrictamente por `IdOpcionTipo` (igual a docs §11 L894);
  dos renglones son idénticos si tienen el mismo platillo y las mismas opciones asignadas a sus respectivos tipos;
  si se intercambian tipos entre opciones, la firma canónica difiere y no se fusionan.

## R7 · Reloj de Guatemala

- **Decision**: `RelojGuatemala` sobre `TimeProvider` y `TimeZoneInfo.FindSystemTimeZoneById("America/Guatemala")`
  (IANA soportado en Windows con ICU desde .NET 6). Devuelve la hora local de Guatemala (`datetime`).

## R8 · Migraciones

- **Decision**: historial propio `__EFMigrationsHistory_EnsambleCaf` (en `MIXJulio` ya existe
  `__EFMigrationsHistory` de Mix4 Core con EF 10.0.8). Dos migraciones con el patrón pedido:
  1. `EnsambleCaf_Baseline`: `Up`/`Down` vacíos; registra el punto de partida sin tocar nada.
  2. `EnsambleCaf_CrearTablasDocumento`: crea las 3 tablas según el DDL del documento, con
     `CHECK (Cantidad > 0)`, FK y PK compuesta de opciones.
- Los modelos legados tienen `ExcludeFromMigrations`; se verifica que la segunda migración no contenga DDL
  de tablas legadas.

## R9 · Pipeline y transacción

- **Decision**: `ICommand<T> : IRequest<T>`, `IQuery<T> : IRequest<T>` en `Common/Mediator`.
  `LoggingBehavior` (nombre, duración, éxito/error), `ValidationBehavior` (corrige la firma genérica actual
  `IPipelineBehavior<IRequest, TResponse>` → `IPipelineBehavior<TRequest, TResponse>`), `TransactionBehavior`
  (solo `ICommand`: abre transacción del DbContext, `SaveChangesAsync`, commit). Licencia MediatR desde
  `MediatR:LicenseKey`.
- **Corrección con test (decisión del usuario)**: la firma actual hace que el behavior no se aplique a
  ningún request. Se corrige y se agrega un test de integración que demuestra que un request inválido
  devuelve 400 sin llegar al handler.

## R10 · Concurrencia en borrador

- **Decision**: sin columna de versión (el DDL del documento no la tiene); en borrador gana la última
  escritura. La protección crítica (aplicar) es de la feature de aplicación (`where Estado = 0`).

## R11 · Paquetes nuevos (justificación y licencia)

| Paquete | Por qué | Licencia |
|---|---|---|
| Microsoft.AspNetCore.Authentication.JwtBearer 10.0.x | Validar el JWT de Mix4 Core (R1). | MIT |
| Microsoft.AspNetCore.Mvc.Testing 10.0.x (tests) | Probar endpoints con token, sin token (401) y bodega ajena (403). | MIT |
| Testcontainers.MsSql (tests) | Ya aprobado en el stack. | MIT |

## R12 · Base de datos de pruebas

- **Decision**: contenedor `mcr.microsoft.com/mssql/server:2022-latest` por colección de tests; se aplica
  `tests/Features.Tests/Esquema/mix3-minimo.sql` y luego las migraciones.
- El script contiene: tablas mínimas `Gen_Entidad`, `Gen_TipoEntidad`, `Gen_empresa`,
  `Sis_UsuarioEntidades`, `Gen_Articulo`, `Pro_Formulacion`, `Pos_Opcion`, `Pos_OpcionTipo`, `Inv_TipoMov`
  con **todas las columnas que referencian los SPs** (SQL Server valida columnas al compilar el SP); el
  texto **real** de `Gen_BusquedaBodegas` y `Pos_BusquedaOpcion` copiado con `sp_helptext` de `MIXJulio`;
  y datos semilla del documento (bodegas 59, 269 y GTH 70373 tipo 19; platillos 15709, 25523, 6508 con sus
  opciones de §1; motivos 43 y 46; un usuario con 59 y 269 asignadas y otro sin bodegas).
- Tokens de prueba firmados con una clave de prueba inyectada en `ApiFactory`.

## R13 · Riesgo de seguridad de AutoMapper

- `dotnet build` reporta NU1903 (GHSA-rvv3-g6hj-g44x) para AutoMapper 14.0.0. Se mantiene por la
  constitución; se usa solo para mapear filas de solo lectura a DTO. Recomendación: evaluar enmienda.
