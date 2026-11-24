# Quickstart: 009

Detén el servicio local antes de correr las pruebas (bloquea el `.exe`).

```powershell
dotnet test tests/Domain.Tests
dotnet test tests/Features.Tests --filter "Category!=Manual"
```

Esperado: todo en verde con las mismas cifras (90.27024; 14 líneas / 90.27025; 87.20401 / 87.20402). Dos pruebas de la
002 y la 006 dependen de la hora UTC y pueden fallar entre las 00:00 y las 06:00 UTC; no son de esta feature.

Resultados reales (2026-10-29, ~17:00–17:30 UTC): Domain.Tests 220 superadas, 0 fallos. Features.Tests
(`Category!=Manual`) 297 superadas, 0 fallos (línea base 292 + 5 pruebas nuevas: `OrigenPorDefectoTests` 2,
`CorsTests` 3; la aserción de comandos SQL se agregó a una prueba existente). Cifras sin cambios: 1052 → 90.27024 y
14 líneas / 90.27025; 1053 con R3 → 87.20401 / 87.20402; la vista previa del 1053 con R3 usa 21 comandos SQL (cota ≤ 23).
Las dos pruebas dependientes de la hora UTC pasaron (fuera de la ventana 00:00–06:00 UTC).

Manual (usuario): bodegas por código en los combos; buscar un plato escribiendo parte del nombre; en la vista previa ver
costo y estado por renglón; en el listado ver el resumen y filtrar por usuario.

Contratos: ver las features 002–005 y 008.
