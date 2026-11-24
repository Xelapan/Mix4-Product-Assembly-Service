# Tasks: Bodegas, destinos, motivos y responsable al aplicar un EnsamblePOS

**Input**: `specs/010-bodegas-motivos-responsable/` (spec, plan, research, data-model, contracts/api.md, quickstart). Constitución 3.6.2.

**Reglas de ejecución**

- **TDD estricto**: cada tarea de prueba (`PRUEBA`) se escribe y se ejecuta **antes** que su implementación y debe fallar por la razón correcta; se anota el rojo en la tarea. Si nace en verde, se anota `[Regresión]`.
- **Antes de compilar o probar**: detener el servicio local (bloquea el `.exe`); si queda bloqueado, compilar con `-p:OutDir=<carpeta temporal>`. Pruebas automáticas solo con Testcontainers; MIXJulio es solo lectura para mí y su conexión no se guarda en archivos.
- **Comentarios**: skill `documentacion-comentarios` (solo el porqué; sin referencias a spec, FR, tareas, features ni personas en el código).
- **Sin dependencias nuevas**; EF Core LINQ (SQL en string solo para SPs y `UPDLOCK`); no se modifican tablas ni SPs de MIX3.
- Si una cifra del documento no cuadra: detenerse y preguntar. Cifras fijas: 1052 → 90.27024 y 14 líneas / 90.27025; 1053 con R3 → 87.20401 / 87.20402.

## Format: `[ID] [P?] [Story] Descripción (requisito)`

Historias: **US1** DPI del responsable · **US2** motivos y movimiento del motivo · **US3** origen y destinos por configuración · **US4** formulación en opciones.

---

## Phase 1: Verificación inicial

- [X] T001 Línea base: `dotnet build`, `dotnet test Tests/Domain.Tests` y `dotnet test Tests/Features.Tests --filter "Category!=Manual"`. Anotar conteos y fallos previos (las dos pruebas dependientes de la hora UTC pueden fallar entre 00:00 y 06:00 UTC; no corregirlas aquí) (FR-011).
  Resultado: `dotnet build` sin errores. Domain.Tests 220/220 verdes. Features.Tests (Category!=Manual) 296 superadas, 1 con error de 297: `CorsTests.Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen` (devuelve `*` como origen permitido; falla antes de cualquier cambio de la 010 y no depende de la hora UTC; no se corrige aquí). Servicio local no estaba corriendo.
- [X] T002 **Bloqueante para US2**: consultar en MIXJulio (solo lectura, conexión por la sesión, sin guardarla) las columnas de `Inv_TipoMov` y las filas 1116, 16, 1129, 46 y 43. Anotar aquí el nombre de la columna del factor, sus valores si los cinco existen y están de alta, y el nombre de cada ID (hay 5 IDs para 6 motivos con nombre: avisar cuál motivo queda sin ID). Si no hay factor, **detenerse y preguntar** (research R1; FR-007, FR-012).
  - Resultado (2026-11-10, solo lectura sobre MIXJulio con SELECT; conexión tomada en memoria, sin copiarla): `Inv_TipoMov` tiene `IdTipoMov int`, `Nombre varchar(100)`, **`Factor int` (no nulo)**, `FechaI`, `Debaja`, `Expo`, `Costear`, `IdCategoriaMov`, `Dynamics`, `IdRegimenMix4`. Los 5 IDs existen y están de alta (`Debaja` nulo), todos con `Factor = -1` (salida): 16 «Promociones», 43 «Consumo Personal», 46 «Capacitaciones», 1116 «Control de Calidad DEIN», 1129 «Degustaciones». «Incentivos» no existe como motivo y no se ofrece; «Gestión de Calidad» es el 1116 «Control de Calidad DEIN» (confirmado por el usuario). El sentido del movimiento del motivo sale de `Factor` (negativo = salida, positivo = entrada).
- [X] T003 Esquema de pruebas `Tests/Features.Tests/Esquema/mix3-minimo.sql` (y su semilla): agregar a `Inv_TipoMov` la columna del factor confirmada en T002, los motivos 1116, 16 y 1129 junto a 43 y 46, una entidad de tipo 10 con `Codigo` = DPI de prueba, otra de tipo 10 dada de baja, otra de tipo distinto con código, y entidades 179, 188 (tipo distinto de 4/5/10) para destinos. No cambiar datos que alteren las cifras (FR-009, FR-004).
  Resultado: Inv_TipoMov con Factor INT NOT NULL DEFAULT -1; motivos 16, 1116 y 1129 (Factor -1) junto a 43 y 46; entidades 98001 (tipo 10 alta, 2987654321012), 98002 (tipo 10 baja, 2000000000001), 98003 (tipo 17, 3000000000001), 98004/98005 (tipo 10 alta, 4000000000001 repetido); Las entidades 179 y 188 las siembran las pruebas que las usan.

