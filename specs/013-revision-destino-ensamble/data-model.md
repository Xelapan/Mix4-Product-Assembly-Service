# Data Model: Revisión del Ensamble POS por el área destino

## EnsamblePos (`Pro_EnsambleCaf`, tabla propia, migración EF)

Columnas nuevas (todas nulables salvo la marca):

| Columna | Tipo | Regla |
|---|---|---|
| `IdUsuarioEnvio` | `varchar(36)` | GUID de Mix3 de quien envió a revisión. |
| `IdUsuarioMix4Envio` | `int` | Id de Mix4 de quien envió, si el token lo trae. |
| `FechaEnvio` | `datetime` | Reloj de Guatemala. |
| `IdUsuarioRevision` | `varchar(36)` | Quien validó o rechazó; en la auto-aplicación, el usuario de sistema. |
| `IdUsuarioMix4Revision` | `int` | Id de Mix4 del revisor, si lo trae. |
| `FechaRevision` | `datetime` | Momento de validar, rechazar o auto-aplicar. |
| `MotivoRechazo` | `varchar(500)` | Obligatorio al rechazar; recortado; 1–500 caracteres. |
| `AplicadoAutomatico` | `bit` not null, default 0 | 1 solo si lo aplicó la auto-aplicación. |
| `FechaProximoIntento` | `datetime` | Hora límite: 18:00 (configurable) del día siguiente al envío; tras un intento fallido, 18:00 del día siguiente. Nulo fuera de revisión. |

Índice: `(Estado, FechaProximoIntento)` para que la auto-aplicación busque los vencidos.

## Estados

```
Borrador --EnviarARevision--> EnRevision --Validar / AutoAplicar--> Aplicado
    ^                              |
    +----------Rechazar(motivo)----+
```

| Transición | Quién | Valida | Efecto |
|---|---|---|---|
| Enviar | Cafetería (origen permitido) | Estado Borrador, no eliminado; ≥1 renglón, motivo, destino válido, responsable de alta; cálculo aplicable **ignorando faltantes** | `EnRevision`; envío = usuario/fecha; `FechaProximoIntento` = 18:00 del día siguiente; limpia la revisión anterior |
| Validar | Revisor (rol + destino asignado) | Estado EnRevision; revisor ≠ creador; responsable de alta; destino válido; cálculo aplicable **con** existencias (faltantes → 422) | Aplica los 5 movimientos a nombre del revisor; `Aplicado`; revisión = revisor/fecha; `FechaProximoIntento = null` |
| Rechazar | Revisor | Estado EnRevision; revisor ≠ creador; motivo 1–500 | `Borrador`; revisión = revisor/fecha; `MotivoRechazo`; `FechaProximoIntento = null` |
| AutoAplicar | Sistema | Estado EnRevision y `FechaProximoIntento <= ahora`; mismas reglas que Validar | Aplica a nombre de `EnsamblePos:UsuarioSistema`; `AplicadoAutomatico = 1`. Si falla: queda en revisión y `FechaProximoIntento` = 18:00 del día siguiente (el `UPDATE` exige `Estado = EnRevision`) |

Edición del encabezado, renglones, responsable y eliminación: solo en `Borrador`.

## Configuración nueva

| Clave | Uso | Defecto |
|---|---|---|
| `EnsamblePos:RolRevision` | Rol del JWT que habilita revisar | `INV_ensamblePos.Validar` |
| `EnsamblePos:UsuarioSistema` | GUID de Mix3 para la auto-aplicación | `22D87BDD-B966-4883-92C5-F8B1348EDB10` en `appsettings.example.json` |
| `EnsamblePos:AutoAplicacion:IntervaloMinutos` | Cada cuánto busca vencidos | 5 |
| `EnsamblePos:AutoAplicacion:HoraLimite` (variable de entorno `EnsamblePos__AutoAplicacion__HoraLimite`) | Hora del día siguiente al envío en que vence el plazo, en formato 24 h `HH:mm` (p. ej. `18:00`, `07:30`) | `18:00` si no está definida; un valor que no sea `HH:mm` de 24 h (p. ej. `6pm`, `25:00`) impide arrancar el servicio con un mensaje claro |
| `EnsamblePos:AutoAplicacion:Habilitada` | Apagarla en pruebas o mantenimiento | true |
