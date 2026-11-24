# Research: Código de empleado del responsable

- **Decisión**: el empleado es la entidad de `Gen_Entidad` con `IdTipoEntidad = 8`, de alta (`Debaja IS NULL`), buscada por `Codigo` recortado. **Razón**: confirmado con el usuario; el tipo 10 era el del DPI. **Alternativas**: otra columna u otra tabla (descartadas por el usuario).
- **Decisión**: reutilizar `IdResponsable`; no se guarda el código. **Razón**: la columna ya existe y solo guarda el `IdEntidad`. **Alternativa**: guardar el código (rechazada: debe ser invisible).
- **Decisión**: revalidar por `IdEntidad` al aplicar con el responsable guardado. **Razón**: puede darse de baja entre guardar y aplicar. **Alternativa**: confiar en lo guardado (rechazada).
- **Decisión**: falta de responsable al aplicar = `ValidationException` (400) lanzada en el handler. **Razón**: el validador de forma no ve el valor guardado en la base. **Alternativa**: 422 (descartada por la spec).
- **Decisión**: la consulta del catálogo ya no devuelve el código. **Razón**: FR-005; hoy el DPI se repite en dos respuestas. **Alternativa**: dejarlo (rechazada).
- **Decisión**: sin compatibilidad con `dpiResponsable`. **Razón**: el DPI deja de usarse y el front se actualiza a la vez.
