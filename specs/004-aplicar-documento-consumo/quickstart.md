# Quickstart: validar la aplicación del documento

## Prerrequisitos

- .NET SDK 10 y Docker en ejecución.
- Migraciones `EnsambleCaf_AplicarDocumento` y `EnsambleCaf_EstadoConcurrencia` generadas y **sin operaciones**
  en `Up`/`Down` (solo cambia el snapshot; si aparece un `CreateTable` de una tabla legada, falta
  `ExcludeFromMigrations`).
- Las pruebas de integración usan solo Testcontainers: `Esquema/mix3-minimo.sql` más `Esquema/legado-004.sql`
  (que reemplaza la `Inv_Existencias` simplificada por la definición completa con su trigger). Nunca `MIXJulio`.

## 1 · Tests automáticos

```powershell
dotnet test --filter "Category!=Manual"
```

| Suite | Comprueba |
|---|---|
| `Domain.Tests/Ensamble/PlanAplicacionTests` | 1052: egreso 14 / 90.27025 / 20.53600; ingreso, recepción y entrega 10 / 90.27024 / 418.00000; bodegas y entidades de cada tipo; observación «Documento 1052 · Consumo Personal - Almuerzo personal turno mañana» y «Documento 1052» sin observación; sandía normal + gasto en una línea 0.03314 / 0.62792. |
| `Domain.Tests/Ensamble/MovimientoTests` | costo 0.00000 aceptado; cantidad ≤ 0 rechazada; artículo repetido rechazado; totales a 5 decimales; sin texto «Ensamble Ingreso: Movimiento No.». |
| `Domain.Tests/EnsambleCafeteria/AplicarTests` | rechaza aplicado, sin renglones, sin destino, faltantes (con la lista) y cálculo no aplicable; al aplicar guarda estado, fecha y los cinco números. |
| `Domain.Tests/Arquitectura/ReglasAplicarTests` | Revisión por búsqueda en el código: sin tablas de pedidos, la única SQL en string de la 004 es `ExistenciasConBloqueo`, sin Dapper ni `SqlConnection` en producción y sin `Math.Round` fuera de `Redondeo`. |
| `Features.Tests/EnsambleCafeteria/AplicarDocumentoTests` | 1052 → GTH: cuatro movimientos con cifras, `IdUsuario` de la sesión, fecha de aplicación, un `Pro_Ensamble`, documento aplicado; existencias de Esperanza = columna «Después» y 10 ítems en 0.00000; GTH +6/+2; bitácora vacía. Sin destino → 422 sin escrituras. Parque Central → 422 con faltante Pan Q0.50 24.00000 sin escrituras. Segunda aplicación → 422. 100 aplicaciones concurrentes → 1 éxito, un solo juego de movimientos. Dos documentos que comparten Pan Q0.50 → uno aplica y el otro 422. Ítem con existencia previa negativa → fila en la bitácora. 401; 404 bodega ajena; 403 si `UserMix3Id` no es un Guid; destino de baja, de tipo no permitido o igual a la cafetería → 422 sin escrituras; destino tienda (tipo 4) con el mismo flujo. |

## 2 · Reglas de arquitectura

- Ninguna tabla de pedidos en el código ni en el esquema de pruebas.
- La única SQL en string nueva es la lectura `WITH (UPDLOCK, HOLDLOCK)` de `ExistenciasConBloqueo`.
- `CalculadoraEnsamble` y `ServicioCalculoEnsamble` sin cambios; todos los tests de 001, 002 y 003 en verde.

## Cambios en código de la 002 (aviso para Gemini)

Aprobados por el usuario: `EnsambleCafeteria` (`VerificarAplicable`, `VerificarCalculo`, `Aplicar`;
se elimina `MarcarAplicado`), `EnsambleCafeteriaConfiguration` (`Estado` token de concurrencia),
`GlobalExceptionHandler` (422 con `faltantes`), `Domain/Model/Movimiento` y `DetalleMovimiento` (reglas
de «Aclaraciones para escribir los movimientos»).

## 3 · Manual (opcional)

Contra el contenedor de pruebas (nunca `MIXJulio`): aplicar un documento de 20 renglones y medir < 3 s (SC-005).
Son los 3 renglones del 1052 más 17 platillos sintéticos sin fórmula (los dobles de fórmulas son fijos por artículo).

```powershell
dotnet test --filter "Category=Manual&FullyQualifiedName~AplicarDocumentoRendimientoTests"
```
