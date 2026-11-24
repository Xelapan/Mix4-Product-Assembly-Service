# Quickstart: Unidad de medida

## Requisito previo

Constitución 3.6.0 aprobada: `Gen_Multiplos` y `Gen_UnidadMedida` agregadas a IX como solo lectura.

## Pruebas automáticas (contenedor)

Detén el servicio local antes de correrlas.

```powershell
dotnet test tests/Domain.Tests
dotnet test tests/Features.Tests --filter "Category!=Manual"
```

Esperado:
- Vista previa del 1053 con R3:
  - cada fila del acumulado trae `unidad` igual a la columna «UM» del documento (L372–L393), por ejemplo aceite girasol
    «galón», crema trebolac «litro», pr cordon blue «unidad» y chorizo alemana «libra»;
  - los insumos por ítem también la traen;
  - el total es 87.20401 y la suma por ítem 87.20402.
- Materias primas descargadas del 1052: 14 líneas con `unidad` y total 90.27025.
- Un artículo sin unidad por defecto da `unidad = ""` sin error.
- Todas las pruebas anteriores siguen en verde con las mismas cifras.

## Resultados reales de ejecución (2026-10-28)

- `Domain.Tests`: 208 superadas, 0 con error (total: 208).
- `Features.Tests` (`Category!=Manual`): 231 superadas (+4 pruebas nuevas respecto a la línea base de 227), 0 con error. Total acumulado del servicio: 439 pruebas en verde.
- Materia prima elegida sin fila tipo 1 (unidad vacía): `80414` (cilantro), verificado con `unidad = ""` sin alterar totales.
- Cifras verificadas al 100%: 87.20401 (total acumulado 1053), 87.20402 (suma por ítem 1053) y 90.27025 (materias primas descargadas 1052).

## Prueba manual (usuario, en su base de pruebas)

1. Abre la vista previa de un borrador: la columna UM muestra libra, galón, unidad…
2. Abre las materias primas de un documento aplicado: cada línea muestra su unidad.

Contrato: [contracts/api.md](./contracts/api.md).
