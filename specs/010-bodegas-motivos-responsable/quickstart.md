# Quickstart: validar la 010

## Requisitos

- Servicio detenido antes de compilar o correr pruebas (el `.exe` en uso bloquea el build).
- `appsettings.json` presente (copia de `appsettings.example.json` en un clon nuevo).
- Pruebas automáticas: solo contenedor (Testcontainers). MIXJulio es del usuario para pruebas manuales; no se escribe desde la automatización.

## Verificación previa (R1, solo lectura)

Consultar las columnas de `Inv_TipoMov` en MIXJulio y los registros 1116, 16, 1129, 46 y 43: confirmar la columna del factor y
que los cinco existen y están de alta. La conexión se pasa por la sesión, nunca a un archivo.

## Pruebas

```powershell
dotnet test tests/Domain.Tests
dotnet test tests/Features.Tests --filter "Category!=Manual"
```

## Escenarios

1. **Configuración**: con `Origen:TiposEntidad = [5,3,6,7]` las bodegas de esos tipos aparecen; cambiarlo en la configuración
   cambia el catálogo sin recompilar.
2. **Destinos**: con `Destinos:TiposEntidad = []` y `Destinos:Entidades = [179,188,14140,169]`, `GET /catalogos/destinos` devuelve
   solo esas cuatro; encabezar con otra entidad devuelve 422.
3. **Formulación**: una opción sin formulación autorizada no aparece en `.../opciones`.
4. **Motivos**: `GET /catalogos/motivos` devuelve los de `Motivos:Ids` existentes.
5. **Responsable**: `POST /catalogos/responsables` con `{ "dpi": "..." }` devuelve el nombre; con un DPI inexistente, 404. Con un usuario sin ninguna bodega de origen permitida, 403. Con dos entidades tipo 10 de alta con el mismo código, devuelve la de mayor `idEntidad`.
6. **Aplicar**: con motivo y DPI válidos se escriben egreso, ingreso, ensamble, recepción, entrega y, al final, el movimiento del
   motivo en el destino; con DPI inválido no queda nada escrito.
7. **Cifras**: 1052 → 90.27024 y 14 líneas / 90.27025; 1053 con R3 → 87.20401 / 87.20402.

Contratos: [contracts/api.md](contracts/api.md). Datos: [data-model.md](data-model.md).