---

## Phase 2: US3 — Origen y destinos por configuración (P2, base de las demás)

**Prueba independiente**: cambiar la configuración y ver el catálogo y la validación de destino.

- [X] T004 [US3] PRUEBA en rojo: `Tests/Features.Tests/Comun/ConfiguracionEntidadesTests.cs`: defectos (origen `[5,3,6,7]`, destinos tipos `[]`, destinos entidades `[]`, motivos `[1116,16,1129,46,43]`); clave ausente = defecto, `[]` configurado = vacío (no cae al defecto), valores por variable de entorno `Destinos__Entidades__0`; se lee en cada solicitud (cambiar `IConfiguration` entre dos llamadas cambia el resultado) (FR-001, FR-002).
  Resultado: rojo con la clase vacía (4 de 6 fallaban: defectos, valores configurados, variable de entorno `Destinos__Entidades__0` y lectura sin caché; las 2 de lista vacía pasaban con el esqueleto vacío y quedan como regresión). Verde tras T005: 6/6, incluida la prueba con arreglo `[]` en JSON real.
- [X] T005 [US3] Implementar `Common/Configuration/ConfiguracionEntidades.cs` (origen, destinos tipos, destinos entidades, motivos; lee `IConfiguration` sin caché) y registrarla en `Program.cs`/extensiones de servicios existentes. Hacer verde T004 (FR-001, FR-002).
  Resultado: `Common/Configuration/ConfiguracionEntidades.cs` creada y registrada como `Scoped` en `Program.cs`. `ConfiguracionEntidadesTests` 6/6 verdes. Detalle: `[]` en JSON no genera hijos ni valor en la sección; se detecta con `TryGet` de los proveedores de `IConfigurationRoot`.
- [X] T006 [P] [US3] PRUEBA en rojo: en `Tests/Features.Tests/Seguridad/OrigenPorDefectoTests.cs`, sin la clave `Origen:TiposEntidad` solo son origen las bodegas de tipo 5, 3, 6 y 7 y no una de tipo 4; con la clave configurada manda la configuración (FR-001).
  Resultado: rojo por la razón correcta: `OrigenPorDefectoTests...IncluyeTipos5_3_6Y7_ExcluyeTipo4` falla (el defecto actual es solo tipo 5, no incluye 3/6/7). Las 2 pruebas existentes de la clase siguen verdes.
- [X] T007 [P] [US3] PRUEBA en rojo: `Tests/Features.Tests/Catalogos/ObtenerBodegasDestinoTests.cs`: con tipos `[]` y entidades `[179,188,14140,169]` devuelve solo esas (de alta, sin repetir, código en mayúscula); con un tipo permitido y una entidad extra devuelve la unión; entidad de baja o inexistente no aparece; ambas listas vacías = vacío (FR-002, FR-004, SC-003).
  Resultado: rojo: las 3 pruebas nuevas fallan (el handler usa el defecto de 20 tipos y no conoce `Destinos:Entidades`); las 3 existentes verdes.
- [X] T008 [P] [US3] PRUEBA en rojo: `Tests/Features.Tests/EnsambleCafeteria/CambiarEncabezadoTests.cs`: destino de la lista o de un tipo permitido se acepta; fuera de ambos, de baja o igual al origen = 422 (FR-004).
  Resultado: rojo: `DestinoDeLaListaDeEntidades_SeAcepta` falla (422 en lugar de 204). Los casos 422 (fuera de lista, de baja, igual al origen, inexistente) y `DestinoDeUnTipoPermitido_SeAcepta` nacen en verde con el código actual: [Regresión].
- [X] T009 [P] [US3] PRUEBA en rojo: `Tests/Features.Tests/EnsambleCafeteria/AplicarEnsamblePosTests.cs`: aplicar revalida el destino con la misma regla (destino de la lista aceptado; uno retirado de la configuración después de encabezar = 422 y nada escrito) (FR-004).
  Resultado: rojo: `Aplicar_con_un_destino_de_la_lista_de_entidades_se_acepta` falla (422). `Aplicar_con_un_destino_retirado_de_la_configuracion...` nace en verde: [Regresión].
