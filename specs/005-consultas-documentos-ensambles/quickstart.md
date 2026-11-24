# Quickstart: validar las consultas

## Prerrequisitos

- .NET SDK 10 y Docker en ejecución.
- Migración `EnsambleCaf_IdUsuarioMix4` con un único `AddColumn` (`IdUsuarioMix4 int NULL`); nada sobre
  tablas de Mix3.

## 1 · Tests automáticos

```powershell
dotnet test --filter "Category!=Manual"
```

| Suite | Comprueba |
|---|---|
| `Features.Tests/EnsambleCafeteria/Consultas/ListarDocumentosTests` | 26/10/2026 en Esperanza: 1052 con nombre de usuario, Consumo Personal, GTH, 3 renglones, 90.27024, Aplicado y sus cuatro movimientos; borrador sin costo; filtros por columna; página y total; varias bodegas y «todas»; filtros de destino y motivo traducidos a SQL. |
| `…/ObtenerDetalleTests` | 3 renglones con opciones y nombres. |
| `…/ObtenerMateriasPrimasDescargadasTests` | 14 líneas, total 90.27025; borrador sin descarga. |
| `…/ValidacionConsultasTests` | 400 por fechas faltantes o invertidas, tamaño o página fuera de rango, mínimos mayores que máximos. |
| `…/SeguridadConsultasTests` | 401; 403 bodega no asignada; 404 documento ajeno; cero escrituras. |
| `Features.Tests/EnsambleCafeteria/CrearEnsambleCafIdMix4Tests` | Claim 3096 → `IdUsuarioMix4 = 3096`; sin claim → `NULL`; no numérico → 403. |
| `Features.Tests/Perfiles/PerfilesConsultasTests` | `AssertConfigurationIsValid` de los tres perfiles. |

## Cambios en código de la 002 (aviso para Gemini)

Aprobados: `IUsuarioActual`/`UsuarioActual` (`IdUsuarioMix4`), `EnsambleCafeteria` (`IdUsuarioMix4`,
`Crear` con un parámetro más), `EnsambleCafeteriaConfiguration` (columna), `CrearEnsambleCafHandler`.

## Manual (opcional)

Una página del listado de un mes de una bodega con datos de prueba (nunca `MIXJulio`): < 2 s (SC-004).

```powershell
dotnet test tests/Features.Tests --filter "Category=Manual&FullyQualifiedName~ListarDocumentosRendimiento" --logger "console;verbosity=detailed"
```

Siembra 3 000 documentos de septiembre de 2026 en Cafeteria Esperanza dentro del contenedor y mide la página 1,
una página filtrada y la última.
