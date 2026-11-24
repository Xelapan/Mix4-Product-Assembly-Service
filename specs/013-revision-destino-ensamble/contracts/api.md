# Contrato: 013 Revisión por el área destino

Base `/api/ensambles`. JWT de Mix4 Core. Roles: `INV_ensamblePos.vista` (pantalla; lo valida el front) e `INV_ensamblePos.Validar` (revisión; lo valida también el servicio). Errores ProblemDetails. El código de empleado nunca aparece en respuestas ni mensajes.

| Operación | Quién | Respuesta | Errores |
|---|---|---|---|
| `POST /pos/{id}/enviar-revision` (sin cuerpo) | Cafetería con la bodega de origen | 204 | 404 no existe o bodega ajena; 422 eliminado, no es borrador, falta renglón, motivo, destino o responsable, responsable de baja, error de configuración o descuadre (los faltantes **no** impiden enviar) |
| `POST /pos/{id}/validar` (sin cuerpo) | Rol de revisión + destino asignado | 200 con el mismo cuerpo que antes devolvía aplicar (movimientos, responsable `{idEntidad, nombre}`) | 403 sin el rol; 404 no visible; 422 no está en revisión, quien valida es el creador, responsable de baja, destino inválido; 422 con lista de faltantes; si otro lo validó, rechazó o auto-aplicó antes: el mismo código que el conflicto actual de aplicar, con «El ensamble ya fue validado / rechazado / aplicado automáticamente.»; 422 si el destino ya no es válido o un plato tiene error de configuración; 404 si está eliminado |
| `POST /pos/{id}/rechazar` `{ "motivo": "..." }` | Rol de revisión + destino asignado | 204 | 400 motivo vacío o > 500; 403 sin el rol; 404 no visible; 422 no está en revisión o es el creador |
| `GET /pos/revision` | Rol de revisión | 200 `[ { idEnsamblePos, fecha, fechaEnvio, fechaLimite, idBodega, bodega, idUsuarioMix3, usuario, usuarioEnvio, idMotivo, motivo, idDestino, destino, renglones, idResponsable, responsable } ]` con todos los En revisión de sus destinos, sin filtro de fechas, del más antiguo al más reciente | 403 sin el rol |
| `GET /pos/revision/{id}` | Rol de revisión + destino asignado | 200: el mismo cuerpo del detalle más `vistaPrevia` (acumulado, por ítem y faltantes) calculada sobre lo guardado | 403 sin el rol; 404 si no está En revisión o el destino no es suyo |
| `POST /pos/{id}/aplicar` | — | **Se retira** (404): lo reemplazan `enviar-revision` y `validar` | — |

## Cambios en operaciones existentes

- `estado` admite `"EnRevision"` en listado, detalle y filtros (`estado=EnRevision`).
- Detalle: nuevos campos `usuarioEnvio`, `fechaEnvio`, `usuarioRevision`, `fechaRevision`, `motivoRechazo`, `aplicadoAutomatico`, `fechaLimite`. Los usuarios se devuelven por nombre, como `usuario`; en la auto-aplicación `usuarioRevision` es «Sistema». `fechaLimite` es la hora límite (18:00 del día siguiente al envío; se mueve al día siguiente si un intento falla) y se llama igual en «Por revisar» y en el detalle.
- Listado y detalle normales: sin cambios de visibilidad (bodega de origen). El revisor usa `GET /pos/revision` y `GET /pos/revision/{id}`.
- Editar encabezado, renglones, responsable o eliminar un ensamble En revisión: 422 «El ensamble está en revisión y no se puede modificar.».
- Listado: el resumen suma `totalEnRevision`.
- Ticket: en revisión se imprime como el de borrador, con la marca `*** EN REVISION - SIN APLICAR ***` (la de borrador es `*** BORRADOR - SIN APLICAR ***`).
- Vista previa de un En revisión: se calcula sobre lo guardado; se ignora el renglón sin guardar.

## Front (referencia)

- Cafetería: «Enviar a revisión» reemplaza a «Aplicar ensamble»; el borrador rechazado muestra el motivo.
- La ruta del front pasa del rol `OrdenPago` a `INV_ensamblePos.vista`.
- Revisor (`INV_ensamblePos.Validar`): pestaña «Por revisar» con su propia tabla (`GET /pos/revision`), detalle solo lectura (`GET /pos/revision/{id}`) con «Validar» y «Rechazar» (motivo obligatorio). No ve «Nuevo ensamble» ni acciones de edición.
