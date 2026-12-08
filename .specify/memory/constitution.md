<!--
Sync Impact Report
- Version change: 4.0.0 → 4.1.0 (MINOR: IX suma Gen_CategoriaArticulo de solo lectura para abastecimiento desde panadería hermana)
  - IX: se suma `Gen_CategoriaArticulo` (solo `IdCategoriaArticulo`, `IdPadre`, `uuid` y `Debaja`, lectura `AsNoTracking`)
    para identificar las materias primas cubiertas por traslado automático desde la panadería hermana.
- Cambio anterior 3.7.1 → 4.0.0 (MAJOR: XI retira la auto-aplicación en segundo plano y redefine el rol de historial)
  - XI: se retira la excepción de auto-aplicación en segundo plano (`AutoAplicacionWorker` eliminado). El rol
    `INV_ensamblePos.validar` (comparado *case-insensitive* en el servidor) consulta en solo lectura el historial
    de ensambles `Completado` y `Aplicado` cuyas bodegas destino estén asignadas al usuario y dentro de
    `Destinos:TiposEntidad`/`Destinos:Entidades`. El acceso a la pantalla en el frontend lo dan
    `INV_ensamblePos.vista` (operación / Ensambles) y/o `INV_ensamblePos.validar` (solo lectura / Historial).
  - VIII: corrección menor del nombre residual `EnsambleCafeteria` → `EnsamblePos`.
  - Artefactos sincronizados: `docs/Ensamble_de_Combos_POS.md`, `specs/014-flujo-operario-historial-y-ajustes` (`spec.md`, `plan.md`, `tasks.md`).
- Cambio anterior 3.7.0 → 3.7.1 (PATCH: XI suma la excepción de comandos internos del sistema)
  - XI: un comando sin endpoint HTTP que solo ejecuta el servicio en segundo plano no exige sesión de
    Mix4 Core; opera a nombre de `EnsamblePos:UsuarioSistema` y valida las mismas reglas de negocio, bodega
    y estado que la operación equivalente de un usuario. «aceptarlos» → «validarlos» en la regla de revisión.
  - Secciones añadidas o eliminadas: ninguna. Plantillas dependientes: sin cambios. TODOs diferidos: ninguno.
  - Artefactos a sincronizar: specs/013-revision-destino-ensamble/plan.md (quitar «enmienda pendiente» del
    encabezado del Constitution Check y de la fila XI).
- Cambio anterior 3.6.2 → 3.7.0 (MINOR: XI valida la bodega según el rol)
  - XI: la cafetería opera por la bodega de origen (el destino no necesita estar asignado); el revisor
    (rol `INV_ensamblePos.Validar`) opera por la bodega destino asignada, solo sobre EnsamblePOS En revisión
    y por los endpoints de revisión, en solo lectura más aceptar o rechazar. Lo que queda fuera de las
    bodegas del rol es invisible («no encontrado»). El rol de revisión se valida en el servidor; la pantalla
    usa `INV_ensamblePos.vista` (reemplaza a `OrdenPago`), validado por el front.
  - Secciones añadidas o eliminadas: ninguna. Plantillas dependientes: sin cambios.
  - Artefactos a sincronizar: specs/013-revision-destino-ensamble/plan.md (XI pasa a OK y sale de Complexity
    Tracking). TODOs diferidos: ninguno.
- Cambio anterior 3.6.1 → 3.6.2 (PATCH: retira la nota de transición de IX)
  - La feature 008 movió el código a `Infrastructure/Persistence`; `Infrastructure/Legado` ya no existe
    (verificado el 2026-10-28). Ninguna regla cambia. Plantillas: sin cambios. TODOs: ninguno.
