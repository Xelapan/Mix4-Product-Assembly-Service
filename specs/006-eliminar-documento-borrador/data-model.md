# Data Model: Eliminar documento de consumo en borrador

## Pro_EnsambleCaf (tabla del microservicio): columnas nuevas

| Columna | Tipo | Nulo | Propiedad | Regla |
|---|---|---|---|---|
| `Debaja` | `datetime` | Sí | `EnsambleCafeteria.Debaja : DateTime?` | Null = activo. Hora de Guatemala de la baja. Token de concurrencia (R3). |
| `IdUsuarioBajaMix4` | `int` | Sí | `EnsambleCafeteria.IdUsuarioBajaMix4 : int?` | Id de Mix4 de la sesión que eliminó; null si el token no lo trae. |

Los documentos existentes quedan con las dos columnas en null (activos). La migración `EnsambleCaf_EliminarDocumento`
solo tiene `AddColumn` en `Up` y `DropColumn` en `Down`.

## Agregado `EnsambleCafeteria`

`Eliminar(DateTime fecha, int? idUsuarioMix4)`:
1. Si `Debaja != null` → `ReglaNegocioException("El documento ya fue eliminado.")`. Es un invariante del dominio: por
   la API no se llega aquí porque el filtro devuelve 404 antes.
2. `AsegurarBorrador()` → un documento aplicado da `ReglaNegocioException` (422).
3. Asigna `Debaja = fecha` e `IdUsuarioBajaMix4 = idUsuarioMix4`. No toca renglones, opciones ni movimientos.

`EsActivo => Debaja == null` (de conveniencia, para las pruebas de dominio).

### Estados

```text
Borrador (activo) ──Aplicar──▶ Aplicado (Debaja null, para siempre)
Borrador (activo) ──Eliminar─▶ Borrador eliminado (Debaja con fecha; invisible; terminal)
```

`Estado` no cambia al eliminar; «eliminado» se expresa solo con `Debaja`.

## Configuración

```json
"Eliminacion": { "SoloCreador": false }
```
