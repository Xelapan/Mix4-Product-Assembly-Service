# Tasks: Código de empleado del responsable (reemplaza al DPI)

**Input**: `specs/012-codigo-empleado-responsable/` (spec, plan, research, data-model, contracts/api.md, quickstart)
TDD estricto (constitución XIV): cada PRUEBA se ejecuta y falla antes de su implementación; si nace en verde se anota `[Regresión]`. Sin dependencias, migraciones ni SPs nuevos. El código de empleado nunca se escribe en respuestas, registros, observaciones ni mensajes de error.

## Phase 1: Fundamentos (bloquean las historias)

- [X] T001 [P] PRUEBA de dominio en `tests/Domain.Tests/EnsambleCafeteria/AsignarResponsableTests.cs`: `AsignarResponsable(int?)` asigna en borrador, quita con `null` y lanza `ReglaNegocioException` si el ensamble está aplicado o eliminado per FR-003, FR-009 (missing)
- [X] T002 Implementar `EnsamblePos.AsignarResponsable(int? idResponsable)` con `AsegurarBorrador()` en `Domain/EnsamblePos/EnsamblePos.cs` per FR-003 (missing)
- [X] T003 Cambiar el sembrado de pruebas: el colaborador 98001 «Responsable Alta» pasa a entidad de tipo 8 de alta con `Codigo` de empleado «7499», y agregar uno de baja, uno de tipo 10 con otro código y uno repetido con mayor `IdEntidad`; ajustar `tests/Features.Tests/Infraestructura/AplicarHttp.cs` (`CodigoValido`, cuerpo `{ codigoEmpleado }`) y el script `tests/Features.Tests/Esquema/mix3-minimo.sql`, que es donde se inserta el 98001 per FR-001 (partial)
- [X] T004 PRUEBA de integración en `tests/Features.Tests/Catalogos/ResponsablesTests.cs`: `BuscarPorCodigoAsync` y `BuscarPorIdAsync` solo devuelven entidades de tipo 8 de alta, recortan el código, toman el mayor `IdEntidad` si se repite y no devuelven el tipo 10 ni el DPI per FR-001, Edge Cases (missing) [Cobertura] el puerto se prueba por el catálogo (`ObtenerResponsableTests`: tipo 8 de alta, recorte, mayor `IdEntidad`, tipo 10, baja y DPI) y por Aplicar y Guardar (`BuscarPorIdAsync`: guardado dado de baja), sin una clase aparte.
- [X] T005 Cambiar el puerto en `Domain/Puertos/IResponsables.cs` (`Responsable(int IdEntidad, string Nombre)`, `BuscarPorCodigoAsync`, `BuscarPorIdAsync`) y su implementación LINQ en `Infrastructure/Persistence/Responsables.cs` con `IdTipoEntidad == 8 && Debaja == null` per FR-001, FR-004 (partial)

## Phase 2: US1 - Aplicar con el código de empleado (P1)

**Prueba independiente**: aplicar un borrador sin responsable con un código existente, inexistente y vacío.

- [X] T006 [P] [US1] PRUEBA en `tests/Features.Tests/Validadores/AplicarEnsamblePosValidatorTests.cs`: `codigoEmpleado` opcional, recortado, de «máximo 50 caracteres»; nulo, vacío o solo espacios cuenta como «sin código» y no es error de forma per FR-001, FR-002 (partial)
- [X] T007 [US1] PRUEBAS de integración en `tests/Features.Tests/EnsambleCafeteria/AplicarEnsamblePosTests.cs`: aplicar con código válido guarda el responsable; código inexistente, de baja, tipo 10 o un DPI da 422 sin escribir; sin código y sin guardado da 400 sin escribir; mensajes sin el código per FR-001, FR-002, FR-005, US1/AC1-AC3 (partial)
- [X] T008 [US1] Cambiar `AplicarEnsamblePosCommand`, `AplicarEnsamblePosRequest`, validador y handler de `DpiResponsable` a `CodigoEmpleado` opcional en `Features/EnsambleCafeteria/AplicarEnsamblePos/`: el enviado manda, si no viene se usa el guardado (revalidado con `BuscarPorIdAsync`, 422 si ya no es de alta), y sin ninguno se lanza `ValidationException` (400) antes de escribir; mensajes fijos sin el código per FR-001, FR-002 (partial)
- [X] T009 [US1] Cambiar `AplicarEnsamblePosDto` (`responsable` pasa a `{ idEntidad, nombre }`) en `Features/EnsambleCafeteria/AplicarEnsamblePos/AplicarEnsamblePosDto.cs` y actualizar los tests que leen `dpi` de la respuesta per FR-005 (partial)

## Phase 3: US2 - Guardar o quitar el responsable antes de aplicar (P1)

**Prueba independiente**: guardar el responsable de un borrador, ver el detalle y aplicar sin enviar código.