- Cambio anterior 3.6.0 → 3.6.1 (PATCH: solo nombres, ninguna regla cambia)
  - «Legado Mix3» → «tablas compartidas de MIX3»; carpeta `Infrastructure/Legado` → `Infrastructure/Persistence`.
  - «documento de consumo» → «EnsamblePOS»; agregado `EnsambleCafeteria` → `EnsamblePos`.
  - Principios renombrados: VIII «…Modelos de Lectura del Legado» → «…Modelos de Tablas Compartidas»;
    IX «Legado Mix3 Aislado e Inmutable» → «Tablas Compartidas de MIX3 Aisladas e Inmutables».
  - Lista de tablas, reglas de lectura/escritura, SPs y LINQ: sin cambios.
  - Transición en IX: `Infrastructure/Legado` cuenta como `Infrastructure/Persistence` hasta completar la 008
    (el código se renombra ahí).
  - Artefactos a sincronizar: specs/008-renombrar-ensamblepos (plan). Plantillas: sin cambios. TODOs: quitar la
    nota de transición al cerrar la 008.
- Cambio anterior 3.5.0 → 3.6.0 (MINOR: IX suma `Gen_Multiplos` y `Gen_UnidadMedida` de solo lectura)
  - Para mostrar la unidad por defecto del artículo (`Gen_Multiplos` tipo 1 → `Gen_UnidadMedida.Nombre`) en la
    vista previa y en las materias primas descargadas (feature 007). Solo las columnas listadas; LINQ y
    `AsNoTracking`; sin SQL en string; excluidas de migraciones.
  - Artefactos a sincronizar: specs/007-unidad-codigo-articulo (plan: el gate IX pasa a ✅).
  - Plantillas dependientes: sin cambios. TODOs diferidos: ninguno.
- Cambio anterior 3.4.0 → 3.5.0 (MINOR: precisa IX y V para lecturas)
  - IX: los modelos legados se mapean en `Infrastructure/Legado`; escrituras y SPs viven ahí; los slices
    de consulta pueden leer esos modelos con LINQ y `AsNoTracking` (como ya hacían los catálogos de la 002).
    El gate de calidad se ajusta igual.
  - V: AutoMapper también puede mapear en memoria filas de lectura (`AsNoTracking`) a DTO.
- Cambio anterior 3.3.2 → 3.4.0 (MINOR: IX suma `aspnet_Users` de solo lectura para el nombre de usuario de
  Mix3 en el listado de la feature 005)
- Cambio anterior 3.3.1 → 3.3.2 (PATCH: aclara el alcance de `AsNoTracking` en VIII)
  - VIII: `AsNoTracking` aplica a consultas y lecturas; los comandos pueden cargar el agregado con
    seguimiento cuando la actualización o la concurrencia lo requieran.
  - Artefactos a sincronizar: ninguno (el plan de la 004 ya carga el agregado rastreado).
- Cambio anterior 3.3.0 → 3.3.1 (PATCH: IX ya no lista `Pro_PedidoMovInventario`; el microservicio no registra pedidos)
- Cambio anterior 3.2.1 → 3.3.0 (MINOR: amplía el principio VIII)
  - VIII: las 5 tablas legadas que escribe la aplicación del documento (feature 004) pueden mapearse
    como modelos de escritura en `Infrastructure/Legado`, excluidos de migraciones; escritura con EF Core
    (`Add`, `SaveChanges`, `ExecuteUpdate`), sin SQL en string. IX sin cambios.
  - Artefactos a sincronizar: specs/004-aplicar-documento-consumo (plan).
- Cambio anterior 3.2.0 → 3.2.1 (PATCH: aclara el alcance de la prohibición de `SqlConnection`)
  - Stack: la prohibición de Dapper y `SqlConnection` aplica al código de producción; los proyectos de
    pruebas pueden usar `SqlConnection` (esquema, siembra y verificación).
- Cambio anterior 3.1.0 → 3.2.0 (MINOR: precisa el alcance del principio XI)
  - XI: rol (sesión) en toda operación; bodega en operaciones sobre una bodega o un documento; documentos
    de bodegas no permitidas son invisibles; catálogos globales solo exigen sesión.
