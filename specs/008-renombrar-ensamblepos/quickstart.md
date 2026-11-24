# Quickstart: Renombrado EnsamblePOS / sin «Legado» / comentarios

Detén el servicio local antes de compilar o correr pruebas.

## Línea base y cierre

```powershell
dotnet test tests/Domain.Tests
dotnet test tests/Features.Tests --filter "Category!=Manual"
```

Resultados obtenidos en el cierre:
- `Domain.Tests`: 208 pasadas de 208 (0 fallidas).
- `Features.Tests`: 231 pasadas de 231 (0 fallidas).
- Total de pruebas automáticas: 439 pasadas (100% verde).
- Cifras financieras y conteos exactos validados:
  - Insumos egreso EnsamblePos1052: 14 líneas, monto 90.27025.
  - Costo formulado ingreso EnsamblePos1052: 90.27024.
  - Vista previa acumulado EnsamblePos1053: monto total 87.20401.
  - Vista previa suma por ítem EnsamblePos1053: 87.20402.

## Migración de verificación

```powershell
dotnet ef migrations add EnsambleCaf_RenombradoEnsamblePos
```

Resultado:
- Generada `20261028204810_EnsambleCaf_RenombradoEnsamblePos.cs` con métodos `Up()` y `Down()` completamente vacíos.
- El snapshot quedó sincronizado con los nuevos nombres de entidad de EF Core sin alterar esquema ni tablas existentes.

## Búsquedas de cierre (excluyen bin/, obj/, y Infrastructure/Persistence/Migraciones/)

- «Legado» en nombres de archivo, carpeta o identificador: **0 resultados** (SC-001).
- `"/documentos"` en rutas y `[Dd]ocumento` en identificadores, DTOs y mensajes del servicio: **0 resultados** (SC-002).
- Comentarios con FR-, SC-, T0nn, R#, «feature 00», «constitución», «principio», «§», «Gemini» y «Legado»: **0 resultados** (SC-004). Total comentarios reducidos de 989 a 963 líneas.

## Manual (usuario)

Con el front actualizado, recorre el flujo completo: crear, editar, vista previa, aplicar, eliminar, listado,
detalle y materias primas. Todo responde igual por `/api/ensambles/pos`.

Contrato: [contracts/api.md](./contracts/api.md). Mapa de nombres: [data-model.md](./data-model.md).