- [X] T010 [US3] Hacer verdes T006–T009: `Common/Security/AutorizacionCafeteria.cs`, `Features/Catalogos/ObtenerBodegasDestino/ObtenerBodegasDestinoHandler.cs`, `Features/EnsambleCafeteria/CambiarEncabezado/CambiarEncabezadoHandler.cs` e `Infrastructure/Persistence/MovimientosInventario.cs` (`ValidarDestinoAsync`) usan `ConfiguracionEntidades`; se eliminan los valores por defecto duplicados (`TiposDestinoDefault`, `TiposOrigenDefault`) (FR-001, FR-002, FR-004).
  Resultado: `AutorizacionCafeteria`, `ObtenerBodegasDestinoHandler`, `CambiarEncabezadoHandler` y `MovimientosInventario.ValidarDestinoAsync` usan `ConfiguracionEntidades` (la regla de destino es una sola expresión `DestinoPermitido()` usada en SQL por el catálogo y las validaciones); eliminados `TiposDestinoDefault` y `TiposOrigenDefault`. Verde: T004, T006, T007, T008 y T009 (30/30 en la corrida filtrada). Para las pruebas con configuración explícita, `ApiFactory` acepta ahora un diccionario de claves y, cuando se le da, descarta los archivos JSON de configuración local (sus listas se mezclaban por índice con las de la prueba).
- [X] T011 [US3] Revisar las pruebas existentes que fijaban destinos `[4,5]` o dependían del defecto de 20 tipos; ajustarlas para que declaren su configuración explícita sin debilitar aserciones. Correr la suite completa (FR-004, FR-011).
  Resultado: las pruebas existentes (`ApiFactory`, `PipelineTests`, `AutorizacionCafeteriaTests`, `OrigenPorDefectoTests`) ya declaraban sus tipos de origen y destino explícitos, así que ninguna dependía del defecto de 20 tipos y no hizo falta debilitar ni reescribir aserciones; el único ajuste fue de infraestructura (`ApiFactory`/`ApiFactoryAplicar` aceptan configuración explícita). Suites completas: Domain.Tests 220/220; Features.Tests (Category!=Manual) 314 superadas, 1 con error de 315, la misma de la línea base (`CorsTests.Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen`, ajena a la hora UTC). Cifras de 1052 (90.27024 / 90.27025) intactas: las pruebas de aplicar siguen verdes.

**Punto de control**: US3 funciona sin tocar motivos ni DPI.

---

## Phase 3: US4 — Opciones solo con formulación (P3)

**Prueba independiente**: consultar opciones con un artículo sin formulación autorizada.

- [X] T012 [US4] PRUEBA en rojo: `Tests/Features.Tests/Catalogos/ObtenerOpcionesPlatilloTests.cs`: una opción cuyo artículo no tiene `Pro_Formulacion` con `IdEstado = 4` y `Debaja = null` no aparece; las demás no cambian (orden y datos); un tipo de opción puede quedar sin opciones y se conserva (cambio mínimo) (FR-005, SC-004).
  Resultado: Rojo confirmado: la opción sin fórmula autorizada seguía apareciendo ([6584, 80623, 80621] en lugar de [6584]); orden y datos de 15709 sin cambios.
- [X] T013 [US4] Implementar en `Features/Catalogos/ObtenerOpcionesPlatillo/ObtenerOpcionesPlatilloHandler.cs`: tras leer `Pos_BusquedaOpcion`, **una** consulta LINQ `AsNoTracking` sobre `db.Formulaciones` para los `IdArticulo` devueltos y descartar los que no tienen formulación autorizada. No tocar el SP (FR-005).
  Resultado: Una consulta LINQ AsNoTracking sobre Formulaciones tras leer el SP; prueba T012 en verde, el tipo vacío se conserva.
- [X] T014 [P] [US4] PRUEBA de regresión en `Tests/Features.Tests/Catalogos/ObtenerPlatosFuertesTests.cs`: el catálogo de platos sigue excluyendo artículos sin formulación y devolviendo 5/10 como hasta ahora; anotar `[Regresión]` (FR-005).
  Resultado: [Regresión] verde sin cambio de código: el catálogo excluye 80600 y devuelve 5 sin buscar.

---

## Phase 4: US2 — Motivos y movimiento del motivo (P1)

**Prueba independiente**: aplicar con un motivo y comparar los movimientos escritos y su orden.

Dependencias: T002 y T003.

- [X] T015 [P] [US2] PRUEBA en rojo: `Tests/Domain.Tests/Model/MovimientoMotivoTests.cs`: la fábrica `MovimientoDomain.MovimientoMotivo(fecha, idDestino, observacion, idUsuario, idTipoMov, sentido)` deja `IdBodega = IdEntidad = destino`, el `IdTipoMov` del motivo y el sentido recibido; mantiene las reglas de renglón (cantidad > 0, sin repetidos) y los totales a 5 decimales (FR-007, FR-012).
  Resultado: Rojo (compilación: no existe `MovimientoDomain.MovimientoMotivo`). Verde tras T018: 7 pruebas.