- Cambio anterior 3.0.0 → 3.1.0 (MINOR: amplía la lista de objetos legados y el stack aprobado)
  - IX: se suman Gen_Entidad, Gen_TipoEntidad, Gen_empresa, Sis_UsuarioEntidades, Inv_TipoMov,
    Pos_Opcion y Pos_OpcionTipo (feature 002).
  - Stack: se aprueban JwtBearer 10.0.14 y Mvc.Testing 10.0.14; AutoMapper queda en 14.0.0 con el riesgo
    NU1903 registrado.
- Cambio anterior 2.0.0 → 3.0.0 (MAJOR: redefine cómo se accede al legado)
- Principios modificados:
  - VIII. EF Core Propio para Tablas Pro_EnsambleCaf* → VIII. EF Core para Tablas Propias y Modelos
    de Lectura del Legado: permite mapear tablas legadas como modelos de solo lectura en
    `Infrastructure/Legado`, excluidos de migraciones y nunca como entidades de dominio.
  - IX. Legado Mix3: «SQL crudo de EF Core» → EF Core con LINQ; SQL en string solo para ejecutar SPs
    y para lecturas con `UPDLOCK, HOLDLOCK` (XIII). Se suman `Pro_Formulacion`, `Gen_Articulo`
    a la lista de objetos legados.
- Secciones añadidas / eliminadas: ninguna
- Artefactos a sincronizar: specs/001-calculo-materias-primas (research R9/R12, plan, tasks fase 7).
- Plantillas dependientes: sin cambios (leen la constitución en tiempo de ejecución).
- TODOs diferidos: ninguno.
-->

# Mix4 Product Assembly Service Constitution

Backend .NET 10 del módulo "EnsamblePOS" sobre la base de datos de MIX3
Mix3 (SQL Server).

**Documento de referencia**: `docs/Ensamble_de_Combos_POS.md`. Si una spec, un plan o una tarea
contradice ese documento, el documento prevalece.

## Core Principles

### I. Vertical Slice por Caso de Uso

- Cada caso de uso vive en `Features/<Area>/<CasoDeUso>/` y contiene: endpoint (Minimal API),
  request de MediatR, handler, validador de FluentValidation y, si aplica, perfil de AutoMapper.
- MUST NOT existir carpeta `Controllers` ni clases que hereden de `ControllerBase`.

**Rationale**: todo lo que cambia junto vive junto; un caso de uso se revisa y se borra como unidad.

### II. DDD Ligero con Agregado Único

- El único agregado es `EnsamblePos` (el EnsamblePOS; hasta la feature 008 su clase se llama `EnsambleCafeteria`). Sus invariantes MUST vivir y validarse dentro del
  agregado; ningún handler, endpoint ni validador puede dejarlo en un estado inválido.
- El cálculo de ensamble es el servicio de dominio puro `CalculadoraEnsamble`: sin E/S, sin estado
  mutable compartido, determinista para las mismas entradas.

### III. Dominio Libre de Infraestructura

- El proyecto de dominio MUST NOT referenciar EF Core, MediatR, AutoMapper ni FluentValidation.
  Verificable por referencias de proyecto y `using` prohibidos.

### IV. CQRS Ligero con MediatR

- Los comandos implementan `ICommand<T>` y las consultas `IQuery<T>`, ambos sobre `IRequest<T>`.
- Los comandos MUST pasar por el agregado y devolver solo el id o un resultado.
- Las consultas MUST NOT instanciar el agregado.

### V. AutoMapper Solo en el Lado de Lectura

- Usos permitidos: proyección de EF Core a DTO con `ProjectTo`, mapeo de filas de SPs a DTO y mapeo en
  memoria (`IMapper.Map`) de filas de lectura obtenidas con `AsNoTracking` a DTO.
- MUST NOT usarse AutoMapper para crear o modificar el agregado ni ninguna entidad de dominio.
- Cada perfil MUST tener un test que ejecute `AssertConfigurationIsValid`.

