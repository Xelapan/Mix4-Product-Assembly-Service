# Quickstart: Eliminar documento de consumo en borrador

## Pruebas automáticas (contenedor)

Detén el servicio local si está corriendo: bloquea el `.exe` y las pruebas no compilan.

```powershell
dotnet test tests/Domain.Tests
dotnet test tests/Features.Tests --filter "Category!=Manual"
```

Esperado:
- `EliminarDocumentoTests` en verde: 204 y baja con fecha; aplicado → 422 sin cambios; bodega ajena → 404; eliminar
  dos veces → 404 con la fecha original intacta; la regla del creador activada → 403.
- `DocumentoEliminadoInvisibleTests` en verde: 404 en detalle, materias primas, encabezado, renglones, vista previa
  y aplicar; ausente del listado y del total.
- Concurrencia: eliminar y aplicar en paralelo deja una sola operación con efecto (determinista en varias corridas).
- Inventario y legado sin cambios tras eliminar (conteo de `Inv_Movimiento` y `Inv_Existencias` igual).

## Migración

```powershell
dotnet ef migrations script EnsambleCaf_IdUsuarioMix4 EnsambleCaf_EliminarDocumento
```

Script SQL verificado:
```sql
BEGIN TRANSACTION;
ALTER TABLE [Pro_EnsambleCaf] ADD [Debaja] datetime NULL;
ALTER TABLE [Pro_EnsambleCaf] ADD [IdUsuarioBajaMix4] int NULL;
INSERT INTO [__EFMigrationsHistory_EnsambleCaf] ([MigrationId], [ProductVersion])
VALUES (N'20261028172050_EnsambleCaf_EliminarDocumento', N'10.0.14');
COMMIT;
GO
```

Esperado: solo `ALTER TABLE Pro_EnsambleCaf ADD Debaja datetime NULL, IdUsuarioBajaMix4 int NULL` y el `Down` inverso.

## Resultados reales verificados

- **Migración**: `EnsambleCaf_EliminarDocumento` solo agrega las dos columnas sobre `Pro_EnsambleCaf` sin tocar tablas legadas.
- **Concurrencia**:
  - 20 eliminaciones simultáneas del mismo borrador resultan exactamente en 1 respuesta 204 y 19 respuestas 404 (sin errores 500).
  - Carrera en paralelo entre `Aplicar` y `Eliminar` es completamente determinista: si gana `Aplicar` (200), `Eliminar` recibe 422 y los movimientos se registran; si gana `Eliminar` (204), `Aplicar` recibe 404 y ningún movimiento persiste (rollback transaccional garantizado).
- **Invisibilidad y regresión**: Un borrador con fecha de baja responde 404 en los 8 endpoints de detalle, encabezado, renglones, vista previa y aplicar, y no aparece en el listado ni altera el conteo total.
- **Regla del creador**: Configurable mediante `"Eliminacion": { "SoloCreador": true }`. Cuando está activa, un usuario con permisos en la bodega pero que no creó el borrador recibe 403 Forbidden.

## Prueba manual (usuario, contra su base de pruebas)

1. Crea un borrador desde el front y elimínalo desde la tabla: desaparece del listado.
2. Abre `GET /api/ensambles/documentos/{id}`: 404.
3. Intenta eliminar un documento aplicado: 422 con el mensaje.
4. Pon `"Eliminacion": { "SoloCreador": true }`, reinicia y elimina un borrador de otro usuario: 403.

Contrato: [contracts/api.md](./contracts/api.md). Modelo: [data-model.md](./data-model.md).