- [X] T016 [P] [US2] PRUEBA en rojo: `Tests/Domain.Tests/Ensamble/PlanAplicacionMotivoTests.cs`: con 1052 el plan trae un quinto movimiento con las mismas líneas, cantidades, costos, precios y observación que la recepción; los totales coinciden con la recepción; los otros cuatro movimientos no cambian (FR-007, FR-008, FR-012, FR-011).
  Resultado: Rojo (compilación: `PlanAplicacion.Armar` sin sentido y sin `Motivo` en `MovimientosPlaneados`). Incluye prueba del 1053 (egreso 87.20401, ítems 87.20404, igual en recepción y motivo). Verde tras T018.
- [X] T017 [P] [US2] PRUEBA en rojo: `Tests/Domain.Tests/Ensamble/EnsamblePosAplicarTests.cs`: aplicar exige `Motivo` (sin motivo = regla de negocio); guarda `IdMovimientoMotivo`; `MovimientosAplicados` trae el id del movimiento del motivo. El responsable se agrega en la fase 5 (FR-007, FR-014).
  Resultado: Rojo (compilación: `Aplicar` sin `IdMovimientoMotivo`/`IdResponsable`, `MovimientosAplicados` de 6 campos). Archivo: `Tests/Domain.Tests/Ensamble/EnsamblePosAplicarTests.cs`. Verde tras T018.
- [X] T018 [US2] Implementar en dominio: `MovimientoDomain.MovimientoMotivo`, `PlanAplicacion` (quinto movimiento), `MovimientosAplicados` + `IdMovimientoMotivo`, `EnsamblePos.IdMovimientoMotivo`, la propiedad `EnsamblePos.IdResponsable` (nullable, sin asignar hasta la fase 5, para que T020 pueda mapearla) y la exigencia de motivo en `Aplicar`. Sin infraestructura en el dominio. Hacer verdes T015–T017 (FR-007, FR-012, FR-014).
  Resultado: Verde: Domain.Tests 242/242. `Motivo` ahora lleva `Id` y nombre (ver T023); `PlanAplicacion.Armar` recibe el sentido del motivo y exige motivo; `MovimientosAplicados` suma `IdMovimientoMotivo` (6.º parámetro; se actualizaron las llamadas existentes); `EnsamblePos.NombrarMotivo` completa el nombre solo en memoria para la observación.
- [X] T019 [P] [US2] PRUEBA en rojo: `Tests/Features.Tests/Persistence/MigracionResponsableTests.cs`: tras migrar, `Pro_EnsambleCaf` tiene `IdResponsable` e `IdMovimientoMotivo`, ambas `int NULL`; los ensambles existentes quedan en `NULL` (FR-010).
  Resultado: Rojo: el fixture falla con PendingModelChangesWarning (el modelo ya tiene las propiedades y falta la migración), 3/3 con error. Verde tras T020.
- [X] T020 [US2] Crear la migración `EnsambleCaf_Responsable` con **solo `AddColumn`** de `IdResponsable int NULL` e `IdMovimientoMotivo int NULL`, y mapearlas en `Infrastructure/Persistence/Configuraciones/EnsamblePosConfiguration.cs`; actualizar el snapshot. Hacer verde T019 (FR-010).
  Resultado: Migración `20261110183451_EnsambleCaf_Responsable` generada con `dotnet ef` (9.0.8; avisa que es más viejo que el runtime): solo dos `AddColumn<int>` nulos; propiedades mapeadas y snapshot actualizado. Verde: `MigracionResponsableTests` 3/3.
- [X] T021 [P] [US2] PRUEBA en rojo: `Tests/Features.Tests/Catalogos/ObtenerMotivosTests.cs`: devuelve los motivos de `Motivos:Ids` que existen y están de alta en `Inv_TipoMov`, en el orden de la lista; un ID inexistente o de baja no aparece; cambiar `Motivos:Ids` cambia el catálogo sin recompilar (FR-006, SC-003).
  Resultado: Rojo por la razón correcta: 5 de 7 fallan (defecto de 2 motivos en lugar de 5, orden y cambio de configuración); sin token y el filtrado de baja/inexistente nacen en verde: [Regresión]. Verde tras T023.
- [X] T022 [P] [US2] PRUEBA en rojo: `Tests/Features.Tests/EnsambleCafeteria/CambiarEncabezadoTests.cs`: un `idMotivo` fuera de `Motivos:Ids` o inexistente = 422; uno de la lista se acepta (FR-006).
  Resultado: Rojo por la razón correcta: motivos 1116, 16 y 1129 respondían 400, 44/999999 y el retirado de la configuración no daban 422. 43 y 46 de la lista nacen en verde: [Regresión]. Verde tras T023 (43/43 con ObtenerMotivos y CambiarEncabezado).
