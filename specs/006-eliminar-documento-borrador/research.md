# Research: Eliminar documento de consumo en borrador

## R1 · Cómo se ocultan los eliminados

- **Decision**: filtro global de EF Core en `EnsambleCafeteriaConfiguration`: `builder.HasQueryFilter(d => d.Debaja == null)`.
  Aplica a todas las consultas sobre `Documentos`. En el proyecto hay 7 lecturas:
  - `AutorizacionCafeteria.ValidarDocumentoAsync` y `CargarDocumentoAsync`;
  - el listado, el detalle y las materias primas de la 005;
  - la vista previa de la 003.

  Las navegaciones `Renglones`/`Opciones` dependen del documento y no necesitan filtro propio.
- **Rationale**:
  - FR-004 pide que un eliminado sea inexistente en todas las operaciones. Con el filtro global, toda consulta nueva lo
    hereda sin acordarse de la condición.
  - `ValidarDocumentoAsync` y `CargarDocumentoAsync` ya lanzan `NoEncontradoException` si no hay fila, así que el 404
    sale solo, igual que en el listado, que deja de contarlos en el total.
- **Alternatives considered**: `Where(d => d.Debaja == null)` en `AutorizacionCafeteria` y en el listado, como pedía la
  entrada del plan. Se descarta porque la vista previa y el detalle leen `Documentos` directamente y habría que
  repetirlo en 7 sitios.
- **Nota para pruebas**: las pruebas que verifican la baja leen con `IgnoreQueryFilters()`. El código de producción no
  usa `IgnoreQueryFilters()` (una regla de arquitectura lo prohíbe en `Features/`).

## R2 · Fecha y usuario de la baja

- **Decision**:
  - `Debaja` = `IRelojGuatemala` (misma fuente que `Fecha` y `FechaAplicado`).
  - `IdUsuarioBajaMix4` = `IUsuarioActual.IdUsuarioMix4`: null si el claim falta y 403 si no es numérico (regla de la 005).
  - No se guarda el id de Mix3 de quien elimina (Clarifications).
- **Rationale**: mismas fuentes que la creación y la aplicación.

## R3 · Concurrencia aplicar ↔ eliminar ↔ eliminar

- **Decision**: `Debaja` también es `IsConcurrencyToken()`. EF incluye en el `WHERE` del `UPDATE` los valores originales
  de todos los tokens (`Estado = 0 AND Debaja IS NULL`).
  - Aplicar un documento que otra solicitud eliminó, o eliminar uno que otra solicitud aplicó, da `DbUpdateConcurrencyException`.
  - Al capturarla, el handler vuelve a leer el documento sin rastreo (con `IgnoreQueryFilters` solo en Infrastructure o
    en una consulta auxiliar de `AutorizacionCafeteria`), para dar el mensaje correcto:
    - eliminado → 404 «no fue encontrado»;
    - aplicado → 422 «El documento ya fue aplicado.».
  - Lo mismo se ajusta en `AplicarDocumentoHandler`.
- **Aprobado por el usuario (2026-10-28)**: gana la primera operación que guarda; la segunda no tiene efecto y
  responde con error (404 si el documento ya fue eliminado, 422 si ya fue aplicado). Sin reintentos.
- **Rationale**: FR-007 y casos límite. Sin el token, el `UPDATE` de aplicar (`WHERE Estado = 0`) no vería la baja y el
  documento quedaría aplicado y eliminado.
- **Alternatives considered**: bloquear la fila con `UPDLOCK` al cargar. Se descarta porque cambia la carga de todos los
  comandos.
- **Fuera de alcance**: agregar o editar renglones a la vez que se elimina solo escribe filas hijas y no compite por el
  token. El documento queda eliminado igual (invisible) y no hay efecto en inventario. Se acepta.

## R4 · Regla «solo quien lo creó»

- **Decision**: opción `Eliminacion:SoloCreador` (bool, por defecto `false`), leída con `IConfiguration` en cada
  solicitud, como `Origen:TiposEntidad`, así que se cambia editando appsettings sin recompilar. Activada, el handler
  compara `IUsuarioActual.IdUsuarioMix3` con `documento.IdUsuario` sin distinguir mayúsculas (Guid en texto); si son
  distintos lanza `AccesoDenegadoException` → 403.
- **Orden de reglas**:
  1. existencia y bodega (404);
  2. creador (403);
  3. borrador (422).

  Así un documento ajeno de otra bodega nunca revela su existencia.
- **Alternatives considered**: permiso en el token de Mix4. Descartado en Clarifications.

## R5 · Respuesta y contrato

- **Decision**: `DELETE /api/ensambles/documentos/{id:int}` → 204 sin cuerpo. Los errores salen como ProblemDetails del
  `GlobalExceptionHandler` (400, 401, 403, 404 y 422), sin códigos nuevos.
