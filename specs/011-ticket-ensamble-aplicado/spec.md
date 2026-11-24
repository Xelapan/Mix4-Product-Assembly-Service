# Feature Specification: Ticket de un EnsamblePOS aplicado

**Feature Branch**: `011-ticket-ensamble-aplicado` | **Date**: 2026-11-10 | **Status**: Implementado (cierre 2026-11-11)

## Resumen

El front imprime en una TM-U220 (papel de 76 mm, 40 columnas). El servicio devuelve el ticket ya armado como líneas de
texto para que el front solo las envíe a la impresora. Además, el detalle trae el costo por renglón y el listado trae la
fecha de aplicación y permite filtrar por ella.

## User Scenarios & Testing

### User Story 1 - Imprimir el ticket desde el detalle o la lista (Priority: P1)

Quien consulta un ensamble aplicado pide su ticket y el front lo imprime; la impresión no es automática.

**Independent Test**: pedir el ticket de un ensamble aplicado, de uno en borrador y de uno inexistente.

**Acceptance Scenarios**:

1. **Given** un ensamble aplicado de una bodega del usuario, **When** se pide el ticket, **Then** responde 200 con `{ ancho, lineas }` y ninguna línea supera `ancho`.
2. **Given** un borrador, **When** se pide el ticket, **Then** 422; si no existe o la bodega no es del usuario, 404; sin sesión 401 y sin acceso 403.
3. **Given** `Ticket:Ancho` configurado en 48, **When** se pide el ticket, **Then** las líneas se arman a 48 columnas.

### User Story 2 - Costo por renglón (Priority: P2)

Cada renglón del detalle muestra cuánto costó (platillo y opciones), y el ticket lo imprime en la columna COSTO.

**Acceptance Scenarios**:

1. **Given** un ensamble aplicado, **When** se consulta el detalle, **Then** cada renglón trae `costo` y la suma coincide con el `costo` del encabezado dentro del redondeo.
2. **Given** un borrador o un renglón al que le falta la línea de algún artículo en el ingreso, **Then** `costo` es `null`, nunca 0.
3. **Given** un artículo con más de una línea en el ingreso (caso borde), **Then** el `costo` es siempre el mismo: se toma la línea de menor costo, con orden explícito, sin depender del orden físico de la tabla.

### User Story 3 - Fecha de aplicación en el listado y filtro por ella (Priority: P2)

El listado muestra cuándo se aplicó cada ensamble y permite acotar el rango de fechas por aplicación en lugar de creación.

**Acceptance Scenarios**:

1. **Given** el listado, **Then** cada elemento trae `fechaAplicado` (`null` en borradores).
2. **Given** `tipoFecha=aplicacion`, **When** se lista, **Then** el rango filtra y ordena por `fechaAplicado`, no aparecen borradores y el `resumen` respeta el filtro.
3. **Given** `tipoFecha` omitido o `creacion`, **Then** el comportamiento es el anterior; un valor inválido o vacío responde 400.

## Requisitos

- **FR-001**: `GET /api/ensambles/pos/{id}/ticket` devuelve `{ "ancho": n, "lineas": [...] }` de un ensamble aplicado.
- **FR-002**: Diseño del ticket: encabezado centrado con las líneas de `Ticket:Encabezado` (defecto `["MIX 4"]`, líneas en blanco ignoradas) y el título «ENSAMBLE POS  No. {id}»; datos (Fecha, Origen, Destino, Motivo, Usuario) con los «:» alineados; tabla CANT / DESCRIPCION / COSTO; guarniciones con sangría bajo su renglón; `TOTAL COSTO`; responsable (solo el nombre, nunca el DPI); observación; movimientos; fecha de aplicado.
- **FR-003**: Los campos sin dato (destino, motivo, responsable, observación, movimientos, total, aplicado) se omiten; un renglón sin costo omite el valor.
- **FR-004**: Ninguna línea supera el ancho: se parte por palabras y, si una palabra no cabe, se corta.
- **FR-005**: El ancho sale de `Ticket:Ancho` (defecto 40, mínimo 16; ausente, ilegible o menor que 16 usa 40) y el encabezado de `Ticket:Encabezado`, ambos leídos de `IConfiguration` en cada solicitud y opcionales.
- **FR-006**: 404 si no existe o la bodega no es del usuario; 422 si no está aplicado; 401/403 como el detalle.
- **FR-007**: Reutiliza la lectura del detalle (`ObtenerDetalleQuery` vía `IMediator`); no duplica consultas.
- **FR-008**: Cada renglón del detalle trae `costo` = Σ (cantidad del renglón × costo unitario del artículo) sobre el platillo y cada opción, con el costo de la línea del ingreso; `null` si no está aplicado o falta una línea. El detalle ya trae `fechaAplicado` y `costo` del encabezado.
- **FR-009**: El listado `GET /api/ensambles/pos` agrega `fechaAplicado` (`null` en borradores).
- **FR-010**: El listado acepta `tipoFecha` (`creacion` por defecto o `aplicacion`, sin distinguir mayúsculas). Con `aplicacion`, el rango, el orden y el `resumen` usan `FechaAplicado` y se excluyen los borradores. Inválido o vacío (`tipoFecha=` sin valor): 400; el front no debe enviar el parámetro sin valor, solo omitirlo. FR-009 y FR-010 amplían el contrato del listado de la 005.

## Success Criteria

- **SC-001**: Ningún ticket tiene líneas más largas que `ancho`, con cualquier ancho desde 16.
- **SC-002**: El ticket de 1052 a 40 columnas coincide línea por línea con el ejemplo de `contracts/api.md` (prueba `Formato_completo_a_40_columnas`).
- **SC-003**: El ticket nunca contiene el DPI del responsable.
- **SC-004**: La suma de los `costo` de los renglones coincide con el `costo` del encabezado (cifras 90.27024 / 87.20401 intactas).
- **SC-005**: Con `tipoFecha=aplicacion` el listado no devuelve borradores y su `resumen` cuenta solo lo filtrado.

## Assumptions

- El logo es una imagen: el servicio no lo devuelve; lo pone el front.
- La impresión no es automática y no se usa formato ESC/POS; el front envía las líneas tal cual.
- Fuera de alcance: reimpresión con marca y transformación de acentos.
- El estado por renglón no existe; el front no lo muestra.
- Sin tablas, SPs ni dependencias nuevas.
