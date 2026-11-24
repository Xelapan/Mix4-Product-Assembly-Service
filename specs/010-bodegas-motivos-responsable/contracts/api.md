# Contrato: 010 Bodegas, destinos, motivos y responsable

> **Reemplazado por la 012**: el DPI y la entidad de tipo 10 dejaron de usarse. Hoy el responsable se identifica por `codigoEmpleado` (entidad de tipo 8 de alta), la consulta devuelve solo `{ idEntidad, nombre }`, Aplicar recibe `codigoEmpleado` opcional y el responsable puede guardarse antes en el borrador. Ver `specs/012-codigo-empleado-responsable/contracts/api.md`. Lo de abajo es el contrato histórico de la 010.

Base `/api/ensambles`. Todas requieren JWT de Mix4 Core. Errores con ProblemDetails: 400 forma inválida, 401 sin sesión,
403 bodega no asignada, 404 no encontrado, 422 regla de negocio (incluye `faltantes[]`, ya existente).

## `POST /catalogos/responsables` (nuevo)

Busca al colaborador por DPI, enviado en el cuerpo `{ "dpi": "..." }` para que no quede en la ruta ni en los registros de peticiones, para mostrar quién es antes de aplicar. Solo para usuarios con al menos una bodega de origen permitida (los que aplican ensambles); otro usuario recibe 403. Si varias entidades tipo 10 de alta comparten el DPI, se usa la de mayor `idEntidad`. El DPI se recorta; vacío, ausente o de más
de 50 caracteres, o sin cuerpo = 400.

```json
{ "idEntidad": 98122, "dpi": "2987654321012", "nombre": "…" }
```

- 404 si no hay una entidad de tipo 10, de alta, cuyo `Codigo` sea el DPI.

## `POST /pos/{id}/aplicar` (cambia: ahora lleva cuerpo)

```json
{ "dpiResponsable": "2987654321012" }
```

- 400: DPI ausente, vacío o de más de 50 caracteres.
- 422: el DPI no corresponde a una entidad tipo 10 de alta; el ensamble no tiene motivo o destino; destino no permitido.
  Nada se escribe.

Respuesta: la actual más `movimientoMotivo` y `responsable`:

```json
{ "idEnsamblePos": 1052, "estado": "Aplicado", "idEnsamble": 301,
  "egreso": { "idMovInventario": 20000201, "tipo": 23, "lineas": 14, "totalCosto": 90.27025, "totalPrecio": 0 },
  "ingreso": { "…": "…" }, "recepcion": { "…": "…" }, "entrega": { "…": "…" },
  "movimientoMotivo": { "idMovInventario": 20000205, "tipo": 43, "lineas": 1, "totalCosto": 90.27024, "totalPrecio": 0 },
  "responsable": { "idEntidad": 98122, "dpi": "2987654321012", "nombre": "…" } }
```

`movimientoMotivo` se escribe después de la recepción y de la entrega, con bodega y entidad iguales al destino, y lleva las
líneas de la recepción. Los demás campos y las cifras no cambian.

## `GET /pos` y `GET /pos/{id}` (aditivo)

Ambos devuelven, en los ensambles aplicados después de la 010, `idResponsable`, `responsable` (nombre, nunca el DPI) e
`idMovimientoMotivo`; en borradores y en los aplicados antes, `null`.

## Catálogos

- `GET /catalogos/bodegas`: bodegas de los tipos de `Origen:TiposEntidad` (por defecto 5, 3, 6, 7).
- `GET /catalogos/destinos`: entidades de los tipos de `Destinos:TiposEntidad` (por defecto vacío) más las de
  `Destinos:Entidades`, de alta, sin repetir; código en mayúscula como hasta ahora.
- `GET /catalogos/motivos`: los de `Motivos:Ids` que existen y están de alta, en el orden de la lista.
- `GET /catalogos/platos-fuertes/{idPlatillo}/opciones`: se omiten los artículos sin formulación autorizada
  (`Pro_Formulacion.IdEstado = 4`, de alta). `GET /catalogos/platos-fuertes` no cambia (ya exige formulación).

## `PUT /pos/{id}/encabezado`

Un `idMotivo` fuera de `Motivos:Ids`, o un destino fuera de los tipos y entidades permitidos, se rechaza con 422.
