# Research: Consultas de documentos de consumo

## R1 · Id de usuario de Mix4

- **Decision**: claim `ClaimTypes.NameIdentifier` del token de Mix4 Core (numérico, p. ej. 3096).
  `IUsuarioActual.IdUsuarioMix4` → `int?`: ausente → `null`; no entero → `AccesoDenegadoException` (403).
  Columna `Pro_EnsambleCaf.IdUsuarioMix4 int NULL`. No se guardan nombre ni correo del token.
- **Alternatives**: claim obligatorio (rompe los tokens de prueba de la 002).

## R2 · Lectura

- **Decision**: LINQ con `AsNoTracking`. Materias primas (solo legado): `ProjectTo` directo. Listado y
  detalle: ver R2b.
- **Alternatives**: SQL en string (descartado por IX y por el usuario).

## R2b · Objetos de valor del documento

- **Problema**: `Destino`, `Motivo` y `Observacion` usan convertidores; EF no traduce sus partes ni permite
  unirlos con `Gen_Entidad`/`Inv_TipoMov`; sí traduce la igualdad con una constante y la proyección
  completa.
- **Decision**: proyectar a una fila con los objetos completos y los campos simples (más costo del ingreso
  por `IdIngreso` y conteo de renglones); filtrar destino y motivo por igualdad del objeto
  (`d.Destino == new BodegaDestino(id)`, `d.Motivo == Motivo.De(id)`); paginar; luego **una** consulta por
  página a `Entidades`, `TiposMovimiento` y `aspnet_Users` con los ids de la página; armar el DTO con
  `IMapper.Map` en memoria. Un test confirma que los filtros por destino y motivo se traducen a SQL.
- **Alternatives**: segundo tipo de entidad sobre `Pro_EnsambleCaf`; cambiar los convertidores de la 002.

## R3 · Nombre de usuario de Mix3

- **Decision**: `aspnet_Users` (indicada por el usuario): `UserId uniqueidentifier` = id de Mix3 guardado
  en el documento (`varchar(36)`), `UserName` = nombre. Modelo `UsuarioLegado` de solo lectura,
  `ExcludeFromMigrations`. Como los tipos no coinciden para un join, se busca por página con los ids
  convertidos a `Guid`. Si no está, se muestra el id.
- **Verificación**: confirmar las columnas `UserId` y `UserName` contra `MIXJulio` en solo lectura durante
  la implementación; si difieren, detenerse y preguntar.

## R4 · Listado

- Filtros: `bodegas[]`, `fechaInicio`, `fechaFin` (inclusive: `Fecha >= inicio && Fecha < fin + 1`),
  `estado`, `idDocumento`, `idUsuarioMix3`, `idUsuarioMix4`, `idMotivo`, `idDestino`, `renglonesMin/Max`,
  `costoMin/Max`, `idMovimiento` (cualquiera de los cuatro).
- Orden `Fecha` desc, `IdDocumento` desc; `Skip/Take`; `CountAsync`.
- Costo: `TotalCosto` del ingreso; borrador → `null`.

## R5 · Detalle y materias primas

- Detalle: fila con encabezado, `Renglones` y `Opciones`; nombres de platillo y opción desde `Gen_Articulo`;
  observación final = nombre del motivo + « - » + texto.
- Materias primas: líneas del `IdEgreso` con nombre de `Gen_Articulo`; monto `Monto.De`; total con suma.
  Borrador → `descargado = false`.

## R6 · Seguridad

- `bodegas` vacío → todas las asignadas; alguna no asignada → 403. Documento ajeno → 404 con
  `ValidarDocumentoAsync`.

## R7 · Pruebas

- Colección `"Consultas"` con contenedor propio; siembra una vez: 1052 aplicado con reloj fijo
  26/10/2026 12:40; «1048» aplicado y «1057» borrador por SQL; filas de `aspnet_Users` para los usuarios.
  La prueba del id de Mix4 usa otra colección y contenedor.
