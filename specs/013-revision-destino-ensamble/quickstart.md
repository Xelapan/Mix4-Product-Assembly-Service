# Quickstart: validar la revisión por el área destino

Requisitos: Docker (Testcontainers). Las pruebas nunca usan MIXJulio.

```bash
dotnet test tests/Domain.Tests
dotnet test tests/Features.Tests --filter "Category!=Manual"
```

Escenarios que deben pasar (ver [contracts/api.md](contracts/api.md) y [data-model.md](data-model.md)):

1. Enviar un borrador completo → 204 y estado `EnRevision`; con faltantes también se envía; sin responsable o sin motivo → 422.
2. En revisión: editar, cambiar el responsable o eliminar → 422; el ticket sale con la marca de sin aplicar.
3. Revisor con rol y destino asignado: `GET /pos/revision` trae los pendientes de cualquier fecha y ninguno de otros destinos.
4. Validar con existencia → 200, 5 movimientos a nombre del revisor y cifras 90.27024 / 87.20401 intactas; con faltantes → 422 con la lista, sin escribir.
5. Rechazar sin motivo → 400; con motivo → 204, vuelve a borrador y el detalle muestra el motivo.
6. El creador no puede validar ni rechazar (422); sin el rol → 403; destino ajeno → 404.
7. Reloj falso a las 18:00 del día siguiente al envío (enviado lunes 9:00 o lunes 23:00 → martes 18:00): la auto-aplicación aplica a nombre del usuario de sistema con `aplicadoAutomatico = true`; con faltantes deja `fechaLimite` a las 18:00 del día siguiente; el detalle muestra «Sistema».
8. Validar y auto-aplicar a la vez: un solo juego de movimientos.
9. `POST /pos/{id}/aplicar` → 404.

Prueba manual (opcional, la hace el usuario en MIXJulio): configurar `EnsamblePos:RolRevision` y el rol en Mix4 Core, asignar GESTION TALENTO HUMANO al revisor y recorrer el flujo desde el front.
