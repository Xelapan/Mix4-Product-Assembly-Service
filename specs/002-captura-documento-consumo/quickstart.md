# Quickstart: validar la captura del documento de consumo

## Prerrequisitos

- .NET SDK 10 y Docker en ejecución (Testcontainers).
- Para pruebas manuales contra Mix3: `ConnectionStrings:Mix`, `Jwt:Key` y `MediatR:LicenseKey` en
  user-secrets, y un JWT vigente de Mix4 Core. Nunca en archivos versionados.

## 1 · Tests automáticos

```powershell
dotnet test --filter "Category!=Manual"
```

| Suite | Comprueba |
|---|---|
| `Domain.Tests/EnsambleCafeteria` | Agrupación 3.00000 + 1.00000 = 4.00000; dos opciones en un tipo → rechazo; opción no configurada → rechazo; Cordon Bleu con 4 de 6 tipos; renglón sin opciones válido; editar → fusión; aplicado → rechazo; destino = origen → rechazo; 1052 → 10 ítems (Pollo 6, Chuleta 2, Porción ensalada mixta 6, Arroz 2, Limonada 6, Pan con ajo 6, Jugo Papaya 2, Pan sin mantequilla 2, Ensalada mixta 2, Pan con mantequilla 2); observación final. |
| `Features.Tests/EnsambleCafeteria` | Un test por comando: éxito, 401 sin token, 400 forma, 422 regla; `CrearEnsambleCaf` en bodega no permitida → 403; los otros 4 sobre un documento de otra bodega → 404. Más un test de que un request inválido devuelve 400 sin llegar al handler (`ValidationBehavior`). |
| `Features.Tests/Catalogos` | Un test por consulta con el esquema mínimo y el texto real de los SPs. |
| `Features.Tests/Perfiles` y `Validadores` | `AssertConfigurationIsValid` por perfil; `TestValidate` por validador. |

## 2 · Reglas de arquitectura

- Ningún comando usa AutoMapper; ninguna consulta instancia `EnsambleCafeteria`.
- `FromSql` solo para `Gen_BusquedaBodegas`, `Pos_BusquedaOpcion` y `Pro_ObtenerFormulacion` (001).
- Pipeline registrado en orden Logging → Validation → Transaction.
- `dotnet ef migrations list` muestra `EnsambleCaf_Baseline` y `EnsambleCaf_CrearTablasDocumento`; el
  script de la segunda solo crea las 3 tablas `Pro_EnsambleCaf*`.

## 3 · Prueba manual contra Mix3 (opcional, base de pruebas)

1. `dotnet ef database update` contra una copia de pruebas (nunca producción sin aprobación).
2. Con un JWT vigente: `GET /api/ensambles/catalogos/bodegas` → solo cafeterías del usuario.
3. `POST /api/ensambles/documentos` en 59, agregar los 3 renglones del 1052, `PUT /api/ensambles/documentos/{id}/encabezado` con motivo 43, texto
   «Almuerzo personal turno mañana» y destino 70373 → 3 renglones y destino guardado.
4. Agregar de nuevo Pollo × 1.00000 con las mismas opciones → el renglón 1 queda en 5.00000.