- [X] T010 [US2] PRUEBAS de integración en `tests/Features.Tests/EnsambleCafeteria/GuardarResponsableTests.cs`: `PUT /pos/{id}/responsable` guarda (204) y el detalle y el listado muestran el nombre en el borrador; vacío o nulo lo quita; código inexistente da 422 y conserva al anterior; ensamble aplicado da 422; bodega ajena o inexistente da 404; sin sesión 401 per FR-003, FR-007, FR-008, US2/AC1-AC5, AC7 (missing)
- [X] T011 [US2] Crear el slice `Features/EnsambleCafeteria/GuardarResponsable/` (`GuardarResponsableCommand` como `ICommand`, validador de forma, handler con `CargarEnsamblePosAsync` y `BuscarPorCodigoAsync`, endpoint `PUT /pos/{id:int}/responsable`) per FR-003, FR-008 (missing)
- [X] T012 [US2] PRUEBAS de integración en `AplicarEnsamblePosTests.cs`: aplicar sin código usa el guardado; el código enviado reemplaza al guardado; con el guardado dado de baja da 422 sin escribir y el borrador conserva su responsable per FR-002, US2/AC2, AC3, AC9 (missing)
- [X] T013 [US2] PRUEBAS de integración en `tests/Features.Tests/EnsambleCafeteria/CrearEnsamblePosTests.cs`: `POST /pos` con `codigoEmpleado` válido nace con responsable; inválido da 422 y no crea nada; sin código nace sin responsable per FR-009, US2/AC8 (missing)
- [X] T014 [US2] Agregar `CodigoEmpleado` opcional a `CrearEnsamblePosRequest`/`CrearEnsamblePosCommand` y resolverlo en `Features/EnsambleCafeteria/CrearEnsamblePos/CrearEnsamblePosHandler.cs` antes de guardar per FR-009 (missing)

## Phase 4: US3 - Consultar al empleado por su código (P2)

**Prueba independiente**: consultar un código existente, inexistente y con espacios.

- [X] T015 [P] [US3] PRUEBAS en `tests/Features.Tests/Catalogos/ObtenerResponsableTests.cs`: cuerpo `{ codigoEmpleado }`, respuesta `{ idEntidad, nombre }` sin repetir el código, 404 si no existe, 400 si está vacío o pasa de 50 caracteres, recorte de espacios, acceso solo con bodega de origen permitida per FR-006, US3/AC1-AC2 (partial)
- [X] T016 [US3] Cambiar `Features/Catalogos/ObtenerResponsable/` (`ObtenerResponsableRequest`, query, validador con «máximo 50 caracteres», handler y mensaje fijo sin el código) per FR-005, FR-006 (partial)

## Phase 5: Cierre

- [X] T017 [P] PRUEBA en `tests/Features.Tests/Seguridad/DpiSinRegistroTests.cs` (renombrar a `CodigoEmpleadoSinRegistroTests`): el código no aparece en respuestas, ticket, observaciones de los movimientos, registros ni errores, en aplicar, guardar, crear y catálogo per FR-005, SC-003 (partial)
- [X] T018 Retirar del código y de las pruebas toda referencia viva a `dpiResponsable`, `BuscarPorDpiAsync` y al tipo 10 (verificar con búsqueda en `Features`, `Domain`, `Infrastructure` y `tests`) per FR-001 (partial)
- [X] T019 [P] Actualizar `docs/Ensamble_de_Combos_POS.md` (sección «Responsable por DPI» → código de empleado, guardar antes de aplicar, 400/422), la nota de reemplazo en `specs/010-bodegas-motivos-responsable/contracts/` y los `/// <summary>` que mencionan el DPI per FR-001, FR-005 (partial)
- [X] T020 Resultado 2026-11-19: Domain.Tests 248/248; Features.Tests 433/444 en 8 m 35 s, con 11 fallos: el CORS previo `CorsTests.Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen` (permitido) y 10 de consultas causados por borradores que dejaba `ResponsableEnBorradorTests` en la base compartida; se corrigió eliminando cada borrador al terminar y el grupo `Consultas` se repitió 115/115; cifras 90.27024 / 87.20401 intactas. Ejecutar la suite completa `dotnet test` con `Category!=Manual` en `tests/Domain.Tests` y `tests/Features.Tests`, registrar el resultado aquí y confirmar que 90.27024 y 87.20401 no cambian; el único fallo permitido es `CorsTests.Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen` per SC-004 (partial)

## Dependencias y orden

Fundamentos (T001-T005) → US1 (T006-T009) → US2 (T010-T014) → US3 (T015-T016) → Cierre (T017-T020). US3 solo depende de T005 y puede hacerse en paralelo con US1/US2. Dentro de cada historia, la prueba va antes de la implementación. `[P]` marca tareas en archivos distintos sin dependencia pendiente.

## Estrategia

MVP = Fundamentos + US1 (aplicar con código, sin DPI); luego US2 (guardar/quitar/crear), luego US3 y el cierre. El front y el servicio se despliegan juntos porque `dpiResponsable` deja de aceptarse.
