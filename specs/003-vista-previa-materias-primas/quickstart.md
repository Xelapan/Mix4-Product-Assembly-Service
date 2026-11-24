# Quickstart: validar la vista previa

## Prerrequisitos

- .NET SDK 10 y Docker en ejecución (fixture existente de la 002).

## 1 · Tests automáticos

```powershell
dotnet test --filter "Category!=Manual"
```

| Suite | Comprueba |
|---|---|
| `Domain.Tests/EnsambleCafeteria/ReglasRenglonTests`, `ItemsDeTests` | Reglas extraídas con el mismo comportamiento; los tests del agregado de la 002 siguen verdes. |
| `Domain.Tests/Ensamble/ConstructorVistaPreviaTests` | 1053 con R1 y R2 como documento y R3 en captura: 56.39063 / +30.81338 / 87.20401, 23 líneas, Pan Q0.50 3/5/8, sandía y sandía (Gasto) separadas con existencia solo en la normal, faltan 3.62525 de frijol colorado, por ítem 87.20402, Cafe Termo 5.00000 a 1.68123, 2 ítems «solo ingreso», 5 ítems «este renglón». |
| `Domain.Tests/Ensamble/ServicioVistaPreviaTests` | Una sola lectura por (artículo, cantidad); catálogo y existencias una vez; documento vacío → resultado vacío. |
| `Features.Tests/EnsambleCafeteria/VistaPreviaTests` | Mismas cifras por HTTP; edición de R3 excluye su versión guardada; cero escrituras (suma de verificación de `Pro_EnsambleCaf*`); 401; 404 documento de otra bodega; 422 aplicado; 400 forma; 422 regla del renglón. |

## 2 · Reglas de arquitectura

- `VistaPreviaHandler` no llama `SaveChanges`, no usa `IMapper` ni instancia `EnsambleCafeteria`.
- Todos los tests de la 001 y la 002 siguen en verde.

## Cambios en código de la 002 (aviso para quien mantiene la 002)

La 003 cambió estos archivos de la 002 con aprobación del usuario, sin alterar comportamiento; los tests
de la 002 siguen en verde:

- `Domain/Ensamble/Documento/Renglon.cs`: nuevo `public static ItemsDe(idPlatillo, cantidad, opciones)`.
- `Domain/Ensamble/Documento/ReglasRenglon.cs` (nuevo): `public static Validar(...)`, movido desde el
  `ValidarOpciones` privado de `EnsambleCafeteria` con los mismos mensajes.
- `Domain/Ensamble/Documento/EnsambleCafeteria.cs`: `ItemsAEnsamblar()` y la validación de renglones usan
  las dos funciones anteriores; se eliminó el método privado.
- `Common/Security/IAutorizacionCafeteria.cs` y `AutorizacionCafeteria.cs`: nuevo
  `ValidarDocumentoAsync(idDocumento)` → `(IdBodega, Estado)` por proyección, 404 para documentos ajenos
  o inexistentes. Los métodos existentes no cambiaron.

Usar `Renglon.ItemsDe` y `ReglasRenglon.Validar` en cualquier código nuevo que convierta o valide
renglones, en lugar de reimplementarlos.

## 3 · Manual (opcional)

Con un JWT vigente contra una base de pruebas: `POST /api/ensambles/documentos/{id}/vista-previa` sobre
un borrador con renglones; medir que responde en menos de 1 s (SC-005).
