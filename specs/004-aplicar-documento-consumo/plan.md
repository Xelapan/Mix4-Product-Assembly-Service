# Implementation Plan: Aplicar el documento de consumo

**Branch**: `004-aplicar-documento-consumo` | **Date**: 2026-10-27 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/004-aplicar-documento-consumo/spec.md`

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` §«Regla de movimientos», §«Regla de cuadre»,
§«Aclaraciones para escribir los movimientos», §«Secuencia completa», §«4 · Aplicación y movimientos»,
§«Escrituras al aplicar» y el método `Aplicar` del código de referencia (ya corregido para usar la fecha
de aplicación). El C# del documento es referencia de reglas, no de implementación.

## Summary

Un slice de comando `Features/EnsambleCafeteria/AplicarDocumento` (`ICommand<AplicarDocumentoDto>`).
La transacción la abre `TransactionBehavior`; todo el legado se escribe con el mismo
`EnsambleCafDbContext`, así que comparte conexión y transacción. El handler:

1. carga el agregado con `CargarDocumentoAsync` (404 si es de otra bodega) y le pide
   `VerificarAplicable()` (borrador, con renglones, con destino);
2. valida el destino en el legado (existe, dado de alta, tipo permitido, distinto de la cafetería);
3. recalcula con el `ServicioCalculoEnsamble` de la 001, construido con un `IExistencias` que lee
   **con `UPDLOCK, HOLDLOCK`**, de modo que las existencias del cálculo quedan bloqueadas hasta el commit;
4. el agregado verifica el cálculo (`VerificarCalculo`): faltantes → 422 con la lista; error de
   configuración o descuadre → 422 con los motivos;
5. un armador puro de dominio (`PlanAplicacion.Armar`) produce los cuatro `Movimiento` (egreso 23 con
   normal + gasto unidos por artículo, ingreso 22, recepción 50, entrega 51), con la observación
   «Documento {n} · {observación final}», el usuario de la sesión (Guid), la fecha de aplicación y los
   totales a 5 decimales;
6. el puerto `IMovimientosInventario` (implementado en `Infrastructure/Legado`) inserta cada movimiento
   con su detalle, mueve existencias (bloqueando primero las filas) y escribe la bitácora de negativos;
   después inserta `Pro_Ensamble`;
7. `documento.Aplicar(calculo, ids, fecha)` cambia el estado; `SaveChanges` actualiza `Pro_EnsambleCaf`
   con `WHERE Estado = 0` (token de concurrencia). Si no afecta una fila, se aborta y la transacción se
   revierte: «El documento ya fue aplicado.»

No se registran pedidos; la tabla de pedidos no forma parte del microservicio (documento de referencia y clarificación).

## Technical Context

**Language/Version**: C# 14 / .NET 10

**Primary Dependencies**: las existentes (EF Core 10.0.14, MediatR 14.2.0, FluentValidation 12.2.0).
Sin paquetes nuevos. Sin AutoMapper (comando; respuesta con mapeo manual).

**Storage**: SQL Server Mix3. Escribe `Inv_Movimiento`, `Inv_MovimientoDetalle`, `Inv_Existencias`,
`Inv_BitacoraExistenciasNegativas`, `Pro_Ensamble` (modelos de escritura, constitución 3.3.0 VIII) y
`Pro_EnsambleCaf`. Lee `Gen_Entidad` para el destino y `Pro_ObtenerFormulacion`/`Gen_Articulo` vía los
puertos de la 001.

**Testing**: `tests/Domain.Tests` (armador del plan con el 1052 y la sandía del 1053, `Movimiento`,
`EnsambleCafeteria.Aplicar`); `tests/Features.Tests` con Testcontainers: esquema `mix3-minimo.sql` +
`legado-004.sql`, documento 1052 y existencias «Antes» sembrados por SQL, **dobles** de `IFormulaciones`
y `ICatalogoArticulos` con los datos del 1052 (el SP no existe en el contenedor) y existencias reales con
bloqueo.

**Target Platform / Project Type**: mismo microservicio (web service).

**Performance Goals**: SC-005 < 3 s para 20 renglones. Una llamada al SP por (artículo, cantidad) (caché
de la 001); una lectura con bloqueo por bodega y movimiento.