### VI. Validación de Forma vs. Reglas de Negocio

- FluentValidation valida exclusivamente la forma del request (requeridos, rangos, formatos)
  mediante un pipeline behavior de MediatR.
- Las reglas de negocio MUST validarse en el agregado o en servicios de dominio, nunca en el
  validador.

### VII. Pipeline Behaviors Ordenados

- Los behaviors viven en `Common/Pipelines` y se registran en este orden exacto:
  Logging → Validation → Transaction.
- Transaction MUST aplicarse solo a requests que implementen `ICommand<T>`.

### VIII. EF Core para Tablas Propias y Modelos de Tablas Compartidas

- Un `DbContext` propio mapea las tablas nuevas `Pro_EnsambleCaf`, `Pro_EnsambleCafDetalle` y
  `Pro_EnsambleCafDetalleOpcion`, con `IEntityTypeConfiguration` por entidad y migraciones de EF Core.
- Las tablas compartidas de MIX3 que se leen MAY mapearse en ese mismo `DbContext` como modelos de solo lectura
  (clases en `Infrastructure/Persistence`, solo las columnas usadas), con `ExcludeFromMigrations`.
  MUST NOT migrarse, modificarse por migración ni usarse como entidades de dominio.
- Las tablas compartidas de MIX3 que el módulo escribe al aplicar un EnsamblePOS (`Inv_Movimiento`,
  `Inv_MovimientoDetalle`, `Inv_Existencias`, `Inv_BitacoraExistenciasNegativas` y `Pro_Ensamble`) MAY
  mapearse como modelos de escritura en `Infrastructure/Persistence`, con las mismas reglas: solo columnas
  usadas, `ExcludeFromMigrations`, nunca entidades de dominio. Se escriben con EF Core (`Add` +
  `SaveChanges`, `ExecuteUpdate` en LINQ) dentro de la transacción del comando; los triggers existentes
  se declaran con `HasTrigger`.
- Toda consulta y toda lectura MUST usar `AsNoTracking`. Un comando MAY cargar el agregado
  `EnsamblePos` con seguimiento de cambios cuando la actualización o el control de concurrencia lo
  requieran (por ejemplo, `Estado` del EnsamblePOS al aplicar); los modelos de tablas compartidas se leen siempre sin
  seguimiento.

### IX. Tablas Compartidas de MIX3 Aisladas e Inmutables

- `Inv_Movimiento`, `Inv_MovimientoDetalle`, `Inv_Existencias`, `Inv_BitacoraExistenciasNegativas`,
  `Pro_Ensamble`, `Pro_Formulacion`, `Gen_Articulo`, `Gen_Entidad`,
  `Gen_TipoEntidad`, `Gen_empresa`, `Sis_UsuarioEntidades`, `Inv_TipoMov`, `Pos_Opcion`,
  `Pos_OpcionTipo`, `aspnet_Users` (solo `UserId` y `UserName`, lectura), `Gen_Multiplos` (solo
  `IdArticulo`, `IdUnidadMedida` e `IdTipoMultiplo`, lectura), `Gen_UnidadMedida` (solo `IdUnidadMedida` y
  `Nombre`, lectura), `Gen_CategoriaArticulo` (solo `IdCategoriaArticulo`, `IdPadre`, `uuid` y `Debaja`, lectura),
  `Pro_ObtenerFormulacion`, `Pos_BusquedaOpcion` y `Gen_BusquedaBodegas` se mapean solo en
  `Infrastructure/Persistence` y se acceden con EF Core dentro de la misma transacción del `DbContext`. Las
  escrituras y las llamadas a SPs MUST vivir en `Infrastructure/Persistence`; los slices de consulta (`IQuery`)
  MAY leer esos modelos directamente con LINQ y `AsNoTracking`, sin escribir.