- [X] T023 [US2] Implementar: `Infrastructure/Persistence/Modelos/TipoMovimiento.cs` + mapeo del factor (columna de T002), `ObtenerMotivosHandler` con `Motivos:Ids`, validación del motivo en `CambiarEncabezadoHandler`. Hacer verdes T021 y T022 (FR-006).
  Resultado: Verde: `TipoMovimiento.Factor` mapeado, `ObtenerMotivosHandler` con `Motivos:Ids` (orden de la lista), `CambiarEncabezadoHandler` valida contra la lista y `Inv_TipoMov` (422). Cambios necesarios: el validador de forma del encabezado ya no fija 43/46 (ahora `idMotivo > 0`; la regla es del handler) y su prueba mueve 1 y 44 a los válidos de forma; `Motivo` del dominio acepta cualquier id con nombre (`De(id, nombre)`) y se reconstruye desde la base por id (`Reconstruir`), conservando `De(43|46)` estricto; la prueba antigua de catálogo `exactamente 43 y 46` pasó a verificar los cinco por defecto.
- [X] T024 [US2] PRUEBA en rojo: `Tests/Features.Tests/EnsambleCafeteria/AplicarEnsamblePosTests.cs`: con motivo 43 aplicar escribe egreso 23, ingreso 22, ensamble, recepción 50, entrega 51 y **después** el movimiento del motivo (id mayor que el de la recepción y la entrega) en la bodega y entidad del destino con el tipo del motivo y las líneas de la recepción; `Pro_EnsambleCaf.IdMovimientoMotivo` queda guardado; con el factor de salida, la existencia del destino queda igual (recibe y consume) y con negativo previo se anota la bitácora; con 1053+R3 las cifras no cambian; ensamble sin motivo = 422 y nada escrito. En esta fase aplicar aún no pide DPI (FR-007, FR-008, FR-011, FR-012, FR-014).
  Resultado: Rojo por la razón correcta: 5 pruebas fallan (sin movimiento del motivo, existencias, bitácora, motivo 1116 y motivo inexistente). `Aplicar_un_ensamble_sin_motivo...` nace en verde: [Regresión] (el dominio ya lo exige tras T018). Verde tras T026.
- [X] T025 [US2] PRUEBA en rojo: si el movimiento del motivo falla (p. ej. tipo inexistente o error forzado), no queda ningún movimiento, existencia ni `Pro_Ensamble` escritos: un solo commit (FR-007, SC-002).
  Resultado: Rojo: `Si_el_movimiento_del_motivo_falla_no_queda_nada_escrito` respondía 200 (aún no se escribía el movimiento del motivo). El fallo se fuerza con un trigger en `Inv_MovimientoDetalle` solo para el tipo 1129 (EF inserta la cabecera con OUTPUT y no admite triggers ahí); el trigger se elimina al terminar. Verde tras T026: sin movimientos, existencias ni cambios en Pro_EnsambleCaf.
- [X] T026 [US2] Implementar: `IMovimientosInventario` (`Domain/Puertos`) obtiene el sentido del motivo por su factor (`ObtenerSentidoMotivoAsync`) en `Infrastructure/Persistence/MovimientosInventario.cs`; `AplicarEnsamblePosHandler` registra el movimiento del motivo después de la entrega y guarda `IdMovimientoMotivo`; `AplicarEnsamblePosDto` agrega `movimientoMotivo`. Hacer verdes T024 y T025 (FR-007, FR-012).
  Resultado: Verde: `AplicarEnsamblePosTests` 29/29. `ObtenerSentidoMotivoAsync` (factor <0 salida, >0 entrada, 0 o tipo inexistente/de baja = 422) en `MovimientosInventario`; el handler resuelve el sentido y, si el motivo viene sin nombre, lo lee de `Inv_TipoMov` para la observación; registra el motivo después de la entrega y guarda `IdMovimientoMotivo`; el DTO trae `movimientoMotivo`.
- [X] T027 [US2] Ajustar las pruebas existentes que aplican sin motivo para que usen un motivo configurado; correr la suite completa y confirmar que las cifras de 1052 y 1053+R3 no cambian (FR-008, FR-011).
  Resultado: Ajusté lo que aplicaba sin motivo o contaba movimientos: en Domain.Tests, `EnsamblePosTests.EnsamblePosAplicado_BloqueaTodasLasMutaciones` ahora encabeza con motivo 43 y `PlanAplicacionTests` usa un motivo sin nombre en lugar de ninguno (el plan exige motivo; la aserción de observación se conserva) y recorre cinco movimientos; en Features, `AplicarEnsamblePosTests` cuenta 5 movimientos (antes 4, ahora hay el del motivo) y la existencia del destino queda en 0 (la recepción ingresa y el motivo consume lo mismo; antes quedaban las cantidades recibidas). Cifras intactas: egreso 90.27025, ingreso/recepción/entrega/motivo 90.27024 del 1052; 1053 egreso 87.20401. Nota: 87.20402 es la suma por ítem de la vista previa (sigue verde); el ingreso del plan del 1053 es 87.20404 (ya documentado en CuadreTests), sin cambio.

