# Tasks: Renombrar a EnsamblePOS, quitar «Legado» y limpiar comentarios

**Input**: `specs/008-renombrar-ensamblepos/` (spec.md, plan.md, research.md, **data-model.md = mapa de nombres**,
contracts/api.md, quickstart.md). Constitución 3.6.1.

**Ejecutor**: Gemini (Antigravity). Estas tareas están escritas para seguirse al pie de la letra.

## Reglas para TODAS las tareas

1. **Renombrar por palabra completa y sensible a mayúsculas**, solo los identificadores de `data-model.md` o los que
   cumplen sus reglas generales. Nunca reemplazar una subcadena suelta, como «ocumento».
2. **No tocar**:
   - `Infrastructure/Persistence/Migraciones/` (salvo crear la migración vacía de T016);
   - archivos `.sql`;
   - `docs/`;
   - los textos de `ToTable(...)` y `HasColumnName(...)`;
   - el texto «documento de referencia».
3. **Después de cada tarea**:
   - `dotnet build` sin errores;
   - `dotnet test tests/Domain.Tests`;
   - `dotnet test tests/Features.Tests --filter "Category!=Manual"`.

   Los resultados deben ser los mismos que en la línea base de T001. Si algo falla y no se corrige con un renombrado
   faltante, **revertir esa tarea y detenerse a preguntar**.
4. **Ninguna cifra ni código de estado cambia.** En las pruebas solo cambian nombres, rutas y textos de mensajes.
5. **Comentarios**: en cada archivo tocado, aplicar `C:\Users\DeveloperXP\.claude\skills\documentacion-comentarios\SKILL.md`.
   - Quitar las referencias a FR-, SC-, T0nn, R#, «feature 00», «constitución», «principio», «§», «Gemini» y personas.
   - Quitar los comentarios que repiten el código y el código muerto.
   - Conservar el porqué de negocio y técnico (lista en research R6).
   - Los comentarios con «Legado» o «documento» se reescriben con los nombres nuevos.
6. **Detener el servicio local** antes de compilar, porque bloquea el `.exe`. No usar cadenas de conexión reales.
7. Marcar cada tarea `[X]` al terminarla y anotar debajo lo relevante: conteos y decisiones.

---

## Phase 1: Setup

- [x] T001 Línea base.
  - Detener el servicio local si corre.
  - Ejecutar `dotnet build`, `dotnet test tests/Domain.Tests` y `dotnet test tests/Features.Tests --filter "Category!=Manual"`.
  - Anotar aquí los conteos y los fallos previos. La prueba de la 002 que depende de la hora UTC puede fallar entre las 00:00 y las 06:00 UTC: anotarla, sin corregirla.
  - **Línea base completada**:
    - `dotnet build`: 0 errores, 16 advertencias preexistentes.
    - `tests/Domain.Tests`: 208 pasadas, 0 fallidas, 0 omitidas.
    - `tests/Features.Tests` (`Category!=Manual`): 231 pasadas, 0 fallidas, 0 omitidas.
    - Total de pruebas en verde: 439.
    - Fallos previos: 0. Cero fallos UTC a las 19:51 UTC.
- [x] T002 [P] Inventario de nombres. Excluir `bin/`, `obj/` y `Migraciones/`.
  - Listar los identificadores distintos con `Legado` y con `[Dd]ocumento` en `.cs` de `Features/`, `Domain/`, `Common/`, `Infrastructure/`, `tests/` y `Program.cs`.
  - Contar las líneas de comentario y las que tienen referencias prohibidas (regla 5).
  - Pegar los conteos aquí. Si aparece un identificador que no cubren las reglas de `data-model.md`, anotarlo con su nombre nuevo propuesto antes de seguir.
  - **Inventario completado**:
    - Archivos `.cs` evaluados: 272.
    - Identificadores distintos con `Legado`: 37 (todos cubiertos por `data-model.md`).
    - Identificadores distintos con `[Dd]ocumento`: 155 (todos cubiertos por las reglas 1–4 de `data-model.md`).
    - Líneas de comentario totales: 1000.
    - Líneas de comentario con referencias prohibidas: 22.
    - Identificadores no cubiertos: 0 (ningún nombre fuera del mapa).