- Las consultas MUST escribirse con LINQ (sintaxis de métodos o de consulta) sobre los modelos de
  lectura. SQL en string (`FromSql`, `SqlQuery`, `ExecuteSql`, siempre interpolado y parametrizado)
  solo se permite donde EF no tiene alternativa: ejecutar SPs y leer con `UPDLOCK, HOLDLOCK`
  (principio XIII). Cada uso se justifica en el plan.
- MUST NOT modificarse SPs ni tablas existentes de Mix3. Las tablas `Pro_EnsambleCaf*` son nuevas
  y propias del módulo (principio VIII), no tablas compartidas, aunque compartan el prefijo `Pro_`.
- El escalado por rendimiento y la conversión de unidades los resuelve `Pro_ObtenerFormulacion`;
  el dominio MUST NOT reimplementarlos.

**Rationale**: Mix3 sigue en producción; cualquier cambio en su esquema rompe otros sistemas, y
duplicar su lógica de formulación produce divergencias de cantidades.

### X. Regla de 5 Decimales

- Cantidades, costos, precios, montos y totales MUST representarse como `decimal`, nunca `double`
  ni `float`.
- Todo valor calculado MUST redondearse a 5 decimales en cada paso con
  `MidpointRounding.AwayFromZero`, equivalente a `ROUND` de SQL Server.
- Existe un único helper de redondeo en el dominio; MUST NOT usarse `Math.Round` sin modo
  explícito ni fuera de ese helper.

**Rationale**: los resultados deben coincidir al decimal con lo que Mix3 calcula y guarda.

### XI. Seguridad en el Servidor

- El rol (sesión válida emitida por Mix4 Core) MUST validarse en el servidor en cada comando y cada
  consulta.
- La bodega MUST validarse en el servidor en cada operación sobre una bodega o sobre un EnsamblePOS. La
  bodega que se valida depende del rol de quien opera:
  - Cafetería (crea, edita, completa y aplica): la bodega recibida o la bodega de origen del EnsamblePOS
    MUST estar entre sus bodegas permitidas (`Origen:TiposEntidad`). El destino no necesita estar asignado
    a ese usuario.
  - Consulta de historial (rol `INV_ensamblePos.validar`, comparado *case-insensitive* en servidor): el destino
    del EnsamblePOS MUST estar entre sus bodegas destino asignadas **y** permitidas por
    `Destinos:TiposEntidad`/`Destinos:Entidades`. Solo por los endpoints de historial, solo sobre EnsamblePOS
    `Completado` o `Aplicado`, y siempre en solo lectura; nunca para crear, editar ni aplicar.
- Un EnsamblePOS fuera de las bodegas que le corresponden al usuario según su rol es invisible para él
  (se responde «no encontrado»).
- El rol de historial (`EnsamblePos:RolRevision`, por defecto `INV_ensamblePos.validar` en configuración) MUST
  validarse en el servidor en cada consulta de historial. El acceso a la pantalla lo validan en el front los roles
  `INV_ensamblePos.vista` (pestaña **Ensambles**) y `INV_ensamblePos.validar` (pestaña **Historial**).
- Los catálogos globales que no dependen de una bodega (destinos, motivos, platos fuertes, opciones)
  solo exigen sesión válida.
- Nada que envíe el cliente se considera autorizado por sí mismo.

### XII. Reloj de Guatemala y Datos de Servidor

- Toda fecha MUST obtenerse del reloj de Guatemala expuesto en `Common/Time`; prohibido
  `DateTime.Now`/`UtcNow` directo fuera de esa abstracción.
- Fecha y usuario MUST NOT provenir del cliente.

### XIII. Transacción Única con Bloqueo de Existencias

- Toda escritura que afecte existencias MUST ocurrir en una sola transacción y leer las filas de
  existencias con `UPDLOCK, HOLDLOCK`.

**Rationale**: evita existencias negativas y condiciones de carrera entre cajas POS concurrentes.

### XIV. Test-First con Números del Documento (NON-NEGOTIABLE)

