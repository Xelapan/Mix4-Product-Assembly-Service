# Implementation Plan: Captura del documento de consumo en borrador

**Branch**: `002-captura-documento-consumo` | **Date**: 2026-10-26 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/002-captura-documento-consumo/spec.md`

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` §2, §«Vista previa», §6 y §«Tablas nuevas». El
código C# del documento (`DocumentoConsumoService`, nombre histórico) es referencia de reglas; el agregado
se llama `EnsambleCafeteria`. Los fragmentos C# de este plan son referencia de cómo puede funcionar.

## Summary

Primera feature con endpoints. Agregado `EnsambleCafeteria` (raíz) con `Renglon` y value objects
`FirmaRenglon`, `OpcionElegida`, `Observacion`, `Motivo` y `BodegaDestino`; invariantes en el agregado
(agrupación por firma, una opción por tipo, solo borrador editable, destino ≠ origen) y método
`ItemsAEnsamblar()` que produce la entrada de `CalculadoraEnsamble` (001). Persistencia con EF Core en
`Pro_EnsambleCaf`, `Pro_EnsambleCafDetalle` y `Pro_EnsambleCafDetalleOpcion` (DDL del documento), con
migraciones `EnsambleCaf_*` en un historial propio. Cinco comandos y cinco consultas como vertical slices
(Minimal API + MediatR + FluentValidation), pipeline Logging → Validation → Transaction, autenticación con
el JWT de Mix4 Core y validación de bodega en cada operación.

## Technical Context

**Language/Version**: C# 14 / .NET 10

**Primary Dependencies**: EF Core SqlServer/Design 10.0.14, MediatR 14.2.0 (licencia de configuración),
FluentValidation 12.2.0, AutoMapper 14.0.0. **Nuevas, justificadas en research R11**:
Microsoft.AspNetCore.Authentication.JwtBearer 10.0.x (validar el JWT de Mix4 Core) y, en tests,
Microsoft.AspNetCore.Mvc.Testing 10.0.x y Testcontainers.MsSql (ya en el stack).

**Storage**: SQL Server Mix3. Escritura: `Pro_EnsambleCaf*` (nuevas). Lectura: `Gen_BusquedaBodegas` y
`Pos_BusquedaOpcion` (SPs), `Gen_Entidad`, `Inv_TipoMov`, `Gen_Articulo`, `Pro_Formulacion`, `Pos_Opcion`
(LINQ).

**Testing**: `tests/Domain.Tests` (agregado, sin BD); `tests/Features.Tests` con Testcontainers.MsSql
(esquema mínimo de Mix3 con el texto real de los SPs + migraciones) y `WebApplicationFactory`.

**Target Platform**: microservicio ASP.NET Core detrás de Mix4 Core.

**Project Type**: web-service.

**Performance Goals**: cada comando o consulta < 500 ms con la BD local de pruebas; capturar un renglón
< 30 s para el cajero (SC-006, depende de la pantalla).

**Constraints**: fecha de servidor en hora de Guatemala; usuario del token; 5 decimales; nada del cliente
define fecha, usuario ni tipos de movimiento.

**Scale/Scope**: 1 agregado, 5 comandos, 5 consultas, 3 tablas, 2 migraciones.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | `Features/EnsambleCafeteria/<CasoDeUso>/` y `Features/Catalogos/<Consulta>/`: endpoint, request, handler, validador y, en consultas, perfil AutoMapper. Sin `Controllers`. |
| II. DDD ligero | ✅ | Único agregado `EnsambleCafeteria`; constructor privado, fábrica `Crear`, métodos de dominio, sin setters públicos. Validación de opciones dentro del agregado con la `ConfiguracionPlatillo` que le pasa el handler. |
| III. Dominio sin infraestructura | ✅ | El agregado y el puerto `IConfiguracionOpciones` viven en `Domain`; EF mapea el agregado desde `Infrastructure` con `IEntityTypeConfiguration` (backing fields). |
| IV. CQRS | ✅ | `ICommand<T>`/`IQuery<T>` sobre `IRequest<T>` en `Common/Mediator`. Comandos devuelven solo el id; consultas no instancian el agregado. |
| V. AutoMapper solo lectura | ✅ | Perfiles fila → DTO solo en las 5 consultas de `Catalogos`; test `AssertConfigurationIsValid` por perfil. Handlers de comandos sin AutoMapper. |
| VI. Forma vs negocio | ✅ | Validadores: requeridos, rangos, longitudes, cantidad > 0. Reglas (opción por tipo, firma, borrador, destino ≠ origen, opción configurada) en el agregado. |
| VII. Pipelines | ✅ tras cambio | Se crean `LoggingBehavior` y `TransactionBehavior` (solo `ICommand`) y se corrige la firma genérica de `ValidationBehavior`, con un test que prueba que un request inválido devuelve 400 sin llegar al handler; registro en orden Logging → Validation → Transaction. |
| VIII. EF Core | ✅ | `EnsambleCafDbContext` mapea las 3 tablas con `IEntityTypeConfiguration`; modelos de lectura del legado con `ExcludeFromMigrations`; consultas con `AsNoTracking`. Migraciones `EnsambleCaf_Baseline` (vacía) y `EnsambleCaf_CrearTablasDocumento`, historial `__EFMigrationsHistory_EnsambleCaf`. |
| IX. Legado | ✅ | LINQ sobre modelos de lectura de `Gen_Entidad`, `Inv_TipoMov`, `Gen_Articulo`, `Pro_Formulacion`, `Pos_Opcion` (en la lista desde la constitución 3.1.0); SQL en string solo para ejecutar `Gen_BusquedaBodegas` y `Pos_BusquedaOpcion` (`FromSql`). |
| X. 5 decimales | ✅ | Cantidad del renglón como `Cantidad` (001); `decimal(18,5)`. |
| XI. Seguridad | ✅ | Constitución 3.2.0: JWT de Mix4 Core obligatorio en todos los endpoints (= rol). `AutorizacionCafeteria` valida la bodega en `CrearEnsambleCaf` (403 si no está) y carga el documento en los otros 4 comandos (404 si su bodega no está permitida: invisible). Los catálogos globales solo exigen sesión; `ObtenerBodegasUsuario` ya está acotada al usuario. |
| XII. Reloj Guatemala | ✅ tras cambio | Se crea `IRelojGuatemala` en `Common/Time`; `Fecha` y usuario los asigna el handler de creación. |
| XIII. Transacción + UPDLOCK | N/A | No se escriben existencias. |
| XIV. Test-first | ✅ | Tests de dominio en rojo antes del agregado (incluye ítems del 1052); un test de integración por comando y consulta con Testcontainers. |
| XV. Analyze | N/A | — |
| Stack | ✅ | JwtBearer 10.0.14 y Mvc.Testing 10.0.14 instalados y aprobados en la constitución 3.1.0; Testcontainers.MsSql 4.16.0. AutoMapper 14.0.0 se mantiene por decisión explícita con el riesgo NU1903 registrado. |

