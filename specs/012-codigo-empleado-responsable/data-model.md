# Data Model: Código de empleado del responsable

Sin cambios de esquema ni migración.

- **EnsamblePos** (`Pro_EnsambleCaf`): `IdResponsable int?` ya existe; ahora puede asignarse en borrador (`AsignarResponsable`, solo si no está aplicado ni eliminado) y quitarse con `null`. Se escribe al aplicar con el responsable resuelto.
- **Responsable** (lectura de `Gen_Entidad`): `IdEntidad`, `Nombre`; filtro `IdTipoEntidad = 8` y `Debaja IS NULL`; el `Codigo` solo se usa para buscar y no sale del servicio. Código recortado, máximo 50 caracteres; con varios iguales, mayor `IdEntidad`.
- **Transiciones**: Borrador (sin o con responsable) → Aplicado (responsable obligatorio, revalidado). Aplicado: el responsable no cambia.
