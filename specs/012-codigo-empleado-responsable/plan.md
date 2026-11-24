# Implementation Plan: Código de empleado del responsable (reemplaza al DPI)

**Branch**: `012-codigo-empleado-responsable` | **Date**: 2026-11-19 | **Spec**: [spec.md](spec.md)
Sin dependencias nuevas; sin migración, tablas ni SPs nuevos (se reutiliza `Pro_EnsambleCaf.IdResponsable`).

## Technical Context

.NET 10, EF Core 10.0.14 (LINQ, `AsNoTracking` en lecturas), MediatR 14.2.0, FluentValidation 12.2.0, AutoMapper 14.0.0 (solo lectura), xUnit/Shouldly/Testcontainers. Tablas compartidas de MIX3 solo lectura (`Gen_Entidad`).

## Constitution Check (v3.6.2)

| Principio | Estado |
|---|---|
| I Vertical slice | OK: un slice nuevo `GuardarResponsable`; los cambios en Crear, Aplicar y el catálogo viven en sus slices. Sin controllers. |
| II Agregado único | OK: `EnsamblePos.AsignarResponsable` valida «solo borrador» dentro del agregado. |
| III Dominio libre de infraestructura | OK: el dominio solo gana un método; el puerto `IResponsables` ya existe. |
| IV CQRS | OK: guardar es `ICommand`; la consulta del catálogo no instancia el agregado. |
| V AutoMapper solo lectura | OK: sin mapeos nuevos de escritura. |
| VI Forma vs negocio | OK: el validador revisa solo forma (recorte, ≤ 50, no vacío donde se exige); «es empleado de alta» es negocio y vive en el handler/puerto. |
| VII Pipelines | OK: Validation y Transaction ya cubren los comandos. |
| VIII/IX EF y tablas compartidas | OK: lectura LINQ de `Gen_Entidad` por `Codigo` e `IdTipoEntidad = 8`; sin escrituras ni migración. |
| X 5 decimales | No aplica. |
| XI Seguridad servidor | OK: guardar el responsable valida sesión y bodega (`CargarEnsamblePosAsync`, 404 si es ajena); la consulta del catálogo exige bodega de origen permitida. |
| XII Reloj | No aplica. |
| XIII Transacción | OK: aplicar mantiene su transacción única; la validación del responsable ocurre antes de escribir. |
| XIV Test-first | OK: pruebas rojas primero (ver Pruebas). |
| XV Analyze solo lectura | OK. |

Sin violaciones; no hay enmienda ni Complexity Tracking.

## Diseño

- **Puerto**: `IResponsables.BuscarPorDpiAsync` pasa a `BuscarPorCodigoAsync(codigo)` y se agrega `BuscarPorIdAsync(idEntidad)`; ambos filtran `IdTipoEntidad == 8 && Debaja == null`. El registro `Responsable` queda `(IdEntidad, Nombre)`: sin DPI ni código. Con varios códigos iguales manda el mayor `IdEntidad`.
- **Dominio**: `EnsamblePos.AsignarResponsable(int? idResponsable)` con `AsegurarBorrador()`; `null` lo quita. `Aplicar` no cambia.
- **Crear** (`POST /pos`): `CrearEnsamblePosRequest(IdBodega, CodigoEmpleado = null)`; si llega, el handler lo resuelve (422 si no existe, sin crear nada) y lo asigna.
- **Guardar responsable** (nuevo slice `Features/EnsambleCafeteria/GuardarResponsable/`): `PUT /pos/{id}/responsable` con `{ codigoEmpleado }`; vacío o nulo lo quita; 422 si el código no existe o el ensamble está aplicado; 404 si no existe o la bodega es ajena; responde 204.
- **Aplicar**: `AplicarEnsamblePosRequest(CodigoEmpleado)` opcional. El handler usa el código enviado (422 si no existe) o, si no viene, revalida el guardado con `BuscarPorIdAsync` (422 si ya no es de alta); si no hay ninguno lanza `ValidationException` (400) sin escribir. El responsable se muestra por nombre en las observaciones de los movimientos, igual que hoy.
- **Catálogo** (`POST /catalogos/responsables`): cuerpo `{ codigoEmpleado }`; responde `{ idEntidad, nombre }` (ya no repite el código).
- **Respuesta de Aplicar**: el objeto `responsable` pasa a `{ idEntidad, nombre }`.
- **Lectura**: `NombresConsulta.ResponsablesAsync` ya devuelve solo el nombre; el detalle y el listado muestran el responsable también de borradores porque leen `IdResponsable` sin condicionar al estado.
- **Privacidad**: ningún mensaje de error ni registro incluye el código; los mensajes son fijos («El código de empleado indicado no corresponde a un empleado de alta.»).

## Pruebas (TDD)

Dominio: `AsignarResponsable` en borrador, quitar con `null`, rechazo en aplicado. Integración (Testcontainers): guardar/quitar/cambiar, 422 con código inexistente o de otro tipo (incluido tipo 10 y DPI), 404 de bodega ajena, aplicar con guardado, con código enviado que reemplaza al guardado, con guardado dado de baja (422 sin escribir), sin ninguno (400), crear con código válido e inválido, el catálogo sin código en la respuesta, y que ninguna respuesta ni observación de movimiento contenga el código. Se adaptan los tests de la 010 que usaban `dpiResponsable`. Cifras 90.27024 y 87.20401 intactas.

## Documentos a actualizar al cerrar

`docs/Ensamble_de_Combos_POS.md` (sección «Responsable por DPI»), `specs/010-bodegas-motivos-responsable/contracts/` (nota de reemplazo) y `appsettings.example.json` no cambia.