- `tests/Domain.Tests`: xUnit, Shouldly, NSubstitute, sin base de datos.
- `tests/Features.Tests`: Testcontainers.MsSql contra una base de datos real.
- Ninguna regla de cálculo se implementa sin un test que la reproduzca con los números exactos de
  `docs/Ensamble_de_Combos_POS.md`. El test MUST existir y fallar antes de la implementación.

### XV. Análisis de Solo Lectura

- `/speckit-analyze` MUST limitarse a reportar; nunca modifica archivos.
- Las correcciones se hacen re-ejecutando `/speckit-clarify`, `/speckit-plan` o `/speckit-tasks`.

## Stack Tecnológico y Restricciones

- Plataforma: .NET 10 (`net10.0`), SQL Server (BD de MIX3).
- Dependencias aprobadas:
  - Microsoft.EntityFrameworkCore.SqlServer 10.0.14 y Microsoft.EntityFrameworkCore.Design 10.0.14
    (versiones alineadas, MUST coincidir).
  - MediatR 14.2.0 con licencia Community registrada; la llave se lee de configuración y MUST NOT
    aparecer en código.
  - FluentValidation 12.2.0 + FluentValidation.DependencyInjectionExtensions 12.2.0.
  - AutoMapper 14.0.0.
  - Microsoft.AspNetCore.Authentication.JwtBearer 10.0.14: validar el JWT emitido por Mix4 Core (MIT).
  - Tests: xUnit, Shouldly, NSubstitute, Testcontainers.MsSql y Microsoft.AspNetCore.Mvc.Testing 10.0.14
    (pruebas de endpoints, MIT).
  - AutoMapper se mantiene en 14.0.0 por decisión explícita, pese al aviso NU1903
    (GHSA-rvv3-g6hj-g44x); su uso se limita al mapeo de lectura (principio V).
- MUST NOT usarse Dapper ni `SqlConnection` directo en el código de producción. Los proyectos de
  pruebas MAY usar `SqlConnection` para cargar el esquema y sembrar o verificar datos. El código C# incluido en el documento de
  referencia es referencia de reglas, no de implementación.
- No se agregan dependencias sin justificar por escrito el requerimiento que resuelven y su
  licencia.

## Flujo de Desarrollo y Quality Gates

- Cada plan (`/speckit-plan`) MUST incluir un "Constitution Check" contra los principios I–XV y
  verificar consistencia con `docs/Ensamble_de_Combos_POS.md` antes de generar tareas.
- Orden de trabajo por caso de uso: test de dominio (rojo) → agregado/servicio de dominio →
  slice (request, validador, handler, endpoint) → test de feature con Testcontainers.
- Gates para integrar un cambio:
  - Compila sin advertencias nuevas y todas las suites de test pasan.
  - Todo perfil de AutoMapper tiene su test `AssertConfigurationIsValid`.
  - Ninguna referencia prohibida en el dominio (III), ninguna escritura ni llamada a SP de tablas compartidas
    fuera de `Infrastructure/Persistence` (IX) y ningún `Math.Round` fuera del helper (X).
  - Versiones de paquetes conforme a la sección de stack.

## Governance

- Esta constitución prevalece sobre cualquier otra práctica del repositorio; en reglas de negocio,
  `docs/Ensamble_de_Combos_POS.md` prevalece sobre specs, planes y tareas.
- Enmiendas: se proponen por escrito con el principio afectado, la motivación y el plan de
  migración del código existente; se aplican con `/speckit-constitution`.
- Versionado semántico: MAJOR para eliminar o redefinir principios de forma incompatible; MINOR
  para añadir principios o ampliar material; PATCH para aclaraciones de redacción.
- Toda revisión de código MUST verificar cumplimiento; cualquier excepción se documenta en la
  sección "Complexity Tracking" del plan correspondiente con su justificación.

**Version**: 4.1.0 | **Ratified**: 2026-10-26 | **Last Amended**: 2026-12-08