**Punto de control**: aplicar escribe el movimiento del motivo; las cifras no cambian.

---

## Phase 5: US1 — DPI del responsable (P1)

**Prueba independiente**: consultar un DPI y aplicar con uno válido y uno inválido.

- [X] T028 [P] [US1] PRUEBA en rojo: `Tests/Features.Tests/Validadores/AplicarEnsamblePosValidatorTests.cs`: `dpiResponsable` obligatorio, se recorta, no vacío tras recortar, máximo 50 caracteres; sin cuerpo = 400 (FR-009).
  Resultado: Rojo por compilación: `AplicarEnsamblePosCommand` no tenía `DpiResponsable` (error CS1729/CS1061). Verde tras T033: 8 casos en `AplicarEnsamblePosValidatorTests` (se recorta, 50 caracteres con espacios alrededor válido, 51 inválido, nulo/vacío/solo espacios inválido).
- [X] T029 [P] [US1] PRUEBA en rojo: `Tests/Features.Tests/Catalogos/ObtenerResponsableTests.cs`: `POST /catalogos/responsables` con `{ "dpi": "..." }` devuelve `{ idEntidad, dpi, nombre }` para una entidad tipo 10 de alta; recorta espacios; con dos entidades tipo 10 de alta con el mismo código devuelve la de mayor `IdEntidad`; 404 si no existe, es de otro tipo o está de baja; 400 si vacío o > 50 caracteres; 401 sin sesión; 403 si el usuario no tiene bodega de origen permitida (FR-013, FR-009).
  Resultado: Ajuste posterior: la consulta pasó a `POST /catalogos/responsables` con cuerpo `{ "dpi": "..." }` (el DPI ya no va en la ruta); pruebas actualizadas, con cuerpo ausente, `dpi` vacío o ausente y > 50 caracteres = 400 y la URL sin el DPI; rojo por ruta inexistente y verde 15/15.
  Resultado: Rojo por la razón correcta (la ruta no existía: 404 en vez de 200/400/401/403): 6 de 11 fallaban; los 404 de DPI inexistente, de otro tipo o de baja nacían en verde por la misma razón (la ruta no existía): [Regresión] de forma. El 403 se prueba con `Origen:TiposEntidad` = 999 porque en MIX3 un usuario sin asignación ve todas las bodegas. Verde tras T032: 11/11.
- [X] T030 [P] [US1] PRUEBA en rojo: `Tests/Features.Tests/EnsambleCafeteria/AplicarEnsamblePosTests.cs`: DPI inexistente o de otro tipo = 422 y no queda ningún movimiento, existencia ni `Pro_Ensamble`; DPI válido guarda `IdResponsable` (el IdEntidad, no el DPI) y la respuesta trae `responsable`; con DPI repetido se guarda la entidad de mayor `IdEntidad`. En `Tests/Domain.Tests/Ensamble/EnsamblePosAplicarTests.cs`: `Aplicar(..., idResponsable)` exige un responsable y lo guarda (FR-009, FR-010, SC-001).
  Resultado: Rojo: 5 pruebas de Features fallaban (DPI inexistente/otro tipo/de baja daban 200 y escribían; sin cuerpo daba 200; DPI válido sin `responsable`; DPI repetido sin guardar 98005); en Domain.Tests rojo por compilación (`Aplicar` sin `idResponsable`). Verde tras T033. Las llamadas existentes a aplicar de Features pasan por `AplicarHttp.AplicarAsync` con el DPI 2987654321012.
- [X] T031 [P] [US1] PRUEBA en rojo: `Tests/Features.Tests/EnsambleCafeteria/ListarEnsamblesPosTests.cs` y `ObtenerDetalleTests.cs`: los aplicados traen `idResponsable`, `responsable` (solo el nombre) e `idMovimientoMotivo`, y la respuesta no contiene el DPI en ningún campo; borradores y aplicados antes de la 010 los traen en `null` (FR-010).
  Resultado: Rojo por la razón correcta: 4 pruebas fallaban (no existían `idResponsable`, `responsable` ni `idMovimientoMotivo`, ni siquiera como null) en `Consultas/ListarEnsamblesPosTests.cs` y `Consultas/ObtenerDetalleTests.cs` (las rutas reales de la carpeta). Verde tras T034; el texto serializado no contiene el DPI.