**Resultado**: pasa con las justificaciones de Complexity Tracking. **Re-check post-diseño**: pasa.

## Project Structure

### Documentation (this feature)

```text
specs/002-captura-documento-consumo/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/api.md
└── checklists/requirements.md
```

### Source Code (repository root)

```text
Domain/
├── Ensamble/Documento/
│   ├── EnsambleCafeteria.cs        # agregado raíz
│   ├── Renglon.cs                  # entidad
│   ├── OpcionElegida.cs · FirmaRenglon.cs · Observacion.cs · Motivo.cs · BodegaDestino.cs
│   ├── EstadoDocumento.cs · ConfiguracionPlatillo.cs
└── Puertos/IConfiguracionOpciones.cs
Common/
├── Mediator/ ICommand.cs · IQuery.cs
├── Pipelines/ LoggingBehavior.cs · ValidationBehavior.cs (corregido) · TransactionBehavior.cs
├── Exceptions/ AccesoDenegadoException.cs · NoEncontradoException.cs · GlobalExceptionHandler.cs (403/404)
├── Security/ IUsuarioActual.cs · UsuarioActual.cs (claims JWT) · AutorizacionCafeteria.cs · SeguridadExtensions.cs
└── Time/ IRelojGuatemala.cs · RelojGuatemala.cs
Features/
├── EnsambleCafeteria/
│   ├── CrearEnsambleCaf/ (Endpoint, Command, Handler, Validator)
│   ├── CambiarEncabezado/ · AgregarRenglon/ · EditarRenglon/ · EliminarRenglon/
└── Catalogos/
    ├── ObtenerBodegasUsuario/ · ObtenerBodegasDestino/ · ObtenerMotivos/
    ├── ObtenerPlatosFuertes/ · ObtenerOpcionesPlatillo/   (Endpoint, Query, Handler, [Validator], Perfil)
Infrastructure/
├── Persistence/
│   ├── EnsambleCafDbContext.cs (+ DbSet<EnsambleCafeteria>)
│   ├── Configuraciones/ EnsambleCafeteriaConfiguration.cs · RenglonConfiguration.cs
│   └── Migraciones/ EnsambleCaf_Baseline · EnsambleCaf_CrearTablasDocumento
└── Legado/
    ├── ConfiguracionOpcionesLegado.cs   (IConfiguracionOpciones con Pos_BusquedaOpcion)
    ├── Modelos/ + EntidadLegado, TipoMovLegado, OpcionPosLegado, BodegaUsuarioFila, TipoOpcionFila, OpcionFila
    └── Configuraciones/ (ExcludeFromMigrations / HasNoKey().ToView(null))
tests/
├── Domain.Tests/EnsambleCafeteria/ (invariantes y 1052)
└── Features.Tests/
    ├── Infraestructura/ BaseDatosFixture.cs (Testcontainers) · ApiFactory.cs · TokenPruebas.cs
    ├── Esquema/mix3-minimo.sql          (tablas mínimas + texto real de los 2 SPs)
    ├── EnsambleCafeteria/  (1 test por comando, incluidos rechazos)
    ├── Catalogos/          (1 test por consulta)
    └── Perfiles/ PerfilesAutoMapperTests.cs · Validadores/ (TestValidate)
```

**Structure Decision**: slices por caso de uso en el proyecto web; dominio en `Domain/`; persistencia y
legado en `Infrastructure/`. Se mantiene `Infrastructure/Legado` por la constitución; su renombre quedó
diferido por el usuario.

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| SQL en string para `Gen_BusquedaBodegas` y `Pos_BusquedaOpcion` | Son SPs; el principio IX los permite con `FromSql`. Usar el mismo SP para mostrar y validar opciones evita divergencias. | Reescribir en LINQ duplicaría lógica legada. |
| Historial de migraciones propio | `MIXJulio` ya tiene `__EFMigrationsHistory` de Mix4 Core (EF 10.0.8). | Compartirlo mezclaría migraciones de dos aplicaciones. |
| AutoMapper 14.0.0 con aviso de seguridad alto | Decisión explícita del usuario; uso limitado al mapeo de lectura. | Subir de versión implica licencia comercial desde v15. |