**Constraints**: todo o nada en una transacción; bloqueo de existencias (XIII); 5 decimales con
`Redondeo.A5`; fecha del reloj de Guatemala; usuario de la sesión; sin SQL en string salvo la lectura
con bloqueo.

**Scale/Scope**: 1 slice de comando, 1 puerto nuevo con su implementación, 5 modelos de escritura
legados, 1 armador de dominio, ajustes aprobados en 4 archivos de la 002, 1 migración vacía.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | `Features/EnsambleCafeteria/AplicarDocumento/` con endpoint, command, handler, validador y DTO. |
| II. DDD ligero | ✅ | Invariantes en el agregado (`VerificarAplicable`, `VerificarCalculo`, `Aplicar`); armado de movimientos en un servicio de dominio puro; `CalculadoraEnsamble` sin cambios. |
| III. Dominio sin infraestructura | ✅ | `PlanAplicacion`, `Movimiento`, `FaltanteExistenciasException`, `IMovimientosInventario` solo usan tipos de dominio. |
| IV. CQRS | ✅ | `AplicarDocumentoCommand : ICommand<AplicarDocumentoDto>`; pasa por el agregado y devuelve un resultado. |
| V. AutoMapper | ✅ | No se usa. |
| VI. Forma vs negocio | ✅ | Validador: `IdDocumento > 0`. Reglas (borrador, destino, faltantes, cuadre) en el dominio. |
| VII. Pipelines | ✅ | Logging → Validation → Transaction; el comando usa la transacción del behavior. |
| VIII. EF Core | ✅ (3.3.0) | Modelos de escritura legados en `Infrastructure/Legado`, `ExcludeFromMigrations`, `HasTrigger("ActualizarFechaU")`; consultas `AsNoTracking`; migración `EnsambleCaf_AplicarDocumento` sin operaciones (solo snapshot). |
| IX. Legado | ✅ | Acceso solo desde `Infrastructure/Legado`, misma transacción. SQL en string: únicamente la lectura de `Inv_Existencias WITH (UPDLOCK, HOLDLOCK)` (justificada en research R3). Sin tabla de pedidos. |
| X. 5 decimales | ✅ | `Cantidad`/`Monto`; totales Σ A5(cantidad × costo); existencias nuevas A5(saldo + delta). |
| XI. Seguridad | ✅ | Sesión obligatoria; `CargarDocumentoAsync` → 404 para documentos ajenos; destino revalidado. |
| XII. Reloj | ✅ | `IRelojGuatemala.Ahora()` para movimientos, `FechaAplicado` y bitácora; usuario del claim `UserMix3Id`. |
| XIII. Bloqueo | ✅ | Toda existencia que se mueve se lee antes con `UPDLOCK, HOLDLOCK` dentro de la transacción. |
| XIV. Test-first | ✅ | Tests de dominio con 90.27025 / 20.53600 / 90.27024 / 400.00000 y sandía 0.03314 / 0.62792 en rojo antes del código; tests de integración en rojo antes del slice. |
| XV | N/A | — |

**Consistencia con el documento**: dos indicaciones de la entrada del plan se descartan porque el
documento (actualizado por el usuario) dice lo contrario: no se registran pedidos para
tiendas, y «sin destino» es un rechazo, no un caso de solo egreso e ingreso.

**Resultado**: pasa (con la enmienda 3.3.0 aprobada). **Re-check post-diseño**: pasa.

## Project Structure

### Documentation (this feature)

```text
specs/004-aplicar-documento-consumo/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/api.md
└── checklists/requirements.md
```

### Source Code (repository root)