- [X] T032 [US1] Crear el puerto `Domain/Puertos/IResponsables.cs` y su implementación `Infrastructure/Persistence/Responsables.cs` (LINQ `AsNoTracking` sobre `db.Entidades` por `Codigo` recortado, tipo 10 y `Debaja == null`; si hay varias, la de mayor `IdEntidad`), registrada en `AddPersistencia()`. Implementar el slice `Features/Catalogos/ObtenerResponsable/` (Query, Handler que exige al menos una bodega de origen permitida con `IAutorizacionCafeteria`, 403 si no; Endpoint `POST /catalogos/responsables` con el DPI en el cuerpo; Validator). Hacer verdes T028 y T029 (FR-013, FR-009).
  Resultado: Ajuste posterior: Endpoint `POST /catalogos/responsables` con `ObtenerResponsableRequest` (cuerpo opcional en el enlace; ausente = 400 en el validador).
  Resultado: `Domain/Puertos/IResponsables.cs` (con el registro `Responsable`), `Infrastructure/Persistence/Responsables.cs` registrada en `AddPersistencia()` y slice `Features/Catalogos/ObtenerResponsable/` (Query, Validator, Handler con 403 sin bodegas de origen, Endpoint). Verde: `ObtenerResponsableTests` 11/11 y el validador.
- [X] T033 [US1] Implementar en `Features/EnsambleCafeteria/AplicarEnsamblePos/`: `AplicarEnsamblePosCommand` con `DpiResponsable`, endpoint que lo toma del cuerpo, validador, resolución del responsable con `IResponsables` antes de escribir (422 si no existe) y paso del `IdResponsable` a `EnsamblePos.Aplicar(..., idResponsable)` (cambio de firma y exigencia en el dominio); el DTO devuelve `responsable`. Hacer verde T030 y ajustar las pruebas de la fase 4 que aplican sin DPI (FR-009, FR-010).
  Resultado: Comando con `DpiResponsable`, cuerpo `{ dpiResponsable }` (opcional en el enlace para que falte = 400), validador, handler que resuelve el responsable antes de escribir (422 sin repetir el DPI), `EnsamblePos.Aplicar(..., idResponsable)` que lo exige y guarda, y `responsable` en la respuesta. Pruebas existentes ajustadas a enviar DPI válido sin tocar aserciones (Domain.Tests y Features). Cifras intactas: 1052 → 90.27024 / 90.27025 y 1053+R3 siguen verdes.
- [X] T034 [US1] Implementar en `Features/EnsambleCafeteria/Consultas/ListarEnsamblesPos` y `ObtenerDetalle`: `idResponsable`, nombre (sin DPI) e `idMovimientoMotivo` con LINQ sobre `Gen_Entidad` (una consulta por página, sin N+1). Hacer verde T031 (FR-010).
  Resultado: `idResponsable`, `responsable` (solo el nombre, `NombresConsulta.ResponsablesAsync`: una consulta por página/detalle sobre `Gen_Entidad`) e `idMovimientoMotivo` en listado y detalle; null en borradores y aplicados previos. T031 en verde.

**Punto de control**: el flujo completo funciona con DPI.

---

## Phase 6: Contratos, documentación y aviso

- [X] T035 [P] Actualizar `appsettings.example.json` (y avisar al usuario que agregue las mismas claves a su `appsettings.json` del servidor, que no se sube a git ni se toca desde aquí) con `Origen:TiposEntidad` [5,3,6,7], `Destinos:TiposEntidad` [], `Destinos:Entidades` [179,188,14140,169] y `Motivos:Ids` [1116,16,1129,46,43]. Sin secretos; no tocar `appsettings.json` local (FR-001, FR-002, FR-006).
  Resultado: `appsettings.example.json` con `Origen:TiposEntidad` [5,3,6,7], `Destinos:TiposEntidad` [], `Destinos:Entidades` [179,188,14140,169] y `Motivos:Ids` [1116,16,1129,46,43]; sin secretos. El usuario debe agregar estas claves a su `appsettings.json` local y al del servidor.
- [X] T036 [P] Actualizar `docs/Ensamble_de_Combos_POS.md` con el movimiento del motivo (orden, sentido, líneas), el responsable por DPI y los motivos configurables; el documento prevalece si contradice la spec (FR-007, FR-010, FR-012).
  Resultado: `docs/Ensamble_de_Combos_POS.md` actualizado (movimiento del motivo, responsable por DPI, motivos/origen/destinos por configuración, opciones con formulación autorizada; cifras intactas). Contradicción corregida con la spec: el documento decía que 43/46 solo aportaban texto y que los movimientos seguían siendo 23/22 y 51/50.
- [X] T037 [P] Agregar notas «ver 010» en `specs/005-consultas-documentos-ensambles/contracts/api.md` y `specs/008-renombrar-ensamblepos/contracts/api.md` para los campos y el cuerpo nuevos de `aplicar` (FR-010).
  Resultado: notas «ver 010» agregadas al final de `specs/005-consultas-documentos-ensambles/contracts/api.md` y `specs/008-renombrar-ensamblepos/contracts/api.md`.
