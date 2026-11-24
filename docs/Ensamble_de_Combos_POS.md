Contenido

1. [Requerimientos](#requerimientos)
2. [Regla de movimientos](#regla)
3. [Regla de 5 decimales](#decimales)
4. [Regla de cuadre](#cuadre)
5. [1 · Configuración real](#configuracion)
6. [2 · Captura del EnsamblePOS](#pantalla)
7. [Vista previa de MP](#vista-previa)
8. [3 · Cálculo de materias primas](#calculo)
9. [Secuencia](#secuencia)
10. [4 · Aplicación y movimientos](#aplicar)
11. [5 · Consulta](#consulta)
12. [6 · Seguridad](#seguridad)
13. [Tablas, SQL y código](#tecnico)
14. [Contra las pantallas actuales](#comparacion)

Mix3 · servicio de ensambles · EnsamblePOS de cafetería

# Ensamble de Combos POS

En la bodega de origen (en el ejemplo, una cafetería) se registra un EnsamblePOS con los platillos servidos: plato fuerte, guarniciones, bebida y pan según la configuración de cada platillo. Al aplicarlo, los ítems se ensamblan en **dos movimientos** de Ensamble POS (un egreso de materias primas y un ingreso de ítems), se envían a la bodega que elige el usuario con una **Entrega de Producto** y una **Recepcion de Producto**, y se registra un **movimiento del motivo** en el destino.

REAL artículos, fórmulas, opciones en `Pos_Opcion`, costos, bodegas y existencias de partida (BD `mix`, solo lectura, 26 oct 2026) FICTICIO el EnsamblePOS, la fecha, el usuario y los Id generados PROPUESTA la pantalla, las tablas del EnsamblePOS y el código

## Requerimientos

Los 23 casos (EC) que debe cubrir la pantalla, más 4 agregados (marcados «nuevo»), agrupados por módulo, y dónde se ven en el ejemplo.

| Id | Requerimiento | En el ejemplo |
| --- | --- | --- |
| 01 · Encabezado del EnsamblePOS |  |  |
| 01.01 | Selección de la bodega de origen: las bodegas asignadas al usuario de los tipos de entidad configurados en `Origen:TiposEntidad` (por defecto 5, 3, 6 y 7) | [Paso 2](#pantalla): 111CAF (Cafeteria Esperanza) |
| 01.02 | Registro automático de fecha y usuario, no editables | [Paso 2](#pantalla): campos de solo lectura |
| 01.03 | Asignación automática del tipo de movimiento Ensamble POS | [Regla](#regla): 23 egreso y 22 ingreso, sin elegirlos |
| 01.04 nuevo | Selector de motivo que se concatena a las observaciones del usuario (los de `Motivos:Ids`; por defecto Inv_TipoMov 1116, 16, 1129, 46 y 43) | [Paso 2](#pantalla) y [Paso 4](#aplicar) |
| 01.05 nuevo | Selección **obligatoria** de la bodega destino a la que se envían los ítems: debe ser de un tipo de `Destinos:TiposEntidad` (por defecto ninguno) o una entidad de `Destinos:Entidades` (por defecto 179, 188, 14140 y 169), existir, estar de alta y ser distinta de la bodega de origen | [Paso 2](#pantalla): el usuario la elige; en el ejemplo, GTH |
| 02 · Captura de renglones |  |  |
| 02.01 | Selección de plato fuerte (con búsqueda en el servidor mientras se escribe) y cantidad | [Paso 2](#pantalla): editor de renglón |
| 02.02 | Selección de guarniciones según configuración del platillo | [Paso 1](#configuracion) y [2](#pantalla): tipos «Guarnicion» de `Pos_Opcion` |
| 02.03 | Selección de bebida y pan según configuración del platillo | [Paso 1](#configuracion) y [2](#pantalla): tipos «Bebida» y «Pan» de `Pos_Opcion` |
| 02.04 | Agrupación de renglones con combinación idéntica | [Paso 2](#pantalla): el renglón 4 se suma al 1 |
| 02.05 | Edición y eliminación de renglones antes de aplicar | [Paso 2](#pantalla): acciones del grid |
| 02.06 nuevo | Opciones opcionales: cada tipo de opción puede quedar en «(ninguna)» | [Vista previa](#vista-previa): Cordon Bleu con 4 de 6 tipos |
| 02.07 nuevo | Vista previa de las materias primas acumuladas al agregar cada renglón | [Vista previa](#vista-previa): EnsamblePOS 1053, vista «Acumulado» |
| 02.08 nuevo | Vista previa de las materias primas por ítem | [Vista previa](#vista-previa): vista «Por ítem» |
| 03 · Cálculo de materias primas |  |  |
| 03.01 | Obtención de la formulación del plato fuerte | [Paso 3](#calculo): fórmulas 10435 y 13722 |
| 03.02 | Obtención de la formulación de guarniciones, bebida y pan | [Paso 3](#calculo): fórmulas 13787, 13778, 13812 y 13791 |
| 03.03 | Cálculo de materias primas según la cantidad del renglón | [Paso 3](#calculo): `Pro_ObtenerFormulacion` escalado |
| 03.04 | Omisión de ítems sin formulación configurada | [Paso 3](#calculo): Jugo Papaya, Pan sin/con mantequilla y Ensalada mixta no aportan materias primas al egreso, pero sí entran en el ingreso |
| 03.05 | Consolidación de materias primas repetidas entre renglones | [Paso 3](#calculo): 33 líneas → 14 materias primas |
| 03.06 nuevo | Cantidades, costos y montos siempre con 5 decimales | [Regla de 5 decimales](#decimales) |
| 03.07 nuevo | Cuadre del egreso contra los ítems con fórmula; los ítems sin fórmula quedan fuera del cuadre | [Regla de cuadre](#cuadre) |
| 04 · Aplicación |  |  |
| 04.01 | Validación de existencias en la bodega antes de aplicar | [Paso 3](#calculo): columna Estado |
| 04.02 | Bloqueo de aplicación por existencias insuficientes | [Paso 3](#calculo): variante en Cafeteria Parque Central |
| 04.03 | Generación del movimiento Ensamble POS al aplicar | [Paso 4](#aplicar): movimientos 23 y 22 + `Pro_Ensamble` |
| 04.04 | Bloqueo del EnsamblePOS aplicado en solo lectura | [Paso 4](#aplicar): estado Aplicado |
| 04.05 | Registro de varios EnsamblePOS en el mismo día | [Paso 5](#consulta): tres EnsamblePOS del 26 oct |
| 04.07 nuevo | Movimiento del motivo: quinto movimiento, en el destino, con el tipo del motivo y las mismas líneas de la recepción | [Paso 4](#aplicar) |
| 04.08 nuevo | Responsable por código de empleado: se consulta, se puede guardar en el borrador o indicar al aplicar, y se guarda solo su IdEntidad | [Paso 4](#aplicar) |
| 04.06 nuevo | Envío de los ítems ensamblados: 51 Entrega de Producto en la bodega de origen y 50 Recepcion de Producto en el destino | [Paso 4](#aplicar): movimientos 20000203 y 20000204 |
| 05 · Consulta |  |  |
| 05.01 | Listado de EnsamblePOS con filtros | [Paso 5](#consulta) |
| 05.02 | Consulta del detalle de un EnsamblePOS aplicado | [Paso 5](#consulta) |
| 05.03 | Visualización de las materias primas descargadas | [Paso 5](#consulta) |
| 06 · Seguridad |  |  |
| 06.01 | Restricción de acceso a la pantalla por rol | [Paso 6](#seguridad) |
| 06.02 | Restricción de bodegas visibles según el usuario: origen y destino limitados a los tipos de entidad configurados | [Paso 6](#seguridad): `Gen_BusquedaBodegas` |

## Regla de movimientos

**Un EnsamblePOS: dos movimientos de ensamble y uno de envío.** No se genera un par de movimientos por artículo. Al aplicar, el EnsamblePOS completo produce:

- un solo **egreso 23 «Ensamble POS Egreso»** con todas las materias primas consolidadas;
- un solo **ingreso 22 «Ensamble POS Ingreso»** con todos los ítems, unido al egreso por una fila en `Pro_Ensamble`;
- el envío de esos ítems a la **bodega destino, que el usuario elige y es obligatoria** (en el ejemplo, GTH): **51 «Entrega de Producto»**, que es lo que ve la bodega de origen, y su contraparte **50 «Recepcion de Producto»**, que es lo que ve el destino. Es el mismo par que usa hoy el cierre de órdenes.

- un **quinto movimiento, el del motivo**, que se escribe después de la recepción y la entrega: va en la bodega y entidad del destino, con el tipo del motivo elegido (`Inv_TipoMov`) y las mismas líneas, cantidades y costos de la recepción. Su sentido sale del `Factor` del tipo de movimiento (negativo = salida, positivo = entrada). Con un motivo de salida, la existencia del destino queda igual: recibe con la 50 y consume con el motivo. Los cinco movimientos se escriben en una sola transacción.

Los tipos de movimiento los pone el sistema (01.03); el del quinto es el del motivo. El envío lleva solo los ítems ensamblados, nunca las materias primas.

```mermaid
flowchart LR
    subgraph DOC["EnsamblePOS 1052 · 111CAF"]
      direction TB
      R1["R1 Pollo a la Plancha × 4<br/>ensalada · limonada · pan con ajo"]
      R2["R2 Pollo a la Plancha × 2<br/>ensalada · jugo papaya · pan sin mantequilla"]
      R3["R3 Chuleta Cerdo × 2<br/>arroz · ensalada mixta · limonada · pan con ajo · pan con mantequilla"]
    end
    DOC --> X["10 ítems del EnsamblePOS<br/>6 con fórmula · 4 sin fórmula"]
    X -->|"solo los 6 con fórmula"| E["Egreso 23<br/>14 materias primas · 90.27025"]
    X -->|"los 10"| I["Ingreso 22<br/>10 ítems · 90.27024"]
    E --> P[("Pro_Ensamble")]
    I --> P
    I --> T1["Entrega de Producto 51<br/>111CAF · 10 ítems · 90.27024"]
    T1 --> T2["Recepcion de Producto 50<br/>bodega elegida: GTH · 90.27024"]
```

### Egreso 23

Las materias primas de los ítems **con fórmula**, sumadas por artículo, cada una a `cantidad × costo`. Un ítem sin fórmula no agrega ninguna línea aquí.

### Ingreso 22

**Todos** los ítems del EnsamblePOS (plato fuerte, guarniciones, bebida y pan), sumados por artículo. Con fórmula, a su costo formulado: `Σ(cantidad × costo de sus insumos) ÷ cantidad`. Sin fórmula, a su costo y precio de catálogo, sin consumir materia prima. Por eso el total del ingreso puede ser mayor que el del egreso.

### Entrega 51 / Recepción 50

Las mismas líneas del ingreso 22, con la misma cantidad y el mismo costo. La 51 sale de la bodega de origen y la 50 entra en la bodega elegida.

**El destino es obligatorio.** Un EnsamblePOS puede guardarse en borrador sin destino, pero no se puede aplicar hasta que lo tenga: sin destino, Aplicar se rechaza y no se escribe nada. El destino debe ser de un tipo de entidad de `Destinos:TiposEntidad` o una entidad de `Destinos:Entidades`, existir, estar dado de alta y ser distinto de la bodega de origen; la misma regla rige en el catálogo, el encabezado y Aplicar. El flujo es el mismo para cualquier destino permitido, incluidas las tiendas: siempre 51 y 50, y **nunca se registra nada en `Pro_PedidoMovInventario`** (ni se crean pedidos). La trazabilidad del envío queda en el EnsamblePOS, con los números de recepción y entrega (`IdRecepcion`, `IdEntrega`) y del motivo (`IdMovimientoMotivo`).

**Responsable por código de empleado.** El DPI dejó de usarse: el responsable se identifica por su código de empleado (por ejemplo 7499), que es el `Codigo` de una entidad de tipo 8 (empleado) de alta en `Gen_Entidad`; si hay varias con el mismo código, la de mayor `IdEntidad`. `POST /catalogos/responsables` con `{ "codigoEmpleado": "..." }` en el cuerpo (no en la ruta, para que no quede en los registros de peticiones) devuelve `{ idEntidad, nombre }` o 404. El responsable puede indicarse al crear el borrador (`codigoEmpleado` opcional en `POST /pos`), guardarse o quitarse en cualquier momento mientras sea borrador (`PUT /pos/{id}/responsable`; un código nulo, vacío o en blanco lo quita; 422 si no es de un empleado de alta o el ensamble ya está aplicado) o enviarse al aplicar (`codigoEmpleado` en el cuerpo de Aplicar, que manda sobre el guardado). Sin código enviado se usa el guardado, que se vuelve a validar (422 si ya se dio de baja); sin ninguno, 400 y no se escribe nada. En `Pro_EnsambleCaf` se guarda solo el `IdEntidad` (`IdResponsable`); el código de empleado no se almacena ni aparece en respuestas, listado, detalle, ticket, observaciones de los movimientos, registros ni errores: solo el nombre. La observación de los movimientos queda «Ensamble {n} · {motivo} - Responsable: {nombre} - {texto}».

## Regla de 5 decimales (03.06)

Todas las cantidades, costos, precios, montos y totales se manejan con **5 decimales** y se redondean en cada paso, igual que `ROUND(x, 5)` de SQL (la mitad se aleja del cero). Los Id y los conteos (líneas, renglones) no llevan decimales.

1. La cantidad de cada insumo que devuelve `Pro_ObtenerFormulacion` se redondea a 5 decimales. Por ejemplo, el aceite de la Chuleta: 0.004976 → 0.00498.
2. Monto de cada insumo = `ROUND(cantidad × costo, 5)`.
3. Costo unitario de cada ítem = `ROUND(Σ montos ÷ cantidad, 5)`.
4. Monto de cada línea del ingreso, la entrega y la recepción = `ROUND(cantidad × costo unitario, 5)`.
5. Las materias primas consolidadas del egreso suman las cantidades ya redondeadas, y su monto se redondea otra vez.

## Regla de cuadre entre egreso e ingreso (03.07)

El egreso y el ingreso **no tienen que sumar lo mismo**. Un ítem sin fórmula no tiene línea en el egreso, pero sí entra en el ingreso con su costo y precio de catálogo. Si ese costo es mayor que cero, el ingreso queda por encima del egreso, y esa diferencia es correcta.

Lo que sí debe cuadrar es la parte formulada. El costo de cada ítem con fórmula es la suma de `cantidad × costo` de sus insumos, y esos mismos insumos son los que salen en el egreso. Por eso:

| Comparación | Fórmula | EnsamblePOS 1052 | Resultado |
| --- | --- | --- | --- |
| Egreso 23 | `Σ cantidad × costo` de las 14 materias primas | 90.27025 |  |
| Ingreso 22, solo ítems con fórmula | `Σ cantidad × costo formulado` de 6 ítems | 90.27024 |  |
| Diferencia formulada | debe ser ≤ 0.00001 × número de ítems con fórmula | 0.00001 ≤ 0.00006 | cuadra |
| Ingreso 22, ítems sin fórmula | `Σ cantidad × costo de catálogo` de 4 ítems | 0.00000 | fuera del cuadre |
| Ingreso 22 total | formulado + sin fórmula | 90.27024 |  |

La diferencia de 0.00001 en la parte formulada es solo de redondeo. El Pollo cuesta 55.17289 ÷ 6 = 9.195481…, que se graba como 9.19548, y 6 × 9.19548 = 55.17288. La Chuleta va al revés: 17.98781 ÷ 2 = 8.993905 → 8.99391, y 2 × 8.99391 = 17.98782. Cada ítem con fórmula puede desviarse hasta 0.00001, así que el cuadre queda **casi exacto**. Si la diferencia formulada pasa de esa tolerancia, el servicio no aplica el EnsamblePOS, porque indica un error en el cálculo.

**En este ejemplo** los 4 ítems sin fórmula tienen costo y precio de catálogo 0.00000 (dato real), así que el total del ingreso coincide con la parte formulada. Si el Jugo Papaya tuviera un costo de catálogo, el ingreso subiría en 2.00000 × ese costo, el egreso no cambiaría y el cuadre formulado seguiría siendo el mismo.

## Aclaraciones para escribir los movimientos

Reglas que el modelo de movimientos (`Movimiento`, `DetalleMovimiento`) debe cumplir, para que no se contradigan con las anteriores:

1. **Costo 0.00000 es válido.** Una línea del ingreso 22, de la entrega 51 y de la recepción 50 puede tener costo 0.00000 cuando el ítem no tiene fórmula y su costo de catálogo es 0.00000 (los 4 ítems sin fórmula del 1052). No se rechaza por «costo no mayor a cero». Lo que sí se rechaza es una cantidad menor o igual a 0.
2. **Usuario.** `Inv_Movimiento.IdUsuario` es un `uniqueidentifier`: se usa el Id de usuario de Mix3 que viene en la sesión (el mismo valor que el EnsamblePOS guarda en `IdUsuario varchar(36)`), no un número entero.
3. **Observaciones.** Los **cinco** movimientos (egreso 23, ingreso 22, recepción 50, entrega 51 y el del motivo) llevan «Ensamble {número} · {observación final}», o solo «Ensamble {número}» si la observación final está vacía. El egreso no usa el texto «Ensamble Ingreso: Movimiento No. …» del código actual.
4. **Un artículo por línea en el egreso.** Si una materia prima viene como normal y como gasto (la sandía de Los altos), el egreso lleva una sola línea con la suma de las cantidades, al mismo costo. La vista previa sí las muestra separadas.
5. **Destino.** Ver [Entrega 51 / Recepción 50](#regla): obligatorio para aplicar y sin pedidos en `Pro_PedidoMovInventario`.

## 1 · Configuración real del platillo

### Opciones en `Pos_Opcion`

Las guarniciones, bebidas y panes de cada platillo ya se configuran en el catálogo de artículos (`AbcArticulo.aspx`, pestaña «Guarnición», SP `Pos_Abcopcion`). Cada fila liga un artículo hijo con un platillo padre, **por `Gen_Articulo.AliasPos`** y no por `IdArticulo`, dentro de un tipo de opción de `Pos_OpcionTipo`: Guarnicion 1 a 4, Bebida, Opcion pan, etc. Hay 276 platillos con opciones; 151 tienen fórmula autorizada.

| 15709 Pollo a la Plancha · Q39.00000 · fórmula 10435 |  |  |
| --- | --- | --- |
| Tipo de opción | Opción | Fórmula |
| Guarnicion 1 | 6469 Porcion ensalada mixta | 13787 |
| Bebida | 6584 Jamaica | 13813 |
| 6608 Jugo Papaya | sin fórmula |  |
| 9248 Jugo Pina | 13814 |  |
| 18182 Limonada cardamomo | 13812 |  |
| 15393 Mango pos | 14707 |  |
| 27949 Sabor Tamarindo | 14417 |  |
| 16 Pan con/sin mantequilla | 6545 Pan con ajo | 13791 |
| 27739 Pan con mantequilla | sin fórmula |  |
| 27738 Pan sin mantequilla | sin fórmula |  |

| 25523 Chuleta Cerdo Salsa Champinon. · Q39.00000 · fórmula 13722 |  |  |
| --- | --- | --- |
| Tipo de opción | Opción | Fórmula |
| 10 Guarnicion 1 | 6540 Arroz | 13778 |
| 11 Guarnicion 2 | 18817 Ensalada mixta | sin fórmula |
| 03 Bebida Fria grande | 6584 Jamaica | 13813 |
| 9248 Jugo Pina | 13814 |  |
| 18182 Limonada cardamomo | 13812 |  |
| 15393 Mango pos | 14707 |  |
| 27949 Sabor Tamarindo | 14417 |  |
| 14 Opcion pan | 6545 Pan con ajo | 13791 |
| 27739 Pan con mantequilla | sin fórmula |  |
| 27738 Pan sin mantequilla | sin fórmula |  |
| 16 Pan con/sin mantequilla | 27739 Pan con mantequilla | sin fórmula |
| 27738 Pan sin mantequilla | sin fórmula |  |

### Fórmulas de los ítems del ejemplo (Formulaciones.aspx)

Todas autorizadas (`IdEstado = 4`) y con Rendimiento 1.00000. Los productos son tipo 2, categoría Articulos POS, con costo de catálogo 0.00000. Se excluyen `01BATCH` y `agua`, que son tipo 5 sin control de existencias.

| Ítem | Fórmula | Insumos con control de existencias (cantidad de receta) |
| --- | --- | --- |
| 15709 Pollo a la Plancha | 10435 | pechuga pollo bandeja 0.20310 lb · tocino perry 1.00000 oz · pr lechuga escarola 0.05000 lb · pr aderezo mil islas 0.04000 lb · tomate rojo 0.70000 oz · zanahoria 0.20000 oz · cebolla 0.16000 oz · aceite girasol 0.25000 oz · Pan Q0.50 2.00000 u |
| 25523 Chuleta Cerdo Salsa Champinon. | 13722 | chuleta ahumada 0.21875 lb · pr salsa vino 2.50000 oz · pr relleno champinon 0.03125 lb · pr lechuga escarola 0.05000 lb · pr aderezo mil islas 0.04000 lb · tomate rojo 0.70000 oz · zanahoria 0.20000 oz · cebolla 0.16000 oz · aceite girasol 0.20000 oz |
| 6469 Porcion ensalada mixta | 13787 | tomate rojo 0.70000 oz · zanahoria 0.20000 oz · cebolla 0.16000 oz · pr lechuga escarola 0.05000 oz · pr aderezo mil islas 0.04380 oz |
| 6540 Arroz | 13778 | arroz precocido gallo dorado 0.09210 lb |
| 18182 Limonada cardamomo | 13812 | pr esencia limon cardamomo 4.38000 oz |
| 6545 Pan con ajo | 13791 | Pan Q0.50 2.00000 u |

Las onzas se convierten a libras con el múltiplo 0.06250 de `Gen_Multiplos`, y el aceite a galones con 0.01244. Eso lo hace `Pro_ObtenerFormulacion`.

## 2 · Captura del EnsamblePOS

El cajero de la cafetería registra lo que se sirvió. Por cada renglón busca el plato fuerte por nombre y elige la cantidad; la pantalla muestra un combo por cada tipo de opción configurado para ese platillo en `Pos_Opcion`.

▣ EnsamblePOS

NuevoGuardarAplicar 8

Bodega de origen 1

111CAF

Enviar a 10

GTH ▾

Fecha 2

26/10/2026 12:40

Usuario

cajero.esperanza

Tipo de movimiento 3

Ensamble POS (22 / 23)

EnsamblePOS

1052 · Borrador

Motivo 9

Consumo Personal ▾

opciones: Consumo Personal · Capacitaciones

Observaciones

Almuerzo personal turno mañana

Observación final

Consumo Personal - Almuerzo personal turno mañana

Agregar renglón 4

Plato fuerte

Chuleta Cerdo Salsa Champinon.

Cantidad

2.00000

10 Guarnicion 1 5

Arroz

11 Guarnicion 2

Ensalada mixta

03 Bebida Fria grande

Limonada cardamomo

14 Opcion pan

Pan con ajo

16 Pan con/sin mantequilla

Pan con mantequilla

| # | Plato fuerte | Cant. 6 | Guarniciones | Bebida | Pan | Acciones 7 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Pollo a la Plancha | 4.00000 | Porcion ensalada mixta | Limonada cardamomo | Pan con ajo | ✎ ✕ |
| 2 | Pollo a la Plancha | 2.00000 | Porcion ensalada mixta | Jugo Papaya | Pan sin mantequilla | ✎ ✕ |
| 3 | Chuleta Cerdo Salsa Champinon. | 2.00000 | Arroz · Ensalada mixta | Limonada cardamomo | Pan con ajo · Pan con mantequilla | ✎ ✕ |

- 1**01.01 · Bodega de origen**: las bodegas asignadas al usuario de los tipos de entidad configurados en `Origen:TiposEntidad` (por defecto 5, 3, 6 y 7 si falta la clave). Se muestra por su código en mayúscula y sin espacios (Cafeteria Esperanza = 111CAF); si no hay código, el nombre en mayúscula (06.02).
- 2**01.02 · Fecha y usuario**: los pone el servidor al crear el EnsamblePOS (fecha en hora de Guatemala, usuario de la sesión). No se pueden editar.
- 3**01.03 · Tipo de movimiento**: fijo, Ensamble POS. El usuario no lo elige.
- 4**02.01 · Plato fuerte y cantidad**: el selector de plato fuerte busca en el servidor mientras se escribe: sin texto muestra 5 platos; con texto, hasta 10 coincidencias (contiene, sin distinguir mayúsculas), ordenadas del nombre más corto al más largo y luego alfabético; un texto de más de 100 caracteres se rechaza. Solo aparecen platos fuertes activos con fórmula autorizada que tienen opciones en `Pos_Opcion`. La cantidad debe ser mayor que 0 y se captura con 5 decimales.
- 5**02.02 / 02.03 · Guarniciones, bebida y pan**: al elegir el plato se llama a `Pos_BusquedaOpcion @TipoBusqueda=1` (tipos) y `@TipoBusqueda=2` (opciones por tipo), y se dibuja un combo por tipo. La Chuleta tiene cinco tipos; el Pollo, tres.
- 6**02.04 · Agrupación**: el usuario agregó un cuarto renglón «Pollo a la Plancha × 1.00000 con Porcion ensalada mixta, Limonada cardamomo y Pan con ajo». Como es idéntico al renglón 1, se sumó: 3.00000 + 1.00000 = 4.00000.
- 7**02.05 · Editar y eliminar**: mientras el EnsamblePOS está en borrador cada renglón se puede cambiar o quitar.
- 8**Aplicar**: solo se habilita si todas las materias primas tienen existencia (04.01, 04.02).
- 9**01.04 · Motivo**: selector que se llena con los tipos de `Inv_TipoMov` de `Motivos:Ids` (por defecto 1116, 16, 1129, 46 y 43) que existen y están de alta, en el orden de la lista; un motivo fuera de la lista se rechaza con 422. El nombre elegido se antepone a lo que escribe el usuario: `{Motivo} - {Observaciones}`. Si el usuario no escribe nada, queda solo el motivo. El motivo aporta además el tipo del quinto movimiento (ver [Regla de movimientos](#regla)); los otros cuatro siguen siendo 23/22 y 51/50.
- 10**01.05 · Enviar a**: selector de bodegas **obligatorio** que **el usuario elige en cada EnsamblePOS**, mostrado por su código en mayúscula (GTH, Id 70373, es solo el valor de este ejemplo). Los destinos son los de los tipos de `Destinos:TiposEntidad` más las entidades de `Destinos:Entidades`; deben existir, estar de alta y ser distintos de la bodega de origen, y la misma regla rige en el catálogo, el encabezado y Aplicar. El servicio lo valida, porque `MovInventario.Verificar()` no lo hace para el tipo 50. El borrador puede guardarse sin destino, pero Aplicar se rechaza mientras esté vacío.

### Vista previa de materias primas mientras se captura (02.06, 02.07, 02.08)

Cada vez que el cajero elige un plato, una cantidad o una opción, la pantalla recalcula las materias primas **sin guardar nada**. Muestra lo que ya lleva el EnsamblePOS, lo que agrega el renglón que está armando y el total, contra la existencia de la bodega. Las opciones son **opcionales** y solo aparecen los artículos con formulación autorizada (`Pro_Formulacion.IdEstado = 4`, de alta): cada tipo de opción arranca en «(ninguna)», y el cajero marca solo las que se sirvieron.

Para esta parte el ejemplo es otro EnsamblePOS, el **1053** (borrador, bodega 111CAF), con los tres platillos de referencia: **6528 Tipico** (Q42.00000, fórmula 14336), **17672 Los altos** (Q55.00000, fórmula 13226) y **6508 Cordon Bleu** (Q55.00000, fórmula 10429). Las opciones, fórmulas, costos y existencias son reales; el EnsamblePOS 1052 de las demás secciones no cambia.

#### Opciones configuradas y lo que eligió el cajero

● = elegida. Las opciones sin fórmula se marcan sf. De las opciones configuradas, el cajero eligió 4 de 9 tipos en el Tipico, 5 de 9 en Los altos y 4 de 6 en el Cordon Bleu.

| Platillo | Tipo de opción | Opciones en `Pos_Opcion` | Elegida |
| --- | --- | --- | --- |
| Tipico × 3.00000 R1 | 07 Embutido | Jamon de cerdo · Jamon de pavo | ● Jamon de pavo |
| 08 Opcion frijol | Frijol parado · Frijol volteado | ● Frijol volteado |  |
| 14 Opcion pan | Champurrada · Champurrada integral | ● Champurrada |  |
| 01 Bebida Caliente | Cafe Termo · Te canela sf · Te clasico sf · Te jamaica sf · Te manzanilla sf | ● Cafe Termo |  |
| 02 Bebida Fria pequena | Jugo Naranja · Jugo Papaya sf · Jugo Pina · Jugo Zanahoria sf · Manzana sf · Verde sf | (ninguna) |  |
| 03 Bebida Fria grande | Grande mixto · Jugo de naranja grande · Jugo de papaya grande · Jugo de pina grande · Licuado verde grande (todas sf) | (ninguna) |  |
| Pan | Pan blanco · Pan integral | (ninguna) |  |
| 16 Pan con/sin mantequilla | Pan con mantequilla sf · Pan sin mantequilla sf | (ninguna) |  |
| — | El Tipico tiene dos tipos de pan («14 Opcion pan» y «Pan»); el cajero solo usó el primero. |  |  |
| Los altos × 2.00000 R2 | 07 Embutido | Chorizo · Longaniza · Salchicha | ● Chorizo |
| 08 Opcion frijol | Frijol parado · Frijol volteado | ● Frijol parado |  |
| 09 Opcion platano | Platano azado · Platano frito | ● Platano frito |  |
| 06 Opcion Huevo | Estrellados termino cocidos · medio · tierno · Huevos estrellados · Huevos revueltos (todas sf) | ● Huevos revueltos sf |  |
| 01 Bebida Caliente | Cafe Termo · Te canela · Te clasico · Te jamaica · Te manzanilla (los tés sf) | ● Cafe Termo |  |
| 03 Bebida Fria grande | Grande mixto · Jugo de naranja grande · Jugo de papaya grande · Jugo de pina grande · Jugo Zanahoria (todas sf) | (ninguna) |  |
| 04 Entrada | Fruta sf · Moshito sf | (ninguna) |  |
| 14 Opcion pan | Pan blanco · Pan integral | (ninguna) |  |
| 16 Pan con/sin mantequilla | Pan con mantequilla sf · Pan sin mantequilla sf | (ninguna) |  |
| Cordon Bleu × 2.00000 R3, en captura | Guarnicion 1 | Arroz · Macedonia · Porcion ensalada mixta | ● Arroz |
| Guarnicion 2 | Arroz · Macedonia · Porcion ensalada mixta | ● Macedonia |  |
| Bebida | Jamaica · Limonada cardamomo · Mango pos · Sabor Tamarindo | ● Limonada cardamomo |  |
| 16 Pan con/sin mantequilla | Pan con mantequilla sf · Pan sin mantequilla sf | ● Pan sin mantequilla sf |  |
| Pan | Pan con ajo · Pan mantequilla sf | (ninguna) |  |
| Sopa | Sopa frijol · Sopa pollo · Sopa tomate sf | (ninguna) |  |

#### Pantalla: agregando el renglón 3, vista «Acumulado»

▣ EnsamblePOS 1053 · Agregar renglón

Plato fuerte

Cordon Bleu

Cantidad

2.00000

Guarnicion 1 11

Arroz ▾

Guarnicion 2

Macedonia ▾

Bebida

Limonada cardamomo ▾

16 Pan con/sin mantequilla

Pan sin mantequilla ▾

Pan

(ninguna) ▾

Sopa

(ninguna) ▾

Agregar renglónCancelar

Vista previa de materias primas 12

● Acumulado del EnsamblePOSPor ítemSolo faltantes

| Materia prima | UM | En el EnsamblePOS (R1–R2) | Este renglón | Total | Monto | Existencia | Estado |
| --- | --- | --- | --- | --- | --- | --- | --- |
| pr cordon blue | unidad | 0.00000 | 2.00000 | 2.00000 | 21.94754 | 21.00000 | ok |
| pr chuchito salsa roja | unidad | 3.00000 | 0.00000 | 3.00000 | 12.31818 | 66.00000 | ok |
| huevo cafeteria granja azul | unidad | 10.00000 | 0.00000 | 10.00000 | 9.54860 | 924.00000 | ok |
| chorizo alemana | libra | 0.25000 | 0.00000 | 0.25000 | 8.48202 | 4.00000 | ok |
| cafe tostado mezcla | libra | 0.22050 | 0.00000 | 0.22050 | 8.40614 | 16.34000 | ok |
| frijol colorado | libra | 0.37500 | 0.00000 | 0.37500 | 5.52645 | -3.25025 | faltan 3.62525 |
| pr esencia limon cardamomo | libra | 0.00000 | 0.54750 | 0.54750 | 3.52940 | 7.51625 | ok |
| pr macedonia vegetales | libra | 0.00000 | 0.37500 | 0.37500 | 2.88201 | 8.43750 | ok |
| pr salsa tomate | libra | 0.40625 | 0.00000 | 0.40625 | 2.79940 | 13.09375 | ok |
| crema trebolac | litro | 0.05552 | 0.00000 | 0.05552 | 1.77667 | 7.60000 | ok |
| Pan Q0.50 | unidad | 3.00000 | 5.00000 | 8.00000 | 1.62624 | 50.00000 | ok |
| pr frijol volteado | libra | 0.37500 | 0.00000 | 0.37500 | 1.59089 | 41.50000 | ok |
| aceite girasol | galón | 0.01978 | 0.01244 | 0.03222 | 1.43267 | 5.00000 | ok |
| platano unidad | unidad | 1.00000 | 0.00000 | 1.00000 | 1.39733 | 323.00000 | ok |
| jamon pavo alemana | libra | 0.05625 | 0.00000 | 0.05625 | 1.20535 | 4.00000 | ok |
| arroz precocido gallo dorado | libra | 0.00000 | 0.18420 | 0.18420 | 0.88488 | 27.19937 | ok |
| cebolla | libra | 0.04875 | 0.00000 | 0.04875 | 0.51319 | 10.73467 | ok |
| sandia | unidad | 0.01657 | 0.00000 | 0.01657 | 0.31396 | 22.90452 | ok |
| sandia (Gasto) | unidad | 0.01657 | 0.00000 | 0.01657 | 0.31396 |  |  |
| queso seco zacapa | libra | 0.00938 | 0.00000 | 0.00938 | 0.25123 | 1.76187 | ok |
| tomate rojo | libra | 0.03750 | 0.00000 | 0.03750 | 0.23684 | 4.29080 | ok |
| chile pimiento rojo | libra | 0.01875 | 0.00000 | 0.01875 | 0.15791 | 1.46980 | ok |
| cilantro | onzas | 0.12000 | 0.00000 | 0.12000 | 0.06315 | 68.71740 | ok |
| **23 líneas** 13 |  | **56.39063** | **+30.81338** |  | **87.20401** |  | 1 faltante |

La fila de totales está en montos: lo que ya lleva el EnsamblePOS (56.39063), lo que suma este renglón (30.81338) y el total del egreso si se aplicara hoy (87.20401). La sandía sale en dos líneas porque la fórmula de Los altos la trae una vez normal y otra como gasto, igual que la separa Ensambles.aspx (`IDProperty="IdArticulo,Gasto"`); la existencia se compara contra la suma de las dos.

#### La misma vista previa en «Por ítem»

Acumulado del EnsamblePOS● Por ítem 14Solo faltantes

| Ítem / materia prima | Cantidad | UM | Costo | Monto | Costo unitario del ítem |
| --- | --- | --- | --- | --- | --- |
| ▾ Cordon Bleu × 2.00000 este renglón | 3 MP | 23.51709 | 11.75855 |  |  |
| pr cordon blue | 2.00000 | unidad | 10.97377 | 21.94754 |  |
| Pan Q0.50 | 5.00000 | unidad | 0.20328 | 1.01640 |  |
| aceite girasol | 0.01244 | galón | 44.46531 | 0.55315 |  |
| ▾ Macedonia × 2.00000 este renglón | 1 MP | 2.88201 | 1.44101 |  |  |
| pr macedonia vegetales | 0.37500 | libra | 7.68536 | 2.88201 |  |
| ▾ Limonada cardamomo × 2.00000 este renglón | 1 MP | 3.52940 | 1.76470 |  |  |
| pr esencia limon cardamomo | 0.54750 | libra | 6.44639 | 3.52940 |  |
| ▾ Arroz × 2.00000 este renglón | 1 MP | 0.88488 | 0.44244 |  |  |
| arroz precocido gallo dorado | 0.18420 | libra | 4.80389 | 0.88488 |  |
| ▸ Pan sin mantequilla × 2.00000 este renglón sin fórmula | 0 MP · solo ingreso | 0.00000 | costo de catálogo |  |  |
| ▾ Tipico × 3.00000 | 6 MP | 20.63934 | 6.87978 |  |  |
| pr chuchito salsa roja | 3.00000 | unidad | 4.10606 | 12.31818 |  |
| huevo cafeteria granja azul | 6.00000 | unidad | 0.95486 | 5.72916 |  |
| pr salsa tomate | 0.28125 | libra | 6.89083 | 1.93805 |  |
| queso seco zacapa | 0.00938 | libra | 26.78385 | 0.25123 |  |
| cebolla | 0.02250 | libra | 10.52694 | 0.23686 |  |
| aceite girasol | 0.00373 | galón | 44.46531 | 0.16586 |  |
| ▾ Jamon de pavo × 3.00000 | 1 MP | 1.20535 | 0.40178 |  |  |
| jamon pavo alemana | 0.05625 | libra | 21.42838 | 1.20535 |  |
| ▾ Frijol volteado × 3.00000 | 3 MP | 1.71964 | 0.57321 |  |  |
| pr frijol volteado | 0.37500 | libra | 4.24238 | 1.59089 |  |
| cebolla | 0.00750 | libra | 10.52694 | 0.07895 |  |
| aceite girasol | 0.00112 | galón | 44.46531 | 0.04980 |  |
| ▾ Champurrada × 3.00000 | 1 MP | 0.60984 | 0.20328 |  |  |
| Pan Q0.50 | 3.00000 | unidad | 0.20328 | 0.60984 |  |
| ▾ Cafe Termo × 5.00000 (R1 × 3 + R2 × 2) | 1 MP | 8.40614 | 1.68123 |  |  |
| cafe tostado mezcla | 0.22050 | libra | 38.12309 | 8.40614 |  |
| ▾ Los altos × 2.00000 | 6 MP | 7.19610 | 3.59805 |  |  |
| huevo cafeteria granja azul | 4.00000 | unidad | 0.95486 | 3.81944 |  |
| crema trebolac | 0.05552 | litro | 32.00056 | 1.77667 |  |
| pr salsa tomate | 0.12500 | libra | 6.89083 | 0.86135 |  |
| sandia | 0.01657 | unidad | 18.94743 | 0.31396 |  |
| sandia (Gasto) | 0.01657 | unidad | 18.94743 | 0.31396 |  |
| aceite girasol | 0.00249 | galón | 44.46531 | 0.11072 |  |
| ▾ Chorizo × 2.00000 | 1 MP | 8.48202 | 4.24101 |  |  |
| chorizo alemana | 0.25000 | libra | 33.92809 | 8.48202 |  |
| ▾ Frijol parado × 2.00000 | 5 MP | 6.18173 | 3.09087 |  |  |
| frijol colorado falta | 0.37500 | libra | 14.73720 | 5.52645 |  |
| tomate rojo | 0.03750 | libra | 6.31582 | 0.23684 |  |
| cebolla | 0.01875 | libra | 10.52694 | 0.19738 |  |
| chile pimiento rojo | 0.01875 | libra | 8.42171 | 0.15791 |  |
| cilantro | 0.12000 | onzas | 0.52625 | 0.06315 |  |
| ▾ Platano frito × 2.00000 | 2 MP | 1.95048 | 0.97524 |  |  |
| platano unidad | 1.00000 | unidad | 1.39733 | 1.39733 |  |
| aceite girasol | 0.01244 | galón | 44.46531 | 0.55315 |  |
| ▸ Huevos revueltos × 2.00000 sin fórmula | 0 MP · solo ingreso | 0.00000 | costo de catálogo |  |  |
| **13 ítems con fórmula · 2 sin fórmula** |  | **87.20402** |  |  |  |

La suma por ítem da 87.20402 y la consolidada 87.20401: es el mismo redondeo de la [regla de cuadre](#cuadre), dentro de la tolerancia. Se omiten las líneas de la fórmula que `Pro_ObtenerFormulacion` devuelve con cantidad 0.00000 (ajo, Pan Q0.50 de Los altos, pr sandia decoracion) y las que no controlan existencias (`01BATCH`, `agua`).

#### Cómo crece el consumo renglón por renglón

| Al agregar | Ítems nuevos | MP distintas | Monto acumulado | Estado |
| --- | --- | --- | --- | --- |
| R1 Tipico × 3.00000 | Tipico, Jamon de pavo, Frijol volteado, Champurrada, Cafe Termo | 10 líneas | 29.21785 | ok |
| R2 Los altos × 2.00000 | Los altos, Chorizo, Frijol parado, Platano frito, Huevos revueltos sf; Cafe Termo suma 2.00000 | 19 líneas | 56.39063 | frijol colorado: faltan 3.62525 |
| R3 Cordon Bleu × 2.00000 | Cordon Bleu, Arroz, Macedonia, Limonada cardamomo, Pan sin mantequilla sf | 23 líneas | 87.20401 | 1 faltante |

**El faltante aparece al elegir la opción, no al aplicar.** En cuanto el cajero marca «Frijol parado» en Los altos, la vista previa pinta el frijol colorado en rojo, porque Cafeteria Esperanza tiene −3.25025 lb. Puede cambiar a «Frijol volteado», que usa pr frijol volteado (hay 41.50000 lb), o dejar el tipo en «(ninguna)». Si agrega el renglón así, se guarda, pero Aplicar queda deshabilitado (04.02).

- 11**02.06 · Opciones opcionales**: cada tipo de opción de `Pos_Opcion` se dibuja como un selector que empieza en «(ninguna)». El cajero solo marca lo que se sirvió: el Cordon Bleu tiene 6 tipos y aquí se usaron 4. Una opción no elegida no entra al ingreso ni al egreso.
- 12**02.07 · Vista previa acumulada**: se recalcula en cada cambio del renglón con `VistaPrevia`, que usa el mismo `Calcular` del aplicado más el renglón en captura, y no escribe nada. Columnas: lo que ya lleva el EnsamblePOS, lo que agrega este renglón (resaltado), el total, la existencia y el estado.
- 13**Totales**: en montos (cantidad × costo, 5 decimales). El total coincide con lo que tendría el egreso 23 si se aplicara en ese momento.
- 14**02.08 · Por ítem**: el mismo cálculo, agrupado por ítem: cada plato y cada opción con sus materias primas y su costo unitario formulado. Los ítems sin fórmula aparecen con 0 MP y «solo ingreso». Un ítem que se repite en varios renglones (Cafe Termo) sale una vez con la cantidad sumada. «Solo faltantes» filtra cualquiera de las dos vistas.

## 3 · Cálculo de materias primas

### Ítems a ensamblar (03.01, 03.02, 03.04)

Cada renglón aporta su plato fuerte y cada opción elegida, multiplicados por la cantidad del renglón, y se suman por artículo. Todos entran al ingreso. Los que no tienen fórmula autorizada no aportan materias primas al egreso.

| Ítem | Viene de | Cantidad | Fórmula | Resultado |
| --- | --- | --- | --- | --- |
| 15709 Pollo a la Plancha | R1 × 4 + R2 × 2 | 6.00000 | 10435 | se ensambla |
| 25523 Chuleta Cerdo Salsa Champinon. | R3 × 2 | 2.00000 | 13722 | se ensambla |
| 6469 Porcion ensalada mixta | R1 × 4 + R2 × 2 | 6.00000 | 13787 | se ensambla |
| 6540 Arroz | R3 × 2 | 2.00000 | 13778 | se ensambla |
| 18182 Limonada cardamomo | R1 × 4 + R3 × 2 | 6.00000 | 13812 | se ensambla |
| 6545 Pan con ajo | R1 × 4 + R3 × 2 | 6.00000 | 13791 | se ensambla |
| 6608 Jugo Papaya | R2 × 2 | 2.00000 | — | solo ingreso, sin MP |
| 27738 Pan sin mantequilla | R2 × 2 | 2.00000 | — | solo ingreso, sin MP |
| 18817 Ensalada mixta | R3 × 2 | 2.00000 | — | solo ingreso, sin MP |
| 27739 Pan con mantequilla | R3 × 2 | 2.00000 | — | solo ingreso, sin MP |

**03.04**: los cuatro ítems sin fórmula sí se toman en cuenta. Aparecen en el ingreso 22 con su cantidad, pero no tienen línea de materias primas en el egreso 23. Entran a su costo y precio de catálogo, que en estos cuatro es 0.00000 (dato real), y quedan fuera del [cuadre](#cuadre). La pantalla los marca para que el usuario sepa que no descargan materia prima.

### Costo formulado por ítem (03.03)

| Ítem × cantidad | Σ montos de insumos | Costo unitario | Monto en el ingreso | Con enteros (regla de hoy) |
| --- | --- | --- | --- | --- |
| Pollo a la Plancha × 6.00000 | 55.17289 | 9.19548 | 55.17288 | 8.70874 |
| Chuleta Cerdo Salsa Champinon. × 2.00000 | 17.98781 | 8.99391 | 17.98782 | 9.08831 |
| Limonada cardamomo × 6.00000 | 10.58820 | 1.76470 | 10.58820 | 1.64250 |
| Porcion ensalada mixta × 6.00000 | 3.19710 | 0.53285 | 3.19710 | 0.52682 |
| Pan con ajo × 6.00000 | 2.43936 | 0.40656 | 2.43936 | 0.00000 |
| Arroz × 2.00000 | 0.88488 | 0.44244 | 0.88488 | 0.46050 |
| Subtotal con fórmula (se cuadra contra el egreso 90.27025) | 90.27024 |  | 90.27024 |  |
| Jugo Papaya · Pan sin mantequilla · Ensalada mixta · Pan con mantequilla × 2.00000 c/u sin fórmula | — | 0.00000 (catálogo) | 0.00000 | 0.00000 |
| Total del ingreso |  |  | 90.27024 |  |

Con la regla de hoy (costo de cada insumo redondeado a entero), el Pan con ajo quedaría en 0.00000, porque el Pan Q0.50 cuesta 0.20328 y se redondea a 0.

### Materias primas consolidadas y existencias (03.05, 04.01)

Las 33 líneas de insumos de los seis ítems se suman por artículo y quedan 14 materias primas. Por ejemplo, el Pan Q0.50 sale del Pollo (12.00000) y del Pan con ajo (12.00000), y la lechuga sale del Pollo, la Chuleta y la ensalada. Las existencias son las reales de Cafeteria Esperanza (Id 59).

| Materia prima | Sale de | Cantidad | UM | Costo | Monto | Existencia | Estado |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 19690 pechuga pollo bandeja | Pollo | 1.21860 | libra | 24.35200 | 29.67535 | 2.90000 | ok |
| 460 tocino perry | Pollo | 0.37500 | libra | 32.14370 | 12.05389 | 4.00000 | ok |
| 25461 chuleta ahumada | Chuleta | 0.43750 | libra | 26.78551 | 11.71866 | 1.65625 | ok |
| 18130 pr esencia limon cardamomo | Limonada | 1.64250 | libra | 6.44639 | 10.58820 | 7.51625 | ok |
| 14492 pr lechuga escarola | Pollo, Chuleta, ensalada | 0.41875 | libra | 20.53673 | 8.59976 | 7.50000 | ok |
| 6374 Pan Q0.50 | Pollo, Pan con ajo | 24.00000 | unidad | 0.20328 | 4.87872 | 50.00000 | ok |
| 451 tomate rojo | Pollo, Chuleta, ensalada | 0.61250 | libra | 6.31582 | 3.86844 | 4.29080 | ok |
| 1855 pr aderezo mil islas | Pollo, Chuleta, ensalada | 0.33643 | libra | 5.37422 | 1.80805 | 5.73324 | ok |
| 1852 pr relleno champinon | Chuleta | 0.06250 | libra | 28.51743 | 1.78234 | 0.46875 | ok |
| 620 cebolla | Pollo, Chuleta, ensalada | 0.14000 | libra | 10.52694 | 1.47377 | 10.73467 | ok |
| 635 aceite girasol | Pollo, Chuleta | 0.02364 | galón | 44.46531 | 1.05116 | 3.00000 | ok |
| 2106 zanahoria | Pollo, Chuleta, ensalada | 0.17500 | libra | 5.78961 | 1.01318 | 3.40788 | ok |
| 412 arroz precocido gallo dorado | Arroz | 0.18420 | libra | 4.80389 | 0.88488 | 27.19937 | ok |
| 407 pr salsa vino | Chuleta | 0.31250 | libra | 2.79631 | 0.87385 | 11.96875 | ok |
| Total a descargar (egreso 23) | 90.27025 |  |  |  |  |  |  |

**04.02 · Variante bloqueada, con existencias reales.** El mismo EnsamblePOS en **Cafeteria Parque Central** (101CAF, Id 269) no se puede aplicar: necesita 24.00000 Pan Q0.50 y la existencia es 0.00000. La fila queda en rojo («faltan 24.00000 Pan Q0.50»), el botón Aplicar se deshabilita y no se escribe nada. Las otras 13 materias primas sí alcanzan.

## Secuencia completa

```mermaid
sequenceDiagram
    autonumber
    actor U as Cajero de cafetería
    participant P as Pantalla
    participant API as Servicio
    participant DB as SQL Server
    U->>P: abre la pantalla
    P->>API: GET acceso, bodegas y motivos
    API->>DB: rol del usuario (06.01) + Gen_BusquedaBodegas (06.02, origen y destino filtrados por tipo de entidad) + Inv_TipoMov de `Motivos:Ids`
    U->>P: 111CAF, enviar a la bodega que elige (GTH), motivo Consumo Personal
    API->>DB: crea el EnsamblePOS 1052 en borrador con fecha y usuario (01.02)
    U->>P: busca el plato fuerte (5 sin texto, hasta 10 con texto) + cantidad
    P->>API: GET opciones del platillo
    API->>DB: Pos_BusquedaOpcion tipos y opciones
    U->>P: elige guarniciones, bebida y pan, agrega renglón
    P->>API: guarda renglón (agrupa si es idéntico, 02.04)
    P->>API: GET materias primas del EnsamblePOS
    API->>DB: Pro_ObtenerFormulacion por ítem + Inv_Existencias
    API-->>P: 10 ítems (4 sin fórmula), 14 MP consolidadas, todas ok
    U->>P: Aplicar
    API->>DB: BEGIN TRAN y revalida existencias (04.01, 04.02)
    API->>DB: Egreso 23: 14 MP, existencias −
    API->>DB: Ingreso 22: 10 ítems, con fórmula a costo formulado y sin fórmula a 0, existencias +
    API->>DB: INSERT Pro_Ensamble
    API->>DB: Recepcion 50 en el destino + Entrega 51 en la cafetería, 10 ítems al mismo costo
    API->>DB: EnsamblePOS Aplicado, COMMIT
    API-->>P: EnsamblePOS 1052 aplicado, solo lectura (04.04)
```

## 4 · Aplicación y movimientos (04.03, 04.04, 04.06)

### `Inv_Movimiento`: movimientos (los cuatro del ejemplo; el del motivo se describe abajo)

| IdMovInventario | Tipo | IdBodega | IdEntidad | Observaciones | Líneas | TotalCosto | TotalPrecio |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 20000201 | 23 · Ensamble POS Egreso | 59 Cafeteria Esperanza | 59 | Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana | 14 | 90.27025 | 20.53600 |
| 20000202 | 22 · Ensamble POS Ingreso | 59 Cafeteria Esperanza | 59 | Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana | 10 | 90.27024 | 400.00000 |
| 20000203 | 50 · Recepcion de Producto (vista del destino) | 70373 GTH | 59 (origen) | Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana | 10 | 90.27024 | 400.00000 |
| 20000204 | 51 · Entrega de Producto (vista de Cafeteria Esperanza) | 59 Cafeteria Esperanza | 70373 (destino) | Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana | 10 | 90.27024 | 400.00000 |

**Movimiento del motivo (04.07)**: tras la 50 y la 51 se escribe un quinto movimiento en la bodega y entidad del destino (GTH), con el tipo del motivo (43 en el ejemplo, de salida), las mismas 10 líneas de la recepción y los mismos 90.27024; no cambia ninguna cifra de los otros cuatro.

**01.04**: las observaciones de los movimientos llevan «Ensamble» con el número del EnsamblePOS, el motivo elegido y el texto del usuario. **04.06**: el servicio inserta la 50 y `MovInventario` crea la 51 como su contraparte (`Tipo + 1`), igual que hoy en el cierre de órdenes (caso real 478991). Como los tipos 50/51 no están en la lista de `MovInventario.cs:384`, sin forzar el costo quedarían en 0.00000, el costo de catálogo de los diez ítems. El egreso lleva el precio de catálogo de cada materia prima: solo cebolla (3.50000), tocino (19.00000), arroz (5.00000) y Pan Q0.50 (0.50000) tienen precio.

### `Inv_MovimientoDetalle` del egreso 23

| IdMovInventario | IdArticulo | Materia prima | Cantidad | Precio | Costo | Monto costo |
| --- | --- | --- | --- | --- | --- | --- |
| 20000201 | 19690 | pechuga pollo bandeja | 1.21860 | 0.00000 | 24.35200 | 29.67535 |
| 20000201 | 460 | tocino perry | 0.37500 | 19.00000 | 32.14370 | 12.05389 |
| 20000201 | 25461 | chuleta ahumada | 0.43750 | 0.00000 | 26.78551 | 11.71866 |
| 20000201 | 18130 | pr esencia limon cardamomo | 1.64250 | 0.00000 | 6.44639 | 10.58820 |
| 20000201 | 14492 | pr lechuga escarola | 0.41875 | 0.00000 | 20.53673 | 8.59976 |
| 20000201 | 6374 | Pan Q0.50 | 24.00000 | 0.50000 | 0.20328 | 4.87872 |
| 20000201 | 451 | tomate rojo | 0.61250 | 0.00000 | 6.31582 | 3.86844 |
| 20000201 | 1855 | pr aderezo mil islas | 0.33643 | 0.00000 | 5.37422 | 1.80805 |
| 20000201 | 1852 | pr relleno champinon | 0.06250 | 0.00000 | 28.51743 | 1.78234 |
| 20000201 | 620 | cebolla | 0.14000 | 3.50000 | 10.52694 | 1.47377 |
| 20000201 | 635 | aceite girasol | 0.02364 | 0.00000 | 44.46531 | 1.05116 |
| 20000201 | 2106 | zanahoria | 0.17500 | 0.00000 | 5.78961 | 1.01318 |
| 20000201 | 412 | arroz precocido gallo dorado | 0.18420 | 5.00000 | 4.80389 | 0.88488 |
| 20000201 | 407 | pr salsa vino | 0.31250 | 0.00000 | 2.79631 | 0.87385 |
| Total egreso 23 (14 líneas) | 90.27025 |  |  |  |  |  |

### `Inv_MovimientoDetalle` del ingreso 22 (y las mismas líneas en la 50 y la 51)

| IdMovInventario | IdArticulo | Ítem | Cantidad | Precio | Costo | Monto costo |
| --- | --- | --- | --- | --- | --- | --- |
| 20000202 | 15709 | Pollo a la Plancha | 6.00000 | 39.00000 | 9.19548 | 55.17288 |
| 20000202 | 25523 | Chuleta Cerdo Salsa Champinon. | 2.00000 | 39.00000 | 8.99391 | 17.98782 |
| 20000202 | 18182 | Limonada cardamomo | 6.00000 | 0.00000 | 1.76470 | 10.58820 |
| 20000202 | 6469 | Porcion ensalada mixta | 6.00000 | 13.00000 | 0.53285 | 3.19710 |
| 20000202 | 6545 | Pan con ajo | 6.00000 | 0.00000 | 0.40656 | 2.43936 |
| 20000202 | 6540 | Arroz | 2.00000 | 5.00000 | 0.44244 | 0.88488 |
| 20000202 | 6608 | Jugo Papaya sin fórmula | 2.00000 | 0.00000 | 0.00000 | 0.00000 |
| 20000202 | 27738 | Pan sin mantequilla sin fórmula | 2.00000 | 0.00000 | 0.00000 | 0.00000 |
| 20000202 | 18817 | Ensalada mixta sin fórmula | 2.00000 | 0.00000 | 0.00000 | 0.00000 |
| 20000202 | 27739 | Pan con mantequilla sin fórmula | 2.00000 | 0.00000 | 0.00000 | 0.00000 |
| Total ingreso 22 (10 líneas) · igual en 20000203 y 20000204 | 90.27024 |  |  |  |  |  |

Ninguna línea del egreso viene de los 4 ítems sin fórmula. El cuadre compara el egreso (90.27025) con las 6 líneas con fórmula del ingreso (90.27024): la diferencia de 0.00001 es redondeo y está dentro de la tolerancia (ver la [regla de cuadre](#cuadre)). Las 4 líneas sin fórmula llevan su costo de catálogo y no entran al cuadre.

### Existencias

| 111CAF (Cafeteria Esperanza) | Antes | Egreso 23 | Ingreso 22 | Entrega 51 | Después |
| --- | --- | --- | --- | --- | --- |
| pechuga pollo bandeja | 2.90000 | −1.21860 |  |  | 1.68140 |
| tocino perry | 4.00000 | −0.37500 |  |  | 3.62500 |
| chuleta ahumada | 1.65625 | −0.43750 |  |  | 1.21875 |
| pr esencia limon cardamomo | 7.51625 | −1.64250 |  |  | 5.87375 |
| pr lechuga escarola | 7.50000 | −0.41875 |  |  | 7.08125 |
| Pan Q0.50 | 50.00000 | −24.00000 |  |  | 26.00000 |
| tomate rojo | 4.29080 | −0.61250 |  |  | 3.67830 |
| pr aderezo mil islas | 5.73324 | −0.33643 |  |  | 5.39681 |
| pr relleno champinon | 0.46875 | −0.06250 |  |  | 0.40625 |
| cebolla | 10.73467 | −0.14000 |  |  | 10.59467 |
| aceite girasol | 3.00000 | −0.02364 |  |  | 2.97636 |
| zanahoria | 3.40788 | −0.17500 |  |  | 3.23288 |
| arroz precocido gallo dorado | 27.19937 | −0.18420 |  |  | 27.01517 |
| pr salsa vino | 11.96875 | −0.31250 |  |  | 11.65625 |
| **Pollo a la Plancha** | 0.00000 |  | +6.00000 | −6.00000 | 0.00000 |
| **Chuleta Cerdo Salsa Champinon.** | 0.00000 |  | +2.00000 | −2.00000 | 0.00000 |
| **Limonada · Pan con ajo · Porcion ensalada mixta** | 0.00000 |  | +6.00000 c/u | −6.00000 c/u | 0.00000 |
| **Arroz · Jugo Papaya · Pan sin/con mantequilla · Ensalada mixta** | 0.00000 |  | +2.00000 c/u | −2.00000 c/u | 0.00000 |

| GTH (destino del ejemplo) | Antes | Recepción 50 | Después |
| --- | --- | --- | --- |
| Pollo a la Plancha | 0.00000 | +6.00000 | 6.00000 |
| Chuleta Cerdo Salsa Champinon. | 0.00000 | +2.00000 | 2.00000 |
| Limonada · Pan con ajo · Porcion ensalada mixta | 0.00000 | +6.00000 c/u | 6.00000 c/u |
| Arroz · Jugo Papaya · Pan sin/con mantequilla · Ensalada mixta | 0.00000 | +2.00000 c/u | 2.00000 c/u |

Las materias primas solo bajan en la cafetería; al destino solo llegan los ítems.

### Tablas de enlace

| Tabla | Fila |
| --- | --- |
| `Pro_Ensamble` | 4000101: IdIngreso 20000202, IdEgreso 20000201 |
| EnsamblePOS (nuevo, `Pro_EnsambleCaf`) | 1052 · Estado Aplicado · IdIngreso 20000202 · IdEgreso 20000201 · IdEnsamble 4000101 · IdRecepcion 20000203 · IdEntrega 20000204 |
| `Pro_PedidoMovInventario` | **Nunca se escribe**, sea cual sea el destino (también si es una tienda, `IdTipoEntidad` 4). Los pedidos no forman parte de este flujo; el envío se rastrea con `IdRecepcion` e `IdEntrega` del EnsamblePOS. |
| `Inv_BitacoraExistenciasNegativas` | Sin filas: ningún saldo queda negativo. |

**04.04**: con el estado en «Aplicado», el servicio rechaza cualquier cambio a los renglones y la pantalla abre el EnsamblePOS en solo lectura.

## 4 bis · Revisión del destino antes de aplicar (feature 013)

La cafetería ya no aplica el EnsamblePOS: lo **envía a revisión** y el **destino** (el área que recibe los platos, por ejemplo GESTION TALENTO HUMANO) lo **valida** o lo **rechaza**. Al validar se aplica con los cinco movimientos de siempre, sin cambiar ninguna regla de cálculo ni cifra (90.27024 y 87.20401 siguen igual).

```mermaid
stateDiagram-v2
    [*] --> Borrador
    Borrador --> EnRevision: la cafetería envía a revisión
    EnRevision --> Aplicado: el destino valida (o se vence el plazo)
    EnRevision --> Borrador: el destino rechaza con un motivo
    Aplicado --> [*]
```

| Estado | `Estado` | Qué se puede hacer |
| --- | --- | --- |
| Borrador | 0 | La cafetería edita, guarda el responsable, elimina, imprime el ticket y envía a revisión. |
| En revisión | 2 | La cafetería solo imprime el ticket (con la marca de sin aplicar); no edita ni elimina. El destino valida o rechaza. |
| Aplicado | 1 | Solo lectura. Genera los cinco movimientos y no se modifica ni se deshace. |

**Enviar a revisión** (`POST /api/ensambles/pos/{id}/enviar-revision`, sin cuerpo, 204). Exige lo mismo que aplicaba: al menos un renglón, motivo, destino válido, responsable guardado que siga siendo un empleado de alta, ningún ítem en error de configuración y el costo cuadrado (03.07). **No exige existencia**: se puede enviar con faltantes, porque la cafetería puede tener la mercadería físicamente y no en el sistema. Guarda quién envió y cuándo, y la hora límite.

**Validar** (`POST /api/ensambles/pos/{id}/validar`, sin cuerpo). Lo hace un usuario con el rol `INV_ensamblePos.Validar` cuyo usuario tiene asignado el **destino** del ensamble (`Gen_BusquedaBodegas @TipoBusqueda=4`, que devuelve las bodegas asignadas de los tipos 4, 5, 9, 13 y 15); no necesita la bodega de origen porque no crea ni edita. Aplica el ensamble con los cinco movimientos, a nombre de quien valida, y vuelve a verificar el responsable guardado y la existencia: con faltantes responde 422 con la lista y el ensamble sigue en revisión. **Quien creó el ensamble no puede validarlo ni rechazarlo.**

**Rechazar** (`POST /api/ensambles/pos/{id}/rechazar` con `{ "motivo": "..." }`, 204). El motivo es obligatorio (1 a 500 caracteres). El ensamble vuelve a borrador, la cafetería ve el motivo en el detalle (`motivoRechazo`), lo corrige y lo reenvía; el reenvío empieza una revisión nueva y borra el rechazo anterior.

**Pendientes del destino.** `GET /api/ensambles/pos/revision` trae todos los ensambles En revisión de los destinos asignados al usuario, **sin filtro de fechas**, del más antiguo al más reciente por fecha de envío (campos: `idEnsamblePos`, `fecha`, `fechaEnvio`, `fechaLimite`, bodega, usuario, usuario que envió, motivo, destino, renglones y responsable por nombre). `GET /api/ensambles/pos/revision/{id}` devuelve el detalle de siempre más `vistaPrevia` (acumulado, por ítem y faltantes) calculada sobre lo guardado, de solo lectura. Un ensamble de otro destino, inexistente o que ya no está en revisión es «no encontrado».

**Auto-aplicación.** Si el destino no valida ni rechaza, el ensamble se aplica solo **a las 18:00 del día siguiente al envío** (hora de Guatemala; enviado el lunes a las 09:00 o a las 23:00, vence el martes a las 18:00). Un servicio en segundo plano revisa cada `EnsamblePos:AutoAplicacion:IntervaloMinutos` (5 por defecto) los vencidos y aplica cada uno en su propia transacción, a nombre del usuario de sistema `EnsamblePos:UsuarioSistema`; el detalle lo muestra como «Sistema» con `aplicadoAutomatico = true`. Si falta existencia o falla otra regla (responsable dado de baja, destino que dejó de ser válido), **no se aplica** y el siguiente intento es a las 18:00 del día siguiente, **sin límite de intentos**, hasta que se aplique o el destino lo rechace.

| Configuración | Variable de entorno | Defecto |
| --- | --- | --- |
| `EnsamblePos:AutoAplicacion:HoraLimite` | `EnsamblePos__AutoAplicacion__HoraLimite` | `18:00` (formato de 24 horas `HH:mm`; un valor inválido, como `6pm` o `25:00`, impide arrancar el servicio) |
| `EnsamblePos:AutoAplicacion:IntervaloMinutos` | `EnsamblePos__AutoAplicacion__IntervaloMinutos` | `5` (entre 1 y 1440) |
| `EnsamblePos:AutoAplicacion:Habilitada` | `EnsamblePos__AutoAplicacion__Habilitada` | `true` |
| `EnsamblePos:UsuarioSistema` | `EnsamblePos__UsuarioSistema` | GUID del usuario de sistema (obligatorio si la auto-aplicación está habilitada) |
| `EnsamblePos:RolRevision` | `EnsamblePos__RolRevision` | `INV_ensamblePos.Validar` |

**Concurrencia.** `Estado` es token de concurrencia: validar, rechazar y la auto-aplicación a la vez dejan **un solo resultado** y nunca duplican movimientos. Cuenta quien llegó primero; el segundo recibe 422 con «El ensamble ya fue validado y aplicado.», «ya fue rechazado» o «ya fue aplicado automáticamente». Posponer un intento solo actúa si el ensamble sigue En revisión.

**Trazabilidad.** `Pro_EnsambleCaf` guarda quién creó y cuándo (`IdUsuario`, `Fecha`), quién envió y cuándo (`IdUsuarioEnvio`, `FechaEnvio`), quién validó o rechazó y cuándo (`IdUsuarioRevision`, `FechaRevision`), el `MotivoRechazo`, `AplicadoAutomatico` y la hora límite (`FechaProximoIntento`). El detalle los devuelve por nombre (`usuarioEnvio`, `usuarioRevision`, `fechaLimite`…), y el listado admite `estado=EnRevision` y suma `totalEnRevision` en su resumen. El código de empleado del responsable nunca aparece en estas respuestas, en el ticket, en las observaciones de los movimientos ni en los registros.

**Ticket de un ensamble en revisión.** Se imprime igual que el de un borrador, pero con la marca «\*\*\* EN REVISION - SIN APLICAR \*\*\*» y sin costos, movimientos ni fecha de aplicado.

## 5 · Consulta (05.01, 05.02, 05.03, 04.05)

▤ EnsamblePOS

Bodega

111CAF

Del / Al

26/10/2026 – 26/10/2026

Estado · Usuario

Todos · Todos

| EnsamblePOS | Fecha | Usuario | Motivo | Enviado a | Renglones | Costo | Estado | Movimientos |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1048 | 26/10 07:55 | cajero.esperanza | Capacitaciones | (otra bodega) | 5 | 61.40000 | Aplicado | 23: 20000150 · 22: 20000151 · 50/51: 20000152/53 |
| 1052 | 26/10 12:40 | cajero.esperanza | Consumo Personal | GTH | 3 | 90.27024 | Aplicado | 23: 20000201 · 22: 20000202 · 50/51: 20000203/04 |
| 1057 | 26/10 16:10 | cajero2.esperanza | Consumo Personal | — | 2 | — | Borrador | — |

**04.05**: se pueden registrar varios EnsamblePOS el mismo día en la misma bodega, y cada uno puede ir a un destino distinto. Cada uno genera su propio par 23/22 y su envío 51/50. **05.02 y 05.03**: al abrir el 1052 se ven sus tres renglones con las opciones elegidas y, en una segunda pestaña, las 14 materias primas descargadas (el detalle del egreso 20000201). Los EnsamblePOS 1048 y 1057 solo ilustran el listado. El listado y el detalle muestran la bodega y el destino por su código en mayúscula (111CAF, GTH).

**Ticket y costo por renglón.** `GET /api/ensambles/pos/{id}/ticket` devuelve `{ "ancho": 40, "lineas": [...] }` de un ensamble aplicado o en borrador (404 si no existe o no pertenece a sus bodegas). El de un **borrador** sirve para entregar los platos cuando la cafetería tiene la existencia física pero todavía no en el sistema: lleva centrada la marca «\*\*\* BORRADOR - SIN APLICAR \*\*\*» debajo del número y no trae columna de costo, `TOTAL COSTO`, movimientos ni fecha de aplicado, porque aún no ha movido inventario; el responsable solo aparece si ya está guardado. El ticket de un aplicado lleva título centrado (`Ticket:Encabezado`, por defecto «MIX 4»), datos del ensamble con las etiquetas alineadas, tabla CANT / DESCRIPCION / COSTO con las guarniciones debajo de cada renglón, `TOTAL COSTO`, responsable, observación (nunca el DPI), movimientos y fecha de aplicado; los campos sin dato se omiten y ninguna línea supera `Ticket:Ancho` (40 por defecto, TM-U220). El front solo imprime las líneas. Además, cada renglón del detalle trae `costo` = Σ (cantidad × costo unitario del platillo y de cada opción) tomado de las líneas del ingreso, o `null` si el ensamble no está aplicado o falta alguna línea.

## 6 · Seguridad (06.01, 06.02)

| Id | Cómo se cumple |
| --- | --- |
| 06.01 | Hoy el menú se arma por usuario con `Sis_BusquedaMenus @IdUsuario` (`Site.Master.cs`), pero eso solo oculta la opción. El servicio además debe validar el rol en cada llamada (por ejemplo, «Cajero cafetería» o «Supervisor cafetería»), no solo en el menú. |
| 06.02 | Las bodegas de origen salen de `Gen_BusquedaBodegas @TipoBusqueda=2, @IdUsuario, @IdEmpresa`, el mismo SP que usan Ensambles.aspx y EnsamblePos.aspx: son las bodegas asignadas al usuario, filtradas a los tipos de entidad de `Origen:TiposEntidad` (por defecto 5, 3, 6 y 7). Los destinos son los tipos de `Destinos:TiposEntidad` más las entidades de `Destinos:Entidades`, deben existir, estar de alta y ser distintos de la bodega de origen. La misma regla rige en el catálogo, el encabezado y Aplicar: el servidor rechaza una bodega que no cumpla. Se muestran por su código en mayúscula, sin espacios (o el nombre en mayúscula si no hay código). |
| 06.03 | La pantalla se abre con el rol `INV_ensamblePos.vista` (reemplaza a `OrdenPago`; lo valida el front) y la revisión del destino exige además `INV_ensamblePos.Validar`, que el servicio valida en cada operación de revisión (403 sin el rol). |
| 06.04 | La bodega que se valida depende del rol: la cafetería opera por su bodega de **origen**; el revisor por el **destino** asignado (`Gen_BusquedaBodegas @TipoBusqueda=4`) y solo sobre ensambles En revisión, por los endpoints de revisión, en solo lectura más validar o rechazar. Lo que queda fuera de las bodegas del rol es «no encontrado». |

## Tablas, SQL y código

### Tablas existentes que usa

| Tabla | Uso | Columnas |
| --- | --- | --- |
| `Pos_Opcion` | lee | IdOpcion, IdArticulo (AliasPos hijo), IdOpcionTipo, IdArticuloPadre (AliasPos padre), Debaja |
| `Pos_OpcionTipo` | lee | idopciontipo, nombre, debaja |
| `Inv_TipoMov` | lee | IdTipoMov, Nombre, Factor (motivos de `Motivos:Ids`) |
| `Pro_Formulacion` / `Pro_FormulacionDetalle` | lee | IdFormulacion, IdArticulo, Rendimiento, IdEstado, Debaja / Cantidad, IdUnidadMedida |
| `Gen_Articulo`, `Gen_TipoArticulo`, `Gen_Multiplos` | lee | AliasPos, Costo, Precio, IdTipoArticulo, ControlExistencias, Multiplo |
| `Gen_Entidad` | lee (vía SP) | IdEntidad, Nombre, IdTipoEntidad |
| `Inv_Existencias` | lee y escribe | IdArticulo, IdEntidad, Cantidad |
| `Inv_Movimiento` / `Inv_MovimientoDetalle` | escribe | tipos 23, 22, 50 y 51; detalle con Cantidad, Precio, Costo |
| `Pro_Ensamble` | escribe | IdEnsamble, IdIngreso, IdEgreso |
| `Inv_BitacoraExistenciasNegativas` | escribe si aplica | IdMovInventario, IdArticulo, IdEntidad, Cantidad, FechaOperacion |

### Tablas nuevas para el EnsamblePOS propuesta

```
create table Pro_EnsambleCaf (
    IdDocumento    int identity primary key,
    IdBodega       int          not null,      -- Gen_Entidad (bodega de origen)
    IdDestino      int          null,          -- bodega que elige el usuario (01.05); null solo en borrador, obligatorio para aplicar
    Fecha          datetime     not null,      -- la pone el servidor (01.02)
    IdUsuario      varchar(36)  not null,      -- la pone el servidor (01.02)
    Estado         tinyint      not null default 0,   -- 0 borrador, 1 aplicado (04.04), 2 en revisión (feature 013)
    IdMotivo       int          null,          -- Inv_TipoMov de Motivos:Ids (01.04)
    Observaciones  varchar(500) null,          -- texto del usuario, sin el motivo
    IdEgreso       int null, IdIngreso int null, IdEnsamble int null,   -- se llenan al aplicar
    IdRecepcion    int null, IdEntrega int null,                        -- 50 y 51 (04.06)
    FechaAplicado  datetime null,
    -- revisión del destino (feature 013)
    IdUsuarioEnvio varchar(36) null, IdUsuarioMix4Envio int null, FechaEnvio datetime null,
    IdUsuarioRevision varchar(36) null, IdUsuarioMix4Revision int null, FechaRevision datetime null,
    MotivoRechazo  varchar(500) null,          -- obligatorio al rechazar
    AplicadoAutomatico bit not null default 0, -- 1 si lo aplicó el servicio en segundo plano
    FechaProximoIntento datetime null);        -- hora límite; índice (Estado, FechaProximoIntento)

create table Pro_EnsambleCafDetalle (
    IdRenglon      int identity primary key,
    IdDocumento    int not null references Pro_EnsambleCaf,
    IdPlatillo     int not null,               -- Gen_Articulo del plato fuerte
    Cantidad       decimal(18,5) not null check (Cantidad > 0),   -- 5 decimales (03.06)
    Firma          varchar(400) not null);     -- platillo + opciones ordenadas, para agrupar (02.04)

create table Pro_EnsambleCafDetalleOpcion (
    IdRenglon      int not null references Pro_EnsambleCafDetalle,
    IdOpcionTipo   varchar(36) not null,       -- Pos_OpcionTipo
    IdArticulo     int not null,               -- Gen_Articulo elegido
    primary key (IdRenglon, IdOpcionTipo, IdArticulo));
```

### Consultas de lectura

```
-- 06.02 · bodegas asignadas al usuario; el servicio filtra el origen por Origen:TiposEntidad (5, 3, 6 y 7) y el destino por Destinos:TiposEntidad (vacío) más Destinos:Entidades (179, 188, 14140 y 169)
exec Gen_BusquedaBodegas @TipoBusqueda = 2, @IdUsuario = @IdUsuario, @IdEmpresa = @IdEmpresa;

-- 01.04 · motivos para las observaciones (los de Motivos:Ids; todos con Factor -1 en Inv_TipoMov, su sentido sale del Factor)
select IdTipoMov IdMotivo, Nombre from Inv_TipoMov
where IdTipoMov in (1116, 16, 1129, 46, 43) and Debaja is null;   -- ids de Motivos:Ids

-- 02.01 · platos fuertes: con fórmula autorizada y con opciones configuradas
--   la búsqueda del servicio agrega a esta consulta: filtro por texto (contiene, sin distinguir mayúsculas; máx. 100 caracteres),
--   orden por longitud de nombre y luego alfabético, y solo 5 filas sin texto o 10 con texto
select distinct a.IdArticulo, a.Nombre, round(a.Precio, 5) Precio, a.AliasPos
from Gen_Articulo a
  inner join Pro_Formulacion f on f.IdArticulo = a.IdArticulo and f.IdEstado = 4 and f.Debaja is null
  inner join Pos_Opcion o      on o.IdArticuloPadre = a.AliasPos and o.Debaja is null
where a.Debaja is null and a.IdCategoriaArticulo = 19
order by a.Nombre;

-- 02.02 / 02.03 · tipos de opción del platillo y opciones de cada tipo (SP existentes)
exec Pos_BusquedaOpcion @TipoBusqueda = 1, @idarticulo = '615529db-e0c5-485c-be10-6255c1baac75';   -- AliasPos de Pollo a la Plancha
exec Pos_BusquedaOpcion @TipoBusqueda = 2, @idarticulo = '615529db-e0c5-485c-be10-6255c1baac75',
                        @idopciontipo = '<Id del tipo Bebida>';

-- 03.01 / 03.02 / 03.03 · explosión de cada ítem con su cantidad total; el servicio redondea CantidadMP a 5 decimales
exec Pro_ObtenerFormulacion @IdArticulo = 15709, @Cantidad = 6.00000;   -- Pollo a la Plancha
exec Pro_ObtenerFormulacion @IdArticulo = 6469,  @Cantidad = 6.00000;   -- Porcion ensalada mixta
-- … y así con 25523, 18182, 6545 y 6540. Jugo Papaya, Pan sin/con mantequilla y Ensalada mixta
--   no devuelven filas (sin fórmula autorizada): no aportan MP al egreso, pero entran al ingreso a costo de catálogo (03.04)
select IdArticulo, round(Costo, 5) Costo, round(Precio, 5) Precio from Gen_Articulo
where IdArticulo in (6608, 27738, 18817, 27739);                        -- en este ejemplo, 0.00000 los cuatro

-- 04.01 · existencias de las materias primas consolidadas
select IdArticulo, round(Cantidad, 5) Cantidad from Inv_Existencias
where IdEntidad = 59 and IdArticulo in (19690, 460, 25461, 18130, 14492, 6374, 451, 1855, 1852, 620, 635, 2106, 412, 407);
```

### Escrituras al aplicar, en una transacción

```
insert into Inv_Movimiento (Fecha, IdBodega, IdEntidad, IdTipoMov, Estado, Observaciones,
                            NoFactura, Serie, Iva, Isr, IdUsuario, Reclasificado, IdArea)
output inserted.IdMovInventario                                         -- 20000201
values (@Fecha, 59, 59, 23, 1, 'Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana', '', '', 0, 0, @IdUsuario, 0, 0);
insert into Inv_MovimientoDetalle (IdMovInventario, IdArticulo, Cantidad, Precio, Costo)
values (20000201, 19690, 1.21860,  0.00000, 24.35200), (20000201, 460,  0.37500, 19.00000, 32.14370),
       (20000201, 25461, 0.43750,  0.00000, 26.78551), (20000201, 18130, 1.64250, 0.00000, 6.44639),
       (20000201, 14492, 0.41875,  0.00000, 20.53673), (20000201, 6374, 24.00000, 0.50000, 0.20328),
       (20000201, 451,   0.61250,  0.00000,  6.31582), (20000201, 1855, 0.33643, 0.00000, 5.37422),
       (20000201, 1852,  0.06250,  0.00000, 28.51743), (20000201, 620,  0.14000, 3.50000, 10.52694),
       (20000201, 635,   0.02364,  0.00000, 44.46531), (20000201, 2106, 0.17500, 0.00000, 5.78961),
       (20000201, 412,   0.18420,  5.00000,  4.80389), (20000201, 407,  0.31250, 0.00000, 2.79631);
-- Inv_Existencias − por cada materia prima

insert into Inv_Movimiento (...) output inserted.IdMovInventario        -- 20000202
values (@Fecha, 59, 59, 22, 1, @Obs, '', '', 0, 0, @IdUsuario, 0, 0);
insert into Inv_MovimientoDetalle (IdMovInventario, IdArticulo, Cantidad, Precio, Costo)
values (20000202, 15709, 6.00000, 39.00000, 9.19548), (20000202, 25523, 2.00000, 39.00000, 8.99391),
       (20000202, 18182, 6.00000,  0.00000, 1.76470), (20000202, 6469,  6.00000, 13.00000, 0.53285),
       (20000202, 6545,  6.00000,  0.00000, 0.40656), (20000202, 6540,  2.00000,  5.00000, 0.44244),
       (20000202, 6608,  2.00000,  0.00000, 0.00000), (20000202, 27738, 2.00000,  0.00000, 0.00000),   -- sin fórmula: costo de catálogo (03.04)
       (20000202, 18817, 2.00000,  0.00000, 0.00000), (20000202, 27739, 2.00000,  0.00000, 0.00000);
-- Inv_Existencias + por cada ítem

insert into Pro_Ensamble (IdIngreso, IdEgreso) output inserted.IdEnsamble values (20000202, 20000201);   -- 4000101

-- 04.06 · envío a la bodega elegida (@IdDestino; en el ejemplo 70373 GTH)
insert into Inv_Movimiento (...) output inserted.IdMovInventario        -- 20000203
values (@Fecha, @IdDestino, 59, 50, 1, @Obs, '', '', 0, 0, @IdUsuario, 0, 0);
insert into Inv_Movimiento (...) output inserted.IdMovInventario        -- 20000204
values (@Fecha, 59, @IdDestino, 51, 1, @Obs, '', '', 0, 0, @IdUsuario, 0, 0);
-- las mismas 10 líneas del ingreso 22 en 20000203 y en 20000204, con el mismo costo;
-- Inv_Existencias + en @IdDestino y − en 59 Cafeteria Esperanza

-- totales de los cuatro movimientos, con 5 decimales
update m set TotalCosto = round(t.Costo, 5), TotalPrecio = round(t.Precio, 5)
from Inv_Movimiento m
  inner join (select IdMovInventario,
                     sum(round(Cantidad * Costo, 5))  Costo,
                     sum(round(Cantidad * Precio, 5)) Precio
              from Inv_MovimientoDetalle
              where IdMovInventario in (20000201, 20000202, 20000203, 20000204)
              group by IdMovInventario) t on t.IdMovInventario = m.IdMovInventario;

update Pro_EnsambleCaf
set Estado = 1, FechaAplicado = getdate(), IdEgreso = 20000201, IdIngreso = 20000202, IdEnsamble = 4000101,
    IdRecepcion = 20000203, IdEntrega = 20000204
where IdDocumento = 1052 and Estado = 0;     -- si no afecta 1 fila, ya estaba aplicado: rollback (04.04)
```

### Código del servicio ficticio

Propuesta en C# (.NET, `Microsoft.Data.SqlClient` + Dapper). No existe en el repositorio. Usa `decimal` en lugar de `double` para que el redondeo a 5 decimales sea exacto.

```
public sealed class EnsamblePosService
{
    const int EnsamblePosIngreso = 22, EnsamblePosEgreso = 23;     // 01.03: fijos
    const int RecepcionProducto = 50, EntregaProducto = 51;         // 04.06: envío
    // 01.04: los motivos válidos se leen de Motivos:Ids en cada solicitud
    static int[] MotivosConfigurados(IConfiguration config) =>
        config.GetSection("Motivos:Ids").Get<int[]>() ?? Array.Empty<int>();

    // 03.06: todo con 5 decimales, la mitad se aleja del cero (igual que ROUND de SQL)
    static decimal R5(decimal x) => Math.Round(x, 5, MidpointRounding.AwayFromZero);

    // 02.01-02.05: agrega un renglón; si ya existe la misma combinación, suma la cantidad
    public void AgregarRenglon(SqlConnection cn, int idEnsamblePos, Renglon r, ContextoUsuario u)
    {
        var doc = ObtenerBorrador(cn, idEnsamblePos, u);                 // falla si está aplicado (04.04)
        ValidarOpciones(cn, r);                                        // cada opción debe existir en Pos_Opcion del platillo;
                                                                       //  02.06: r.Opciones puede venir vacía o sin algunos tipos
        decimal cantidad = R5(r.Cantidad);
        if (cantidad <= 0) throw new ReglaException("La cantidad debe ser mayor que 0.");
        string firma = $"{r.IdPlatillo}|{string.Join(",", r.Opciones.OrderBy(o => o.IdOpcionTipo).Select(o => o.IdArticulo))}";
        int? existente = cn.ExecuteScalar<int?>(
            "select IdRenglon from Pro_EnsambleCafDetalle where IdDocumento = @idEnsamblePos and Firma = @firma",
            new { idEnsamblePos, firma });
        if (existente is int id)
            cn.Execute("update Pro_EnsambleCafDetalle set Cantidad = round(Cantidad + @c, 5) where IdRenglon = @id",
                       new { c = cantidad, id });                       // 02.04
        else
            InsertarRenglon(cn, idEnsamblePos, r with { Cantidad = cantidad }, firma);
    }

    // 03.01-03.06 y 04.01: ítems, materias primas consolidadas y estado de existencias
    //  extra: ítems del renglón en captura, solo para la vista previa (02.07)
    public CalculoEnsamble Calcular(SqlConnection cn, SqlTransaction? tx, int idEnsamblePos,
                                     IEnumerable<(int IdArticulo, decimal Cantidad)>? extra = null)
    {
        var items = cn.Query<(int IdArticulo, decimal Cantidad)>(Sql.ItemsDelEnsamble, new { idEnsamblePos }, tx)
                      .Concat(extra ?? [])
                      .GroupBy(i => i.IdArticulo)
                      .Select(g => (IdArticulo: g.Key, Cantidad: R5(g.Sum(x => x.Cantidad))));   // plato + opciones × cantidad

        var ensamblados = new List<ItemEnsamblado>();                   // todos los ítems van al ingreso 22
        var mp = new Dictionary<(int IdArticulo, bool Gasto), LineaMP>();   // como Ensambles.aspx: IdArticulo + Gasto
        foreach (var (idArticulo, cantidad) in items)
        {
            var insumos = cn.Query<Insumo>("Pro_ObtenerFormulacion", new { IdArticulo = idArticulo, Cantidad = cantidad },
                                           tx, commandType: CommandType.StoredProcedure)
                            .Where(i => i.ControlExistencias)
                            .Select(i => i with { CantidadMP = R5(i.CantidadMP) })   // 0.004976 → 0.00498
                            .Where(i => i.CantidadMP != 0)                           // líneas de fórmula en 0.00000
                            .ToList();
            if (insumos.Count == 0)                                        // 03.04: sin fórmula
            {
                ensamblados.Add(new(idArticulo, cantidad, R5(CostoCatalogo(cn, tx, idArticulo)), SinFormula: true, Insumos: []));   // entra al ingreso, sin MP en el egreso
                continue;
            }

            decimal monto = R5(insumos.Sum(i => R5(i.CantidadMP * i.Costo)));
            ensamblados.Add(new(idArticulo, cantidad, R5(monto / cantidad), SinFormula: false, Insumos: insumos));  // costo formulado
            foreach (var i in insumos)                                     // 03.05: consolidar
                mp[(i.IdItemMP, i.Gasto)] = mp.TryGetValue((i.IdItemMP, i.Gasto), out var l) ? l with { Cantidad = R5(l.Cantidad + i.CantidadMP) }
                                                                       : new LineaMP(i.IdItemMP, i.Gasto, i.CantidadMP, R5(i.Costo), R5(i.Precio));
        }
        var existencias = LeerExistencias(cn, tx, Bodega(idEnsamblePos), mp.Keys.Select(k => k.IdArticulo).Distinct());  // 04.01
        var faltantes = mp.Values.GroupBy(l => l.IdArticulo)                // la línea normal y la de gasto suman contra la misma existencia
                          .Where(g => existencias.GetValueOrDefault(g.Key) < g.Sum(l => l.Cantidad))
                          .SelectMany(g => g).ToList();
        return new CalculoEnsamble(ensamblados, mp.Values.ToList(), faltantes, existencias);
    }

    // 02.07 y 02.08: vista previa mientras se captura un renglón; no escribe nada
    public VistaPrevia VistaPrevia(SqlConnection cn, int idEnsamblePos, Renglon? enCaptura, ContextoUsuario u)
    {
        ObtenerBorrador(cn, idEnsamblePos, u);                           // 06.01 / 06.02
        var antes = Calcular(cn, null, idEnsamblePos);
        var extra = enCaptura is null ? [] : ItemsDelRenglon(enCaptura);  // plato + opciones elegidas × cantidad (02.06)
        var con = Calcular(cn, null, idEnsamblePos, extra);

        var acumulado = con.MateriasPrimas.Select(l =>
        {
            decimal previo = antes.MateriasPrimas.FirstOrDefault(a => a.IdArticulo == l.IdArticulo && a.Gasto == l.Gasto)?.Cantidad ?? 0m;
            return new FilaAcumulado(l.IdArticulo, l.Gasto, previo, R5(l.Cantidad - previo), l.Cantidad, R5(l.Cantidad * l.Costo),
                                     con.Existencias.GetValueOrDefault(l.IdArticulo), Falta: con.Faltantes.Contains(l));
        }).OrderByDescending(f => f.Monto).ToList();

        var porItem = con.Ensamblados.Select(i => new FilaItem(       // 02.08: cada ítem con sus insumos
            i.IdArticulo, i.Cantidad, i.SinFormula, i.CostoUnitario,
            EsDelRenglon: extra.Any(e => e.IdArticulo == i.IdArticulo),
            Insumos: i.Insumos.Select(x => new FilaInsumo(x.IdItemMP, x.Gasto, x.CantidadMP, R5(x.Costo), R5(x.CantidadMP * x.Costo))).ToList()))
            .ToList();

        return new VistaPrevia(acumulado, porItem,
                               TotalAntes: R5(antes.MateriasPrimas.Sum(l => R5(l.Cantidad * l.Costo))),   // 56.39063
                               Total:      R5(con.MateriasPrimas.Sum(l => R5(l.Cantidad * l.Costo))));    // 87.20401
    }

    // 04.03 y 04.06: un egreso 23, un ingreso 22 y el envío 51/50 para todo el EnsamblePOS
    public void Aplicar(SqlConnection cn, int idEnsamblePos, ContextoUsuario u)
    {
        using var tx = cn.BeginTransaction(IsolationLevel.ReadCommitted);
        var doc = ObtenerBorrador(cn, idEnsamblePos, u, tx);             // 06.01 rol, 06.02 bodega, 04.04 borrador
        var c = Calcular(cn, tx, idEnsamblePos);
        if (c.Faltantes.Count > 0) throw new ReglaException(Faltantes(c));   // 04.02

        // 01.05: el destino es obligatorio para aplicar (el borrador sí puede guardarse sin él)
        int destino = doc.IdDestino ?? throw new ReglaException("Debe elegir la bodega destino para aplicar.");
        if (destino == doc.IdBodega) throw new ReglaException("El destino debe ser distinto de la bodega de origen.");
        ValidarDestino(cn, tx, destino);                                   // tipo en Destinos:TiposEntidad o entidad en Destinos:Entidades, existe y está dado de alta

        // 03.07: el egreso cuadra solo contra los ítems con fórmula; los sin fórmula pueden subir el ingreso
        var formulados = c.Ensamblados.Where(i => !i.SinFormula).ToList();
        decimal egreso = c.MateriasPrimas.Sum(l => R5(l.Cantidad * l.Costo));                 // 90.27025
        decimal ingresoFormulado = formulados.Sum(i => R5(i.Cantidad * i.CostoUnitario));     // 90.27024
        if (Math.Abs(egreso - ingresoFormulado) > 0.00001m * formulados.Count)               // 0.00001 ≤ 0.00006
            throw new ReglaException($"El costo formulado no cuadra con el egreso: {ingresoFormulado:0.00000} vs {egreso:0.00000}.");

        DateTime fecha = Hora.Guatemala();       // fecha de aplicación, también si el borrador es de otro día
        string obs = Observacion(cn, tx, config, doc);   // 01.04: "Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana"
        int idEgreso = InsertarMovimiento(cn, tx, fecha, doc.IdBodega, doc.IdBodega, EnsamblePosEgreso, obs, u);
        foreach (var l in c.MateriasPrimas)
        {
            InsertarDetalle(cn, tx, idEgreso, l.IdArticulo, l.Cantidad, l.Precio, l.Costo);
            MoverExistencia(cn, tx, idEgreso, l.IdArticulo, doc.IdBodega, -l.Cantidad);
        }
        int idIngreso = InsertarMovimiento(cn, tx, fecha, doc.IdBodega, doc.IdBodega, EnsamblePosIngreso, obs, u);
        foreach (var i in c.Ensamblados)                                   // con y sin fórmula
        {
            InsertarDetalle(cn, tx, idIngreso, i.IdArticulo, i.Cantidad, PrecioCatalogo(cn, tx, i.IdArticulo), i.CostoUnitario);
            MoverExistencia(cn, tx, idIngreso, i.IdArticulo, doc.IdBodega, +i.Cantidad);
        }
        int idEnsamble = cn.ExecuteScalar<int>(
            "insert into Pro_Ensamble(IdIngreso, IdEgreso) output inserted.IdEnsamble values(@idIngreso, @idEgreso)",
            new { idIngreso, idEgreso }, tx);

        // 04.06: envío de los ítems a la bodega que eligió el usuario, al mismo costo del ingreso 22
        //       Siempre 51 y 50, también si el destino es una tienda; nunca se escribe Pro_PedidoMovInventario.
        int idRecepcion = InsertarMovimiento(cn, tx, fecha, destino, doc.IdBodega, RecepcionProducto, obs, u);
        int idEntrega   = InsertarMovimiento(cn, tx, fecha, doc.IdBodega, destino, EntregaProducto,   obs, u);
        foreach (var i in c.Ensamblados)
        {
            decimal precio = PrecioCatalogo(cn, tx, i.IdArticulo);
            InsertarDetalle(cn, tx, idRecepcion, i.IdArticulo, i.Cantidad, precio, i.CostoUnitario);
            InsertarDetalle(cn, tx, idEntrega,   i.IdArticulo, i.Cantidad, precio, i.CostoUnitario);
            MoverExistencia(cn, tx, idRecepcion, i.IdArticulo, destino,      +i.Cantidad);
            MoverExistencia(cn, tx, idEntrega,   i.IdArticulo, doc.IdBodega, -i.Cantidad);
        }

        int filas = cn.Execute(@"update Pro_EnsambleCaf set Estado = 1, FechaAplicado = getdate(),
                                 IdEgreso = @idEgreso, IdIngreso = @idIngreso, IdEnsamble = @idEnsamble,
                                 IdRecepcion = @idRecepcion, IdEntrega = @idEntrega
                                 where IdDocumento = @idEnsamblePos and Estado = 0",
                               new { idEgreso, idIngreso, idEnsamble, idRecepcion, idEntrega, idEnsamblePos }, tx);
        if (filas != 1) throw new ReglaException("El EnsamblePOS ya fue aplicado.");   // 04.04, concurrencia
        ActualizarTotales(cn, tx, idEgreso, idIngreso, idRecepcion, idEntrega);       // SQL de totales con round(…, 5)
        tx.Commit();
    }

    // 01.04: motivo (uno de Motivos:Ids) + texto del usuario
    string Observacion(SqlConnection cn, SqlTransaction tx, IConfiguration config, EnsamblePos doc)
    {
        string? motivo = doc.IdMotivo is int id && MotivosConfigurados(config).Contains(id)
            ? cn.ExecuteScalar<string>("select Nombre from Inv_TipoMov where IdTipoMov = @id", new { id }, tx)
            : null;
        string texto = string.Join(" - ", new[] { motivo, doc.Observaciones?.Trim() }
                                          .Where(s => !string.IsNullOrEmpty(s)));
        return string.IsNullOrEmpty(texto) ? $"Ensamble {doc.IdDocumento}" : $"Ensamble {doc.IdDocumento} · {texto}";
    }

    static int InsertarMovimiento(SqlConnection cn, SqlTransaction tx, DateTime fecha, int idBodega,
                                  int idEntidad, int tipo, string obs, ContextoUsuario u) =>
        cn.ExecuteScalar<int>(@"insert into Inv_Movimiento (Fecha, IdBodega, IdEntidad, IdTipoMov, Estado,
                Observaciones, NoFactura, Serie, Iva, Isr, IdUsuario, Reclasificado, IdArea)
            output inserted.IdMovInventario
            values (@fecha, @idBodega, @idEntidad, @tipo, 1, @obs, '', '', 0, 0, @IdUsuario, 0, 0)",
            new { fecha, idBodega, idEntidad, tipo, obs, u.IdUsuario }, tx);

    static void InsertarDetalle(SqlConnection cn, SqlTransaction tx, int idMov, int idArticulo,
                                decimal cantidad, decimal precio, decimal costo) =>
        cn.Execute(@"insert into Inv_MovimientoDetalle (IdMovInventario, IdArticulo, Cantidad, Precio, Costo)
                     values (@idMov, @idArticulo, @cantidad, @precio, @costo)",
                   new { idMov, idArticulo, cantidad = R5(cantidad), precio = R5(precio), costo = R5(costo) }, tx);

    // suma o resta en Inv_Existencias y registra la bitácora si queda negativo
    static void MoverExistencia(SqlConnection cn, SqlTransaction tx, int idMov, int idArticulo,
                                int idEntidad, decimal delta) =>
        cn.Execute(@"update Inv_Existencias set Cantidad = round(Cantidad + @delta, 5)
                     where IdArticulo = @idArticulo and IdEntidad = @idEntidad;
                     if @@rowcount = 0
                         insert into Inv_Existencias (IdArticulo, IdEntidad, Cantidad) values (@idArticulo, @idEntidad, @delta);
                     insert into Inv_BitacoraExistenciasNegativas (IdMovInventario, IdArticulo, IdEntidad, Cantidad, FechaOperacion)
                     select @idMov, IdArticulo, IdEntidad, Cantidad, getdate() from Inv_Existencias
                     where IdArticulo = @idArticulo and IdEntidad = @idEntidad and Cantidad < 0;",
                   new { idMov, idArticulo, idEntidad, delta = R5(delta) }, tx);
}
```

Diferencias con el código actual: una sola conexión y transacción local en lugar de `TransactionScope`, parámetros en lugar de texto concatenado, `decimal` con 5 decimales en lugar de `double` con enteros, costo formulado forzado en el ingreso 22 y en la entrega y recepción 51/50, un solo par de movimientos de ensamble por EnsamblePOS, y validación de existencias antes de escribir.

## Los mismos platillos en las pantallas actuales

| Dónde | ¿Se puede? | Costo del ingreso | Envío al destino |
| --- | --- | --- | --- |
| Ensambles.aspx | no: los platillos y sus opciones son tipo 2 y no aparecen en la lista; además, solo un producto por ensamble y sin guarniciones | — | Aparte, en otra pantalla |
| EnsamblePos.aspx | no: no usa fórmula, solo convierte 1 a 1 con `Pos_Conversion` | — | No envía |
| Ensambles.aspx con los platillos agregados a la lista, sin otros cambios | sí, un ítem a la vez (10 ensambles para este EnsamblePOS) | 0.00000 (catálogo, tipo 2) | Una entrega aparte, también a costo 0.00000 |
| Servicio propuesto | sí, todo el EnsamblePOS a la vez | formulado con 5 decimales (90.27024) | Incluido, al mismo costo, a la bodega que elige el usuario |

---