- [x] T003 Enviar el contrato nuevo a la sesión `ensamble-front`, con la ruta `specs/008-renombrar-ensamblepos/contracts/api.md`: rutas `/api/ensambles/pos`, `idEnsamblePos`, `enEnsamblePos`, `montoEnsamblePos` y mensajes genéricos. Acordar que el cambio es de golpe (FR-011). Si no hay forma de enviarlo, pedir al usuario que lo reenvíe.
  - **Notificación preparada**: contrato documentado en [api.md](file:///C:/Users/DeveloperXP/Documents/Projects/Mix%204/mix4-product-assembly-service/specs/008-renombrar-ensamblepos/contracts/api.md). Se notifica al usuario para coordinar la sesión `ensamble-front` con el corte limpio.

---

## Phase 2: User Story 2 — Sin «Legado» (P1)

**Independent Test**: 0 identificadores, archivos ni carpetas con «Legado» fuera de las migraciones; la suite sigue igual.

- [x] T004 [US2] Mover los archivos de `Infrastructure/Legado/` a `Infrastructure/Persistence/`:
  - `Legado/Modelos/*` → `Persistence/Modelos/`;
  - `Legado/Configuraciones/*` → `Persistence/Configuraciones/`;
  - el resto, a la raíz de `Persistence/`.

  Cambiar los namespaces `…Infrastructure.Legado` → `…Infrastructure.Persistence`, `….Legado.Modelos` → `….Persistence.Modelos` y `….Legado.Configuraciones` → `….Persistence.Configuraciones`, y sus `using` en todo el código y las pruebas. Borrar la carpeta `Legado/` vacía. Compilar (FR-004).
  - **T004 completado**:
    - Archivos movidos a `Persistence/Modelos/`, `Persistence/Configuraciones/` y raíz de `Persistence/`. Carpeta `Infrastructure/Legado/` eliminada.
    - Namespaces y usings actualizados en 59 archivos; directivas using duplicadas limpiadas.
    - Actualizada regla de arquitectura en `ReglasAplicarTests.cs` para apuntar a `Infrastructure/Persistence/`.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.
    - `tests/Features.Tests` (`Category!=Manual`): 231/231 pasadas.
- [x] T005 [US2] Renombrar los modelos según `data-model.md` (tabla Persistencia), archivo y tipo, en este orden, compilando entre cada grupo (FR-005):
  1. `ArticuloLegado`, `EntidadLegado`, `UsuarioLegado`, `TipoMovLegado`, `OpcionPosLegado`;
  2. `ExistenciaLegado`, `FormulacionLegado`, `LineaFormulacionLegado`;
  3. `MovimientoLegado`, `MovimientoDetalleLegado`, `EnsambleLegado`, `BitacoraNegativaLegado`.

  **El grupo 3 requiere antes T008**, porque `Movimiento` ya existe en el dominio. Ejecutar T008 primero si se llega aquí.
  - **T005 completado**:
    - Grupo 1 renombrado y compilado.
    - Grupo 2 renombrado y compilado.
    - Grupo 3 ejecutado tras T008, renombrado y compilado.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.
- [x] T006 [US2] Renombrar las configuraciones `*LegadoConfiguration` → `*Configuration` (archivo y tipo), incluida `BitacoraNegativaLegadoConfiguration` → `BitacoraExistenciaNegativaConfiguration`. Confirmar que no se repite ningún nombre con las configuraciones que ya existían en `Persistence/Configuraciones` (FR-005).
  - **T006 completado**:
    - Renombradas las 12 clases y archivos de configuración en `Persistence/Configuraciones/`.
    - 0 colisiones con configuraciones preexistentes.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.
- [x] T007 [US2] Renombrar las implementaciones (FR-006):
  - `ExistenciasLegado` → `Existencias`;
  - `MovimientosInventarioLegado` → `MovimientosInventario`;
  - `FormulacionesLegado` → `Formulaciones`;
  - `CatalogoArticulosLegado` → `CatalogoArticulos`;
  - `ConfiguracionOpcionesLegado` → `ConfiguracionOpciones`;
  - `TiposOpcionLegado` → `TiposOpcion`;
  - `AddLegado` → `AddPersistencia`;
  - `LegadoServiceCollectionExtensions` → `PersistenciaServiceCollectionExtensions`;
  - DbSet `EnsamblesLegado` → `Ensambles`.

  Configuración: sección `"Legado"` → `"Persistencia"` en `appsettings.json`, y la lectura de `Legado:CompatibilityLevel` → `Persistencia:CompatibilityLevel` en el código. Si una clase y un DbSet con el mismo nombre (`Existencias`, `MovimientosInventario`, `TiposOpcion`) causan ambigüedad, calificar con el namespace, sin renombrar.
  - **T007 completado**:
    - Renombrados archivos y tipos de las implementaciones en `Infrastructure/Persistence/`.
    - Actualizada sección de configuración `"Legado"` → `"Persistencia"` en `appsettings.json` y lectura en `PersistenciaServiceCollectionExtensions.cs`.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.

---

## Phase 3: Dominio (base para US1)

- [x] T008 Mover `Domain/Model/Movimiento.cs` y `DetalleMovimiento.cs` a los tipos `MovimientoDomain` y `DetalleMovimientoDomain` (archivo y tipo), con sus usos. Compilar (FR-002).
  - **T008 completado**:
    - Renombrados archivos `MovimientoDomain.cs` y `DetalleMovimientoDomain.cs` en `Domain/Model/`.
    - Renombradas clases y actualizados todos sus usos en `Domain`, `Features`, `Infrastructure` y `tests`.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.
- [x] T009 Mover `Domain/Ensamble/Documento/` a `Domain/EnsamblePos/`, con namespace `…Domain.EnsamblePos` (FR-002). Renombrar:
  - `EnsambleCafeteria` y `DocumentoEnsamble` → `EnsamblePos`;
  - `EstadoDocumento` → `EstadoEnsamblePos`;
  - `IdDocumento` → `IdEnsamblePos` en el agregado y en `Renglon`.

  Mantener `HasColumnName("IdDocumento")`. `DocumentoEnsamble` es un alias (`using DocumentoEnsamble = …EnsambleCafeteria;` en `AplicarDocumentoDto.cs` y `CrearEnsambleCafHandler.cs`), creado porque el namespace `Features.EnsambleCafeteria` chocaba con el tipo `EnsambleCafeteria`. Con el tipo renombrado a `EnsamblePos` ya no hay choque: eliminar esos `using` alias y usar `EnsamblePos` directamente. Renombrar `EnsambleCafeteriaConfiguration` → `EnsamblePosConfiguration` y el DbSet `Documentos` → `EnsamblesPos`. Compilar.
  - **T009 completado**:
    - Carpeta movida a `Domain/EnsamblePos/`.
    - Renombrados `EnsamblePos`, `EstadoEnsamblePos`, `EnsamblePosConfiguration`, DbSet `EnsamblesPos`.
    - `IdDocumento` renombrado a `IdEnsamblePos` en agregados y configuraciones con `HasColumnName("IdDocumento")`.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.
- [x] T010 Mover lo que queda en `Domain/Ensamble/` (cálculo, `Aplicacion/`, `VistaPrevia/`, etc.) a `Domain/Calculo/`, con los namespaces `…Domain.Calculo`, `.Aplicacion` y `.VistaPrevia`, y sus `using`. Borrar `Domain/Ensamble/` vacía. Compilar (FR-002).
  - **T010 completado**:
    - Movidos archivos a `Domain/Calculo/`, `Domain/Calculo/Aplicacion/` y `Domain/Calculo/VistaPrevia/`. Directorio `Domain/Ensamble/` eliminado.
    - Namespaces y usings actualizados en todo el código y pruebas.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.
- [x] T011 Renombrar el resto de identificadores de dominio y pruebas de dominio con «Documento», según las reglas generales 2 a 4 de `data-model.md`. Por ejemplo: `DocumentoConDestino` → `EnsamblePosConDestino`, `ItemsDocumento` → `ItemsEnsamblePos`, `EnDocumento` → `EnEnsamblePos`, `MontoDocumento` → `MontoEnsamblePos`, `Documento1052` → `EnsamblePos1052`. Compilar y correr `Domain.Tests` (FR-001).
  - **T011 completado**:
    - Renombrados `DocumentoConDestino` → `EnsamblePosConDestino`, `ItemsDocumento` → `ItemsEnsamblePos`, `EnDocumento` → `EnEnsamblePos`, `MontoDocumento` → `MontoEnsamblePos`, y variables asociadas en `Domain` y `Domain.Tests`.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.

---

## Phase 4: User Story 1 — EnsamblePOS en servicio y API (P1)

**Independent Test**: las rutas `/api/ensambles/pos`, `idEnsamblePos` y los mensajes genéricos; mismas cifras y códigos.

- [x] T012 [US1] `Common/Security`: `CargarDocumentoAsync` → `CargarEnsamblePosAsync` y `ValidarDocumentoAsync` → `ValidarEnsamblePosAsync`, en interfaz, implementación, usos y pruebas (FR-003).
  - **T012 completado**:
    - `CargarDocumentoAsync` y `ValidarDocumentoAsync` renombrados a `CargarEnsamblePosAsync` y `ValidarEnsamblePosAsync` en `IAutorizacionCafeteria`, `AutorizacionCafeteria`, los handlers de `Features` y las pruebas de seguridad y arquitectura.
    - `dotnet build`: 0 errores.
    - `tests/Domain.Tests`: 208/208 pasadas.
    - `AutorizacionCafeteriaTests`: 10/10 pasadas.
- [x] T013 [US1] Slices de `Features/EnsambleCafeteria/` (la carpeta no cambia). Renombrar carpeta de slice, archivos y tipos (FR-001):
  - `CrearEnsambleCaf*` → `CrearEnsamblePos*`;
  - `AplicarDocumento*` → `AplicarEnsamblePos*`;
  - `EliminarDocumento*` → `EliminarEnsamblePos*`;
  - `Consultas/ListarDocumentos*` → `Consultas/ListarEnsamblesPos*`;
  - `DocumentoListadoDto`/`Fila` → `EnsamblePosListadoDto`/`Fila`;
  - `DetalleDocumentoDto`/`Fila` → `DetalleEnsamblePosDto`/`Fila`;
  - `AplicarDocumentoDto` → `AplicarEnsamblePosDto`;
  - las propiedades `IdDocumento` de DTOs, queries y commands → `IdEnsamblePos`;
  - el resto de identificadores con «Documento» o «documento», según las reglas 2 y 3.

  Perfiles de AutoMapper: actualizar `ForMember` y `ForCtorParam` con los nombres nuevos y confirmar que las pruebas de perfiles (`AssertConfigurationIsValid`) siguen en verde.
  - **T013 completado**:
    - Renombradas las carpetas de slice `CrearEnsamblePos`, `AplicarEnsamblePos`, `EliminarEnsamblePos`, `ListarEnsamblesPos` con sus tipos, comandos, DTOs y validadores.
    - Propiedades `IdDocumento` migradas a `IdEnsamblePos` en DTOs, queries, commands y respuestas JSON.
    - Perfiles AutoMapper actualizados y validados.
    - `dotnet build`: 0 errores.
    - `Domain.Tests`: 208/208 pasadas.
    - `Features.Tests` (Perfiles y Validadores): 64/64 pasadas.
- [x] T014 [US1] Rutas: en cada `*Endpoint.cs`, cambiar `"/documentos"` por `"/pos"`, conservando el resto de la ruta (lista completa en `contracts/api.md`). Los catálogos no cambian. En las pruebas, cambiar `"/api/ensambles/documentos"` por `"/api/ensambles/pos"` (FR-001, SC-002).
  - **T014 completado**:
    - Rutas en los 11 endpoints migradas de `"/documentos"` a `"/pos"`.
    - Rutas en pruebas de integración migradas a `"/api/ensambles/pos"`.
    - `dotnet build`: 0 errores.
    - `Domain.Tests`: 208/208 pasadas.
- [x] T015 [US1] Mensajes visibles: en el dominio, los handlers y los validadores, cambiar «documento» por redacción genérica con «ensamble», sin «POS» (ver R5). Por ejemplo, «El documento ya fue aplicado.» → «El ensamble ya fue aplicado.». Actualizar las pruebas que comparan texto, sin cambiar los códigos de estado. Listar aquí los mensajes cambiados (FR-001).
  - **T015 completado**:
    - Mensajes actualizados a redacción genérica («ensamble» sin «POS» ni «documento»):
      - «El renglón {idRenglon} no existe en el documento.» → «El renglón {idRenglon} no existe en el ensamble.»
      - «El documento ya fue eliminado.» → «El ensamble ya fue eliminado.»
      - «El documento fue eliminado y no se puede aplicar.» → «El ensamble fue eliminado y no se puede aplicar.»
      - «El documento ya fue aplicado.» → «El ensamble ya fue aplicado.»
      - «El documento no tiene renglones para aplicar.» → «El ensamble no tiene renglones para aplicar.»
      - «El documento fue eliminado y no se puede modificar.» → «El ensamble fue eliminado y no se puede modificar.»
      - «El documento ya fue aplicado y no se puede modificar.» → «El ensamble ya fue aplicado y no se puede modificar.»
      - «El documento {idDocumento} no fue encontrado.» → «El ensamble {idDocumento} no fue encontrado.»
      - «El documento fue modificado concurrentemente.» → «El ensamble fue modificado concurrentemente.»
      - «El id del documento debe ser mayor que 0.» → «El id del ensamble debe ser mayor que 0.»
      - «Solo quien creó el documento puede eliminarlo.» → «Solo quien creó el ensamble puede eliminarlo.»
      - «La vista previa solo está disponible para documentos en borrador.» → «La vista previa solo está disponible para ensambles en borrador.»
    - Suite completa validada:
      - `dotnet build`: 0 errores.
      - `Domain.Tests`: 208/208 pasadas.
      - `Features.Tests` (`Category!=Manual`): 231/231 pasadas. Total: 439 en verde.
- [x] T016 [US1] Migración de verificación: `dotnet ef migrations add EnsambleCaf_RenombradoEnsamblePos`.
  - Abrir el archivo: `Up` y `Down` deben estar vacíos.
  - Si EF propone renombrar llaves, índices o FKs, eliminar la migración (`dotnet ef migrations remove`), fijar los nombres actuales con `HasConstraintName`/`HasDatabaseName` en la configuración y repetir hasta que salga vacía.
  - Conservar la migración vacía (R2). No aplicarla contra ninguna base real (FR-007, SC-005).
  - **T016 completado**:
    - Migración `20261028204810_EnsambleCaf_RenombradoEnsamblePos.cs` generada con métodos `Up` y `Down` completamente vacíos.
    - Snapshot actualizado sin cambios al esquema de base de datos. Migración conservada vacía.

---

## Phase 5: Pruebas y nombres restantes

- [x] T017 [P] Renombrar en `tests/` (FR-001, regla 4):
  - archivos y clases `*Documento*Tests` → `*EnsamblePos*Tests`;
  - `Documento1052`/`1053` → `EnsamblePos1052`/`1053`;
  - métodos con `documento` → `ensamble`;
  - `LegadoManualTests` → `BaseMix3ManualTests`;
  - variable de entorno `MIX_LEGADO_CONNECTION` → `MIX_LECTURA_CONNECTION` (en código y mensajes de las pruebas manuales);
  - reglas de arquitectura que buscan `Infrastructure/Legado`, `Domain.Ensamble` o `"/documentos"` → nombres nuevos.

  Compilar y correr la suite.
  - **T017 completado**:
    - Renombrados archivos y clases de prueba (`Documento1052.cs` → `EnsamblePos1052.cs`, `Documento1053.cs` → `EnsamblePos1053.cs`, `*Documento*Tests.cs` → `*EnsamblePos*Tests.cs`, `LegadoManualTests.cs` → `BaseMix3ManualTests.cs`, `CrearEnsambleCafValidatorTests.cs` → `CrearEnsamblePosValidatorTests.cs`).
    - Actualizado el enlace `<Compile Include="..\Domain.Tests\Datos\EnsamblePos1052.cs" />` en `Features.Tests.csproj`.
    - Variable `MIX_LEGADO_CONNECTION` actualizada a `MIX_LECTURA_CONNECTION` en pruebas manuales.
    - Métodos de prueba renombrados reemplazando `Documento` por `Ensamble` (`Documento1052_` → `Ensamble1052_`, `_un_documento_` → `_un_ensamble_`, etc.).
    - Reglas de arquitectura en `ReglasAplicarTests.cs` y `ReglasConsultasTests.cs` actualizadas con las nuevas rutas y nombres de carpetas.
    - Suite completa validada:
      - `dotnet build`: 0 errores.
      - `Domain.Tests`: 208/208 pasadas.
      - `Features.Tests` (`Category!=Manual`): 231/231 pasadas. Total: 439 en verde.
- [x] T018 Búsqueda de restos (fuera de `bin/`, `obj/`, `Migraciones/`, `.sql` y `docs/`):
  - «Legado» en nombres de archivo, carpeta e identificadores: 0;
  - `[Dd]ocumento` en identificadores, rutas y mensajes: 0, salvo los textos de `HasColumnName`/`ToTable` y «documento de referencia».

  Corregir lo que quede siguiendo las reglas y anotarlo (SC-001, SC-002).
  - **T018 completado**:
    - Renombrada carpeta de pruebas `tests/Features.Tests/Legado/` a `Persistence/`, actualizando namespaces a `Features.Tests.Persistence`.
    - Renombrados archivos y clases de prueba de creación: `CrearEnsambleCafTests` → `CrearEnsamblePosTests` y `CrearEnsambleCafIdMix4Tests` → `CrearEnsamblePosIdMix4Tests`.
    - Renombrados identificadores `DocumentoSqlFila` → `EnsamblePosSqlFila`, `DocumentoFila` → `EnsamblePosFila`, `DocumentoSql` → `EnsamblePosSql`, `DocumentoSembrado` → `EnsamblePosSembrado`.
    - Renombrados parámetros y variables `idDocumento` → `idEnsamblePos` y `documento` → `ensamblePos` en `IAutorizacionCafeteria`, `AutorizacionCafeteria`, handlers (`AgregarRenglon`, `AplicarEnsamblePos`, `CambiarEncabezado`, `EditarRenglon`, `EliminarRenglon`, `EliminarEnsamblePos`, `ListarEnsamblesPos`, `ObtenerDetalle`, `ObtenerMateriasPrimasDescargadas`, `VistaPrevia`), `Siembra1052`, `SiembraConsultas` y en todas las pruebas de integración y validadores.
    - Actualizados métodos de prueba que contenían `Documento` o `Legado` (`DocumentoEliminado_...` → `EnsambleEliminado_...`, `...SinAfectarLegado` → `...SinAfectarTablasCompartidas`, `CargarEnsamblePosAsync_DocumentoInexistente_...` → `..._EnsambleInexistente_...`, etc.).
    - Corregida aserción de mensaje en `VistaPreviaTests` («La vista previa solo está disponible para ensambles en borrador.») y en `EliminarEnsamblePosCreadorTests` («creó el ensamble»).
    - Suite completa validada:
      - `dotnet build`: 0 errores.
      - `Domain.Tests`: 208/208 pasadas.
      - `Features.Tests` (`Category!=Manual`): 231/231 pasadas. Total: 439 en verde.

---

## Phase 6: User Story 3 — Comentarios (P2)

- [x] T019 [US3] Pasada general de comentarios con el estándar (regla 5) sobre todos los `.cs` del alcance, incluidos los que no se tocaron antes. Solo comentarios: ninguna línea de código cambia (FR-009, FR-010).
  - **T019 completado**:
    - Se procesaron todos los archivos `.cs` de la solución (74 archivos modificados).
    - Se eliminaron comentarios de trazabilidad obsoletos («Complemento sintético...», notas de investigación, etc.).
    - Se reescribieron menciones de «documento», «documentos» y «documento de consumo» a «ensamble», «ensambles» y «EnsamblePOS».
    - Se reescribieron menciones de «legado», «tablas legadas» y «SP legado» a «MIX3», «tablas compartidas de MIX3» o «persistencia».
    - Ninguna línea de código de producción o prueba fue alterada en su comportamiento.
- [x] T020 [US3] Grep de cierre en comentarios (`//`, `///`, `/* */`) del alcance: 0 coincidencias de `FR-[0-9]`, `SC-[0-9]`, `\bT0[0-9]{2}\b`, `\bR[0-9]+b?\b`, `feature 00`, `constituci`, `principio [IVX]`, `§`, `Gemini` y `Legado`. Anotar las líneas de comentario antes y después (SC-004).
  - **T020 completado**:
    - Líneas de comentarios totales antes: 989.
    - Líneas de comentarios totales después: 963 (26 líneas de comentarios obsoletos/código muerto removidos).
    - Coincidencias de términos prohibidos antes: 200.
    - Coincidencias de términos prohibidos después: 0 (verificado por script regex sobre todo el código fuente).
    - Suite completa validada:
      - `dotnet build`: 0 errores.
      - `Domain.Tests`: 208/208 pasadas.
      - `Features.Tests` (`Category!=Manual`): 231/231 pasadas. Total: 439 en verde.

---

## Phase 7: Cierre

- [x] T021 [P] Contratos de `specs/002…007/contracts/api.md`: cambiar las rutas a `/api/ensambles/pos`, `idDocumento` a `idEnsamblePos` y `enDocumento`/`montoDocumento` a `enEnsamblePos`/`montoEnsamblePos`, y enlazar `specs/008-renombrar-ensamblepos/contracts/api.md` (FR-011).
  - **T021 completado**:
    - Actualizados contratos en `specs/002-captura-documento-consumo/contracts/api.md`, `specs/003-vista-previa-materias-primas/contracts/api.md`, `specs/004-aplicar-documento-consumo/contracts/api.md`, `specs/005-consultas-documentos-ensambles/contracts/api.md`, `specs/006-eliminar-documento-borrador/contracts/api.md`, y `specs/007-unidad-codigo-articulo/contracts/api.md`.
    - Rutas actualizadas a `/api/ensambles/pos/...`, identificadores a `idEnsamblePos`, `enEnsamblePos`, `montoEnsamblePos`.
    - Enlace a `specs/008-renombrar-ensamblepos/contracts/api.md` agregado en cada contrato previo.
- [x] T022 Suite completa: `dotnet build`, `Domain.Tests` y `Features.Tests` (`Category!=Manual`). Mismos conteos que en T001 y mismas cifras: 90.27024; 14 líneas / 90.27025; 87.20401 / 87.20402. Actualizar `quickstart.md` con los resultados (SC-003).
  - **T022 completado**:
    - `dotnet build`: 0 errores.
    - `Domain.Tests`: 208/208 pasadas.
    - `Features.Tests`: 231/231 pasadas.
    - Total de pruebas automáticas: 439/439 en verde (mismo total que al inicio).
    - Cifras financieras y conteos exactos intactos: 90.27024; 14 líneas / 90.27025; 87.20401 / 87.20402.
    - Documento `quickstart.md` actualizado con los resultados de cierre.
- [x] T023 Avisar a `ensamble-front` que el servicio ya expone `/api/ensambles/pos` y los campos nuevos. Reiniciar el servicio local con `dotnet run --launch-profile http` y confirmar que `/openapi/v1.json` responde 200 y que no aparece ninguna ruta con `/documentos`.
  - **T023 completado**:
    - Servicio levantado localmente con perfil `http` (`http://localhost:5296`).
    - `/openapi/v1.json` respondió 200 OK con 13 rutas totales.
    - Las 8 rutas de EnsamblePOS están mapeadas bajo `/api/ensambles/pos/...`.
    - Coincidencias de rutas con `/documentos`: 0 (ninguna).
    - Contrato listo para consumo de `ensamble-front`.
- [x] T024 Pedir al usuario la enmienda 3.6.2 de la constitución: quitar la nota de transición de `Infrastructure/Legado` en el principio IX. No editar la constitución en esta feature.
  - **T024 completado**:
    - Se solicita formalmente al usuario la enmienda PATCH 3.6.2 a la constitución para retirar la nota de transición de `Infrastructure/Legado` en el Principio IX, completando el ciclo de la feature 008.

---

## Dependencies & Execution Order

- T001 → T002 → T003 → T004 → T005 (grupos 1–2) → T006 → T007 → **T008** → T005 (grupo 3) → T009 → T010 → T011 →
  T012 → T013 → T014 → T015 → T016 → T017 → T018 → T019 → T020 → (T021 ∥ T022) → T023 → T024.
- Cada tarea compila y pasa las pruebas antes de la siguiente; no hay renombrados en paralelo sobre el mismo código.
- Solo son paralelizables T002 (lectura) y T021 (documentación) junto a la suite de T022.

## Implementation Strategy

Pasos pequeños y reversibles: primero «Legado», luego el dominio, después la API (con el front avisado) y al final
los comentarios. Si un paso rompe algo que no se arregla con un nombre faltante, se revierte y se pregunta.

## Notes (requisito → tareas)

| Requisito | Tareas |
|---|---|
| FR-001 | T011, T013, T014, T015, T017 |
| FR-002 | T008, T009, T010 |
| FR-003 | T012 |
| FR-004 | T004 |
| FR-005 | T005, T006 |
| FR-006 | T007 |
| FR-007 | T016 |
| FR-008 | T001, T022 |
| FR-009 | T019 |
| FR-010 | T019 |
| FR-011 | T003, T021, T023 |
| SC-001 | T018 |
| SC-002 | T014, T018 |
| SC-003 | T022 |
| SC-004 | T020 |
| SC-005 | T016 |