```text
Domain/
├── Comun/FaltanteExistenciasException.cs        # NUEVO: lista de Faltante (001) → 422 con faltantes
├── Model/
│   ├── Movimiento.cs                            # CAMBIO 002 (aprobado): Guid usuario, costo ≥ 0, observación única, Sentido, Monto
│   └── DetalleMovimiento.cs                     # CAMBIO 002 (aprobado): Cantidad/Monto
├── Ensamble/Documento/EnsambleCafeteria.cs      # CAMBIO 002 (aprobado): VerificarAplicable, VerificarCalculo, Aplicar (reemplaza MarcarAplicado)
├── Ensamble/Aplicacion/
│   ├── MovimientosAplicados.cs                  # NUEVO: record de ids
│   └── PlanAplicacion.cs                        # NUEVO: armador puro de los 4 movimientos
└── Puertos/IMovimientosInventario.cs            # NUEVO
Infrastructure/
├── Legado/
│   ├── MovimientosInventarioLegado.cs           # NUEVO: implementa IMovimientosInventario
│   ├── ExistenciasConBloqueo.cs                 # NUEVO: IExistencias con UPDLOCK, HOLDLOCK
│   ├── Modelos/ MovimientoLegado · MovimientoDetalleLegado · EnsambleLegado · BitacoraNegativaLegado (+ ExistenciaLegado escribible)
│   ├── Configuraciones/ sus *Configuration (ExcludeFromMigrations; HasTrigger en Existencia)
│   └── LegadoServiceCollectionExtensions.cs     # registra puerto, ExistenciasConBloqueo y el servicio de cálculo con bloqueo (keyed)
└── Persistence/
    ├── EnsambleCafDbContext.cs                  # DbSets nuevos
    ├── Configuraciones/EnsambleCafeteriaConfiguration.cs   # CAMBIO 002 (aprobado): Estado.IsConcurrencyToken()
    └── Migraciones/*_EnsambleCaf_AplicarDocumento.cs       # NUEVA, Up/Down vacíos
Common/Exceptions/GlobalExceptionHandler.cs      # CAMBIO 002 (aprobado): FaltanteExistenciasException → 422 + "faltantes"
Features/EnsambleCafeteria/AplicarDocumento/
├── AplicarDocumentoEndpoint.cs · AplicarDocumentoCommand.cs · AplicarDocumentoHandler.cs
├── AplicarDocumentoValidator.cs
└── AplicarDocumentoDto.cs                       # DTO + mapeo manual
tests/
├── Domain.Tests/Ensamble/PlanAplicacionTests.cs · MovimientoTests.cs
├── Domain.Tests/EnsambleCafeteria/AplicarTests.cs
└── Features.Tests/EnsambleCafeteria/AplicarDocumentoTests.cs
    └── Infraestructura/ BaseDatos004Fixture.cs (carga legado-004.sql) · ApiFactoryAplicar.cs · DoblesCalculo1052.cs · Siembra1052.cs
```

**Structure Decision**: un slice de comando; dominio puro para el armado y las invariantes; toda la
escritura del legado detrás de un puerto en `Infrastructure/Legado`, siguiendo el patrón actual de la
001 (decisión del usuario para esta feature). Los datos del 1052 de `Domain.Tests/Datos` se enlazan en
`Features.Tests` sin copiarlos.

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| Enmienda constitución 3.3.0 (VIII: modelos de escritura legados) | Aplicar exige escribir 5 tablas de Mix3; el usuario prefiere EF/LINQ a SQL en string. Aprobada. | `ExecuteSql` con INSERT/UPDATE en string (enmendar IX). |
| Cambios en archivos de la 002 (Gemini): `EnsambleCafeteria`, `EnsambleCafeteriaConfiguration`, `GlobalExceptionHandler`, `Movimiento`/`DetalleMovimiento` | Invariantes de aplicación en el agregado, actualización condicionada a `Estado = 0`, 422 con faltantes y reglas de «Aclaraciones para escribir los movimientos». Aprobados por el usuario. | Duplicar `Movimiento` y actualizar el documento con `ExecuteUpdate` fuera del agregado (rompe IV). |
| Migraciones vacías (`EnsambleCaf_AplicarDocumento` y `EnsambleCaf_EstadoConcurrencia`) | Los modelos nuevos y luego el token cambian el snapshot; sin migración EF reporta cambios pendientes al migrar. | Omitirla (falla `MigrateAsync` en los tests). |
| Dobles de `IFormulaciones` y `ICatalogoArticulos` en integración | `Pro_ObtenerFormulacion` no existe en el contenedor (decisión de la 003); las existencias y todas las escrituras sí son reales. | Reproducir el SP y sus tablas. |
