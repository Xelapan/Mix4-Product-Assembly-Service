# Contrato: código de empleado del responsable

> **Cambio posterior (feature 013):** `POST /pos/{id}/aplicar` ya no existe, así que el código de empleado deja de enviarse al aplicar. El responsable se guarda (o se indica al crear) en el borrador y **es obligatorio para enviar a revisión**; quien valida no manda ningún código y el servicio vuelve a verificar que el guardado siga siendo un empleado de alta (422 si no). Lo demás de este contrato sigue igual.

El código de empleado nunca se devuelve. Reemplaza al DPI (`dpiResponsable` deja de aceptarse).

| Operación | Cuerpo | Respuesta |
|---|---|---|
| `POST /api/ensambles/catalogos/responsables` | `{ "codigoEmpleado": "7499" }` | 200 `{ "idEntidad": n, "nombre": "..." }`; 404 si no hay empleado de alta con ese código; 400 si está vacío o supera 50 caracteres |
| `POST /api/ensambles/pos` | `{ "idBodega": n, "codigoEmpleado": "7499" }` (el código es opcional) | 201 `{ idEnsamblePos }`; 422 si el código no corresponde a un empleado de alta (no se crea nada) |
| `PUT /api/ensambles/pos/{id}/responsable` | `{ "codigoEmpleado": "7499" }`; vacío o nulo quita al responsable | 204; 422 si el código no existe o el ensamble está aplicado; 404 si no existe o la bodega es ajena |
| `POST /api/ensambles/pos/{id}/aplicar` | `{ "codigoEmpleado": "7499" }` opcional | 200 con `responsable: { idEntidad, nombre }`; el enviado reemplaza al guardado; sin ninguno, 400; guardado dado de baja o código inexistente, 422 |

Regla común: un código nulo, vacío o solo con espacios cuenta como «sin código» (responsable nulo): al guardar quita al responsable y al aplicar usa el guardado; un código con texto válido guarda el `IdEntidad`; uno que no corresponde a un empleado de alta da 422.

El detalle y el listado siguen mostrando `responsable` (nombre) e `idResponsable`, ahora también en borradores. Ningún ticket, observación de movimiento, registro ni mensaje de error contiene el código.
