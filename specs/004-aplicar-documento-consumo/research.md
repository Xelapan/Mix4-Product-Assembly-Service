# Research: Aplicar el documento de consumo

## R1 · Transacción compartida

- **Decision**: el handler no abre transacción. `TransactionBehavior` abre la de `EnsambleCafDbContext`
  (READ COMMITTED) y todas las escrituras, legado incluido, usan ese mismo contexto.
- **Rationale**: principio VII y XIII; una sola conexión y una sola transacción sin `SqlConnection`.
- **Alternatives**: transacción propia en el handler (duplica el behavior); `TransactionScope` (innecesario).

## R2 · Escritura del legado con EF Core

- **Decision**: modelos de escritura en `Infrastructure/Legado/Modelos` para `Inv_Movimiento`,
  `Inv_MovimientoDetalle`, `Pro_Ensamble`, `Inv_BitacoraExistenciasNegativas` y `Inv_Existencias`, con
  `ExcludeFromMigrations`. Inserciones con `Add` + `SaveChangesAsync` (para obtener los identity);
  actualización de existencias con `ExecuteUpdateAsync` (LINQ). `Inv_Existencias` declara
  `HasTrigger("ActualizarFechaU")`.
- **Rationale**: constitución 3.3.0 (VIII), aprobada por el usuario; sin SQL en string.
- **Columnas**: `Inv_Movimiento.Observaciones` es `text` (`HasColumnType("text")`, no Unicode);
  `Fecha` es `date`; `IdUsuario` `uniqueidentifier`; `Reclasificado` `bit`. Detalle en `decimal(18,9)`.
  Valores fijos del documento: `Estado` 1, `NoFactura`/`Serie` '', `Iva`/`Isr` 0, `Reclasificado` 0,
  `IdArea` 0.
- **Alternatives**: `ExecuteSql` con INSERT (rechazado por el usuario); reusar `Domain/Model/Movimiento`
  como entidad EF (prohibido: el legado no puede ser entidad de dominio).

## R3 · Bloqueo de existencias (única SQL en string)

- **Decision**: `ExistenciasConBloqueo` compone
  `db.Existencias.FromSql($"SELECT IdEntidad, IdArticulo, Cantidad FROM Inv_Existencias WITH (UPDLOCK, HOLDLOCK)")`
  con `.Where(e => e.IdEntidad == idBodega && ids.Contains(e.IdArticulo)).OrderBy(e => e.IdArticulo).AsNoTracking()`.
  `HOLDLOCK` bloquea también el rango de filas inexistentes, así que nadie inserta la misma existencia.
- **Rationale**: EF no tiene hints de tabla; principio IX lo permite solo para esto.
- **Orden de bloqueo**: materias primas de la cafetería (en el cálculo) → ítems de la cafetería (ingreso)
  → ítems del destino (recepción); la entrega reutiliza los bloqueos del ingreso. Dentro de cada lectura,
  por `IdArticulo`. Documentos sin artículos comunes no se esperan.
- **Interbloqueo**: posible solo en cruces raros (cafetería A → destino B y B → A con los mismos ítems).
  Sin reintento (clarificación): error 500 genérico y nada escrito.

## R4 · Recalcular con existencias bloqueadas sin tocar la 001

- **Decision**: registrar un `ServicioCalculoEnsamble` con clave `"aplicar"`, construido con
  `IFormulaciones`, `ICatalogoArticulos` y `ExistenciasConBloqueo`. El cálculo lee las existencias de las
  materias primas una sola vez, ya bloqueadas, y sus faltantes son definitivos hasta el commit.
- **Rationale**: cero cambios en la 001; la vista previa sigue sin bloquear.
- **Alternatives**: calcular y luego bloquear y revalidar (dos lecturas y lógica de faltantes duplicada).

## R5 · Una aplicación por documento

- **Decision**: `Estado` como token de concurrencia (`IsConcurrencyToken()`); `SaveChanges` genera
  `UPDATE Pro_EnsambleCaf … WHERE IdDocumento = @id AND Estado = 0`. `DbUpdateConcurrencyException` se
  traduce en el handler a `ReglaNegocioException("El documento ya fue aplicado.")`; el behavior hace
  rollback de los movimientos ya insertados.
- **Escenarios**: si la segunda solicitud carga el documento después del commit, el agregado la rechaza
  de entrada; si lo cargó antes, espera el bloqueo de existencias, revalida y falla en el `UPDATE` (o por
  faltante). En ambos casos una sola aplicación queda.
- **Alternatives**: `ExecuteUpdate` con condición fuera del agregado (rompe IV); bloquear el documento
  con `UPDLOCK` (SQL extra).

## R6 · Armado de movimientos

- **Decision**: `PlanAplicacion.Armar(documento, calculo, tipos, idUsuario, fecha)` en el dominio:
  - Egreso: `calculo.MateriasPrimas` agrupadas por `IdArticulo` (normal + gasto), cantidad sumada, mismo
    costo y precio de catálogo.
  - Ingreso, recepción y entrega: `calculo.Items` (con y sin fórmula), costo unitario y precio de catálogo.
  - Recepción: `IdBodega` = destino, `IdEntidad` = cafetería; entrega: al revés.
  - Observación: «Documento {IdDocumento} · {ObservacionFinal}» o «Documento {IdDocumento}».
  - `Sentido`: salida (egreso, entrega) o entrada (ingreso, recepción) sobre `IdBodega`.
- **Rationale**: puro y probado con las cifras del documento.

## R7 · Movimiento según «Aclaraciones para escribir los movimientos»

- **Decision**: ajustar `Domain/Model/Movimiento` (aprobado): `Guid IdUsuario`; cantidad > 0, costo y
  precio ≥ 0; una sola fábrica por tipo con la observación recibida; sin «Ensamble Ingreso: Movimiento
  No. …»; rechazo de un segundo renglón del mismo artículo; totales con `Monto`.

## R8 · Existencias y bitácora

- **Decision**: por línea, `nuevo = A5(saldo bloqueado + delta)`. Si la fila existe, `ExecuteUpdate` con el
  valor; si no, `Add`. Si `nuevo < 0`, fila en la bitácora con `IdMovInventario`, `IdArticulo`,
  `IdEntidad`, `Cantidad = nuevo` y `FechaOperacion` del reloj de Guatemala.

## R9 · Errores y respuesta

- **Decision**: faltantes → `FaltanteExistenciasException(faltantes)` → 422 con `extensions.faltantes`
  (artículo, nombre, requerido, existencia, falta). Destino ausente o inválido, error de configuración,
  descuadre, sin renglones y ya aplicado → `ReglaNegocioException` → 422. Documento ajeno → 404. Éxito →
  200 con números, totales y fecha (contrato en `contracts/api.md`).

## R10 · Pruebas de integración

- **Decision**: `BaseDatos004Fixture` deriva del fixture actual y además ejecuta `legado-004.sql`.
  Siembra por SQL: documento 1052 (Esperanza → GTH), existencias «Antes» de Esperanza y de Parque Central
  (Pan Q0.50 en 0). Dobles con los datos de `tests/Domain.Tests/Datos/Documento1052.cs` (enlazado).
  Verificación de «sin escrituras» por suma de verificación de `Inv_*`, `Pro_Ensamble` y `Pro_EnsambleCaf`.
  Concurrencia: 100 solicitudes en paralelo del mismo documento; dos documentos que comparten Pan Q0.50
  con existencia para uno solo.