- [X] T038 Aviso a `ensamble-front` (SendMessage, nombre exacto como lo imprime ListAgents): contrato de `specs/010-bodegas-motivos-responsable/contracts/api.md`: `aplicar` ahora lleva `dpiResponsable`, consulta `GET /catalogos/responsables/{dpi}`, motivos y destinos nuevos, nombre del responsable en listado/detalle (sin DPI); al aplicar se abre una ventana que pide el DPI, muestra el nombre con la consulta y recién al confirmar se aplica. No pegar tokens ni nombres de personas.

---

## Phase 7: Cierre

- [X] T039 Pasada de comentarios (skill `documentacion-comentarios`) en los archivos tocados: sin referencias a spec, FR, tareas, features ni personas; solo el porqué.
  Resultado: pasada sobre producción y pruebas: solo se reformularon dos comentarios (`ExistenciasConBloqueo.cs` decía «de la feature»; `ObtenerDetalleTests.cs` decía «aplicado antes de la 010»); sin otras referencias a FR/R#/tareas/personas. Sin cambios de lógica.
- [X] T040 Verificación final: `dotnet build`, `dotnet test Tests/Domain.Tests` y `dotnet test Tests/Features.Tests --filter "Category!=Manual"`; confirmar 1052 → 90.27024 / 90.27025 y 1053+R3 → 87.20401 / 87.20402, y que no hay secretos en archivos nuevos. Anotar conteos (SC-001 a SC-005).
  Resultado: build 0 errores; Domain.Tests 244/244; Features.Tests (Category!=Manual) 368 superadas, 1 con error de 369 (`CorsTests.Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen`, la misma de la línea base). Cifras 1052 (90.27024/90.27025) y 1053+R3 (87.20401/87.20402) verdes en sus pruebas. Sin secretos en lo que tocó la 010.

---

## Dependencias y orden

- T001 → T002 → T003 → resto. T002 bloquea T015–T026 (sentido por factor).
- Phase 2 (US3) antes de las demás (las demás usan `ConfiguracionEntidades`).
- Phase 3 (US4) es independiente después de T003.
- Phase 4 (US2) antes de Phase 5 (US1): ambas cambian el handler de aplicar y su DTO; la fase 4 no toca el responsable y la 5 agrega `idResponsable` a `EnsamblePos.Aplicar`.
- Phase 6 después de Phases 2–5; T038 al final de Phase 6.

## Paralelismo

- Phase 2: T006, T007, T008, T009 en paralelo (archivos distintos) después de T005.
- Phase 4: T015, T016, T017 y T019, T021, T022 en paralelo.
- Phase 5: T028, T029, T030, T031 en paralelo.
- Phase 6: T035, T036, T037 en paralelo.

## Estrategia

MVP = Phases 1–2 (US3) más Phase 4 (US2) y Phase 5 (US1), porque la aplicación exige las tres. US4 (filtro de opciones) se puede entregar sola. Cada punto de control deja la suite en verde antes de seguir.

## Phase 8: Convergence

- [X] T041 Agregar `tests/Features.Tests/Seguridad/DpiSinRegistroTests.cs`: con un proveedor de registros en memoria (un `ILoggerProvider` propio de la prueba, sin paquetes nuevos), ejecutar `POST /catalogos/responsables` y `POST /pos/{id}/aplicar` con un DPI válido y con uno inexistente, y comprobar que ningún mensaje ni excepción registrado, ni el cuerpo del ProblemDetails de error, contiene el DPI. La prueba debe fallar primero si el DPI aparece; si nace en verde, anotarlo como `[Regresión]`. Corregir el origen del registro si falla per FR-009 y research R6 (partial)
  Resultado: [Regresión] nació en verde: 4 casos (consulta y aplicar, con DPI válido e inexistente) con un `ILoggerProvider` en memoria desde Trace; ningún registro ni cuerpo de error contiene el DPI. Discrimina: con un log temporal que incluía el DPI en `Responsables` fallaron los 4; revertido.
- [X] T042 Unificar la redacción de `specs/010-bodegas-motivos-responsable/spec.md` sin tocar la sección Clarifications (registro histórico): línea 58 (Independent Test de la historia 2: «motivo de egreso y con uno sin egreso» → «cualquier motivo configurado»), título de la historia 2 y FR-012 («egreso del motivo» → «movimiento del motivo»), y el escenario 2 de la historia 1 («rechaza como dato inválido» → «se rechaza como regla de negocio (422)» para un DPI inexistente, y 400 para vacío) per spec.md terminología y contracts/api.md (partial)
  Resultado: `spec.md` unificado: Independent Test y título de la historia 2, FR-012 («movimiento del motivo») y escenario 2 de la historia 1 (422 inexistente, 400 vacío o ausente). Clarifications y cifras intactas.
