# Manual de usuario — Ensamble POS (combos de cafetería)

Este manual explica, paso a paso, cómo registrar en Mix4 los platos que se sirven en una cafetería y cómo aplicarlos para que el inventario se actualice solo. Al final se explica cómo comprobar el resultado en el Visor de Movimientos de MIX.

> Las imágenes se tomaron con el ensamble de ejemplo **N.º 28** de la cafetería **115CAF**, enviado a **GESTION TALENTO HUMANO** con el motivo **Consumo Personal**. Por seguridad, en las imágenes las contraseñas y el código de empleado aparecen borrosos.

## Contenido

1. ¿Qué es un Ensamble POS?
2. Antes de empezar
3. Palabras que debe conocer
4. Entrar al módulo
5. La pantalla principal (listado)
6. Crear un ensamble nuevo
7. Llenar el motivo, el destino y las observaciones
8. Agregar platos
9. Revisar, corregir o quitar platos
10. Revisar la vista previa
11. Continuar o eliminar un borrador
12. Imprimir un borrador (entregar antes de aplicar)
13. Aplicar el ensamble
14. Consultar un ensamble aplicado e imprimir el ticket
15. Comprobar los movimientos en el Visor de Movimientos de MIX
16. Reglas importantes
17. Mensajes frecuentes y qué hacer
18. Preguntas frecuentes

---

## 1. ¿Qué es un Ensamble POS?

Un **Ensamble POS** es el registro de los platos que la cafetería entrega a un área de la empresa, por ejemplo, la refacción de una capacitación o el consumo del personal.

En el ensamble usted indica:

- de qué **cafetería** (bodega) salen los platos;
- qué **platos** se sirvieron, con sus **opciones** (bebida, pan, sopa, etc.) y la **cantidad**;
- el **motivo** (por qué se entregan) y el **destino** (a qué área van);
- el **responsable**, que es el empleado que recibe o autoriza la entrega.

Cuando usted **aplica** el ensamble, el sistema hace todo lo demás: descuenta de la cafetería los insumos que se usaron, registra los platos preparados, los envía al área de destino y registra allí el motivo. Son **cinco movimientos de inventario** que se crean al mismo tiempo, sin que usted tenga que hacerlos uno por uno.

**Resumen del proceso:**

1. Crear el ensamble (borrador) en la cafetería.
2. Elegir el motivo y el destino.
3. Agregar los platos con sus opciones.
4. Revisar la vista previa (que haya existencia suficiente).
5. (Si hace falta) Imprimir el ticket del borrador para entregar los platos cuando hay existencia física pero todavía no en el sistema.
6. Aplicar el ensamble con el código de empleado del responsable.
7. Imprimir el ticket.
8. (Opcional) Comprobar los movimientos en el Visor de Movimientos de MIX.

## 2. Antes de empezar

Necesita:

- **Usuario y contraseña de Mix4** con acceso al módulo **Ensamble POS**. Si no ve el módulo en el menú, solicite el acceso a Informática.
- Tener **asignada la cafetería** (bodega) donde va a registrar el ensamble. Solo verá las cafeterías que tiene asignadas.
- El **código de empleado** del responsable. Es el código que identifica al empleado en la empresa; no es su DPI.
- **Existencia suficiente** de los insumos en la cafetería. Si falta algo, el sistema no deja aplicar y le indica qué falta.

## 3. Palabras que debe conocer

| Palabra | Qué significa |
|---|---|
| **Borrador** | Ensamble que todavía se puede modificar. No ha movido el inventario. |
| **Aplicado** | Ensamble terminado. Ya generó sus movimientos de inventario y no se puede modificar ni eliminar. |
| **Plato fuerte** | El plato principal que se sirve (por ejemplo, Chapin, Latte, Moka). |
| **Opciones** | Lo que acompaña al plato fuerte según su configuración: bebida, pan, sopa, guarnición, etc. |
| **Renglón** | Cada plato agregado al ensamble, con su cantidad y sus opciones. |
| **Insumo o materia prima** | Lo que se usa para preparar los platos (carne, frijol, café, aceite, etc.). |
| **Vista previa** | Cálculo que hace el sistema antes de aplicar: qué insumos se van a descontar, cuánto cuesta y si hay existencia. |
| **Faltante** | Insumo del que no hay existencia suficiente en la cafetería. |
| **Motivo** | La razón de la entrega: Consumo Personal, Capacitaciones, Promociones, Degustaciones o Control de Calidad DEIN. |
| **Destino** | El área que recibe los platos: ADMINISTRACION, GESTION TALENTO HUMANO, MERCADEO o SISTEMAS DE GESTION. |
| **Responsable** | El empleado de alta que responde por la entrega. Se identifica con su código de empleado y en pantalla solo se muestra su nombre. |
| **Movimiento** | Registro de entrada o salida de inventario en MIX. Cada uno tiene su número. |

## 4. Entrar al módulo

**Paso 1.** Abra Mix4 en el navegador. Escriba su **Nombre Usuario** y su **Password** y pulse **Ingresar**.

![Pantalla de ingreso a Mix4](img/01-ingreso.png)

**Paso 2.** En el menú de la izquierda, abra **Inventarios**, luego **Movimientos**, y pulse **Ensamble POS**.

![Menú Inventarios › Movimientos › Ensamble POS](img/02-menu.png)

> **Atajo:** también puede escribir «Ensamble» en el cuadro **Buscar modulos** del menú.

## 5. La pantalla principal (listado)

Al entrar verá el listado de ensambles de sus cafeterías. Desde aquí puede crear un ensamble nuevo, buscar uno anterior, continuar un borrador o consultar uno ya aplicado.

![Listado de Ensamble POS](img/03-listado.png)

> **Consejo:** el botón con tres rayas (arriba a la izquierda) esconde el menú lateral y deja más espacio para la tabla.

### 5.1 Indicadores

En la parte de arriba hay cuatro cuadros que resumen lo que muestra la tabla con los filtros actuales:

![Indicadores del listado](img/04-indicadores.png)

- **Ensambles**: cuántos ensambles cumplen los filtros.
- **Borradores**: cuántos están pendientes de aplicar.
- **Aplicados**: cuántos ya generaron sus movimientos.
- **Costo aplicado**: la suma del costo de los ensambles aplicados.

### 5.2 Filtros generales

![Filtros generales](img/05-filtros.png)

- **Rango de fechas**: de qué fecha a qué fecha buscar. Al entrar trae del día 1 del mes hasta hoy.

  ![Selección del rango de fechas](img/06-filtro-fechas.png)

- **Bodegas**: para ver solo una o varias cafeterías. «Todas las asignadas» muestra todas las suyas.

  ![Filtro de bodegas](img/07-filtro-bodegas.png)

- **Fecha**: indica a qué fecha se aplica el rango: **Creación** (cuando se creó el ensamble) o **Aplicación** (cuando se aplicó).
- **Estado**: **Todos**, **Borrador** o **Aplicado**.
- **Limpiar**: quita todos los filtros y vuelve a los valores iniciales.

Debajo de los filtros aparecen unas etiquetas grises con los filtros que están activos, por ejemplo «Fechas: 2026-11-01 a 2026-11-20». Puede quitar cualquiera de ellas (menos la de fechas) con la **X** de la etiqueta.

### 5.3 Filtros de cada columna

Debajo del título de cada columna hay un cuadro para filtrar. Escriba y espere un momento; la tabla se actualiza sola.

En el ejemplo se escribió «Santos» en la columna **Responsable**. La tabla muestra solo sus ensambles y aparece la etiqueta «Responsable: Santos».

![Filtro por responsable](img/08-filtro-responsable.png)

| Columna | Qué escribir |
|---|---|
| **N.º** | El número del ensamble. |
| **Bodega**, **Motivo**, **Destino** | Elija de la lista. |
| **Usuario** | El nombre de usuario de quien creó el ensamble. |
| **Responsable** | Parte del nombre del responsable. |
| **Renglones** | Un número o una condición: `>=2` (2 o más), `1..3` (de 1 a 3). |
| **Costo** | Una condición: `>0` (mayor que cero), `10..20` (de 10 a 20). |
| **Movimientos** | El número de uno de los movimientos generados. |

### 5.4 Ordenar la tabla

Pulse el título de una columna para ordenar por ella. Con el primer clic ordena de menor a mayor (▲), con el segundo de mayor a menor (▼) y con el tercero vuelve al orden normal.

![Tabla ordenada por costo](img/09-orden-costo.png)

### 5.5 Qué muestra cada fila y sus botones

Cada fila es un ensamble. La columna **Estado** dice si es **Borrador** (amarillo) o **Aplicado** (verde). En la columna **Movimientos** aparecen los números de los cinco movimientos que generó. Si deja el puntero sobre un número, se ve qué tipo de movimiento es.

![Fila de un ensamble aplicado](img/10-fila-aplicada.png)

Al final de cada fila están los botones. Si la tabla no cabe en la pantalla, deslícela hacia la derecha para verlos.

- En un **borrador**: **Continuar** (para seguir trabajándolo), la **impresora** (imprimir el ticket del borrador; vea la sección 12) y la **papelera** (para eliminarlo).
- En un **aplicado**: el **ojo** (ver el ensamble), la **lista** (ver las materias primas) y la **impresora** (imprimir el ticket).

También puede pulsar en cualquier parte de la fila para abrir el ensamble. La última fila, **Subtotal página**, suma los renglones y el costo de la página.

### 5.6 Páginas

Abajo a la derecha puede cambiar de página y elegir cuántos ensambles ver por página (10, 20, 50 o 100).

![Paginación](img/11-paginacion.png)

## 6. Crear un ensamble nuevo

**Paso 1.** Pulse **Nuevo ensamble** (arriba a la derecha).

![Botón Nuevo ensamble](img/12-boton-nuevo.png)

**Paso 2.** Se abre la ventana **Nuevo ensamble**. Abra la lista **Bodega**. Puede escribir en el buscador para encontrar su cafetería más rápido.

![Lista de bodegas](img/13-nuevo-lista-bodegas.png)

**Paso 3.** Elija la cafetería y pulse **Crear borrador**.

![Bodega elegida](img/14-nuevo-bodega-elegida.png)

**Paso 4.** El sistema crea el borrador, le asigna un número y lo abre. En la parte de arriba verá el número (**N.º 28** en el ejemplo), la etiqueta **Borrador**, la bodega, la fecha de creación y el usuario.

![Borrador recién creado](img/15-borrador-creado.png)

> Si se equivocó de cafetería, elimine el borrador (vea la sección 11) y cree otro.

## 7. Llenar el motivo, el destino y las observaciones

**Paso 1. Motivo.** Abra la lista **Motivo** y elija por qué se entregan los platos.

![Lista de motivos](img/16-motivo-lista.png)

**Paso 2. Destino.** Abra la lista **Destino** y elija el área que recibe los platos. Puede escribir para buscar.

![Lista de destinos](img/17-destino-lista.png)

**Paso 3. Observaciones (opcional).** Escriba una nota, por ejemplo para qué actividad fue la entrega. Se permiten hasta 500 caracteres y el contador lo muestra debajo.

![Encabezado lleno](img/18-encabezado-lleno.png)

> **No hay botón de guardar.** Los cambios del encabezado se guardan solos a los pocos segundos. En el encabezado verá «Guardando» y luego «Guardado». Si aparece «No se pudo guardar», revise su conexión y vuelva a intentarlo.

## 8. Agregar platos

Los platos se agregan en el cuadro **Agregar plato**, uno por uno.

**Paso 1.** Abra la lista **Plato fuerte** y elija el plato. Escriba parte del nombre para buscarlo.

![Lista de platos](img/19-plato-lista.png)

**Paso 2.** Escriba la **Cantidad** o use los botones **−** y **+**. Se permiten decimales.

**Paso 3.** Si el plato tiene **opciones**, aparece una lista por cada tipo (por ejemplo, **Bebida**, **Pan** y **Sopa**). Elija la opción que se sirvió en cada una, o **(ninguna)** si no se sirvió.

![Opciones de un tipo](img/20-opcion-lista.png)

Debajo de las opciones se ve un resumen de lo elegido, por ejemplo «Bebida: Jamaica · Pan: Pan con ajo · Sopa: Sopa frijol» y «3 de 3 opciones».

> - Si un tipo de opción dice **«Sin ningún artículo con fórmula»**, ese tipo no tiene opciones disponibles y no hace falta elegir nada.
> - Si un plato no tiene opciones, el sistema lo indica con un mensaje y basta con la cantidad.
> - El botón **Repetir opciones del último renglón** copia las opciones del plato anterior. Le ahorra tiempo cuando sirve varios platos iguales.

**Paso 4.** Pulse **Agregar**. Mientras no lo pulse, el plato **no** forma parte del ensamble; el sistema se lo recuerda con el mensaje «Este renglón aún no está guardado en el ensamble. Use «Agregar» para incluirlo.».

![Plato listo para agregar](img/21-plato-listo.png)

Si se equivocó antes de agregarlo, pulse **Limpiar** para vaciar el cuadro.

**Paso 5.** Repita los pasos con cada plato. Cada plato agregado aparece en **Renglones del ensamble** y la barra de abajo suma los renglones, el total de unidades y el total del costo.

![Ensamble con dos renglones](img/22-borrador-con-renglones.png)

> Si agrega un plato con exactamente las mismas opciones que uno que ya está en la lista, el sistema avisa «Ya existe este renglón: se sumará la cantidad.» y suma la cantidad al renglón que ya existe.

## 9. Revisar, corregir o quitar platos

En **Renglones del ensamble** se ve cada plato con su código, cantidad y costo. A la derecha de cada renglón están los botones:

![Lista de renglones](img/23-renglones-lista.png)

- **Ojo (Ver opciones)**: muestra las opciones que lleva el plato y si todas están correctas. Solo aparece si el plato tiene opciones.

  ![Detalle del renglón](img/24-renglon-detalle.png)

- **Lápiz (Editar renglón)**: carga el plato en el cuadro de arriba, que cambia a **Editar plato**. Haga los cambios y pulse **Guardar cambios**, o **Cancelar edición** para dejarlo como estaba.

  ![Edición de un renglón](img/25-renglon-editando.png)

- **Papelera (Eliminar renglón)**: quita el plato del ensamble. Primero pide confirmación.

  ![Confirmación para eliminar un renglón](img/26-renglon-eliminar.png)

> La papelera está en el extremo derecho del renglón. Si la pantalla es angosta puede verse cortada.

## 10. Revisar la vista previa

A la derecha está la **Vista previa**. Se recalcula sola cada vez que cambia algo y le dice, antes de aplicar, qué va a pasar con el inventario.

- **Aplicable** (verde): todo está bien y se puede aplicar.
- **No aplicable** (rojo): hay algo que impide aplicar. Pulse «N motivos» para ver la razón.
- **Costo del ensamble**, **Costo del renglón** (el plato que está preparando) y **Total costo**.

Tiene tres pestañas:

**Acumulado**: todos los insumos que se van a descontar, con la cantidad necesaria, la existencia actual y el costo.

![Vista previa: acumulado](img/27-vista-acumulado.png)

**Por ítem**: cada plato y opción por separado. La etiqueta **Con fórmula** indica que el sistema sabe qué insumos lleva.

![Vista previa: por ítem](img/28-vista-por-item.png)

**Faltantes**: los insumos que no alcanzan. Si está vacía dice «No hay faltantes de existencia.».

![Vista previa: faltantes](img/29-vista-faltantes.png)

**Ejemplo de un faltante.** En la imagen se intentó agregar otra vez 2 Chapin con sopa de frijol. El sistema avisa que el renglón ya existe y que se sumará la cantidad. La vista previa pasa a **No aplicable**: la pestaña **Faltantes (1)** indica que no alcanza el «pr sopa frijol» y el renglón se marca con un triángulo rojo. En este caso, reduzca la cantidad, cambie la opción o pida que se reponga el insumo. Si el insumo sí está físicamente en la cafetería, puede imprimir el ticket del borrador para entregar los platos y aplicar después (sección 12).

![Aviso de renglón repetido y faltante de existencia](img/30-aviso-faltante.png)

## 11. Continuar o eliminar un borrador

Un borrador se puede dejar a medias y continuar después. En el listado, búsquelo (puede filtrar **Estado: Borrador**) y pulse **Continuar**.

![Borrador en el listado](img/31-lista-borrador.png)

Para eliminar un borrador que ya no se va a usar, pulse la **papelera** de la fila, o **Eliminar** dentro del ensamble. El sistema pide confirmación:

![Confirmación para eliminar un borrador](img/32-eliminar-borrador.png)

> Eliminar no se puede deshacer. Solo se pueden eliminar **borradores**; un ensamble aplicado no se elimina.

## 12. Imprimir un borrador (entregar antes de aplicar)

Puede pasar que la cafetería **tenga los insumos físicamente pero el sistema todavía no muestre la existencia**; por ejemplo, porque aún no se registró un ingreso. En ese caso, la vista previa dice **No aplicable** y el ensamble no se puede aplicar todavía. Aun así puede **imprimir el ticket del borrador**, entregar los platos y aplicar el ensamble después, cuando el sistema ya tenga la existencia.

**Paso 1.** Dentro del borrador pulse **Imprimir** (arriba a la derecha). También puede usar la **impresora** de la fila del borrador en el listado, que imprime lo que ya está guardado.

![Botón Imprimir en un borrador](img/32a-boton-imprimir-borrador.png)

**Paso 2.** Si tiene un plato a medio agregar o a medio editar, el sistema pregunta qué hacer con él antes de imprimir:

- **Agregar e imprimir** (o **Guardar cambios e imprimir** si estaba editando): guarda el plato y luego imprime.
- **Imprimir sin ese plato**: imprime solo lo que ya está guardado.
- **Cancelar**: no imprime.

![Pregunta antes de imprimir un borrador](img/32b-imprimir-borrador-dialogo.png)

**Paso 3.** En la ventana de impresión del navegador, elija la impresora de tickets y confirme.

El ticket del borrador lleva, debajo del número, la marca `*** BORRADOR - SIN APLICAR ***`. No trae costos, total, movimientos ni fecha de aplicado, porque el inventario todavía no se ha movido.

![Ticket de un borrador](img/32c-ticket-borrador.png)

> **Importante:** imprimir el borrador **no mueve el inventario**. Cuando el sistema ya tenga la existencia, búsquelo en el listado, pulse **Continuar** y aplíquelo (sección 13).

## 13. Aplicar el ensamble

Aplicar es el paso final: genera los movimientos de inventario y ya no se puede deshacer.

**Paso 1.** Revise que la vista previa diga **Aplicable** y pulse **Aplicar ensamble** en la barra de abajo.

![Barra con el botón Aplicar ensamble](img/33-barra-aplicar.png)

> Si el botón está gris, debajo de la barra se explica qué falta. Por ejemplo: «Agregue al menos un renglón.», «Elija un motivo», «Seleccione el destino.» o «Guarde o descarte el renglón en edición antes de aplicar.».

**Paso 2.** Se abre la ventana **Aplicar ensamble** con el resumen: número, motivo, destino, total de unidades y total de costo. Revíselo bien.

![Ventana Aplicar ensamble](img/34-aplicar-dialogo.png)

**Paso 3.** Escriba el **Código de empleado** del responsable. No hay que pulsar ningún botón para buscarlo: el sistema lo busca solo al terminar de escribir.

- Si el código no corresponde a un empleado de alta, aparece en rojo «No se encontró un empleado de alta con ese código» y no se puede confirmar. Revise el código.

  ![Código no encontrado](img/35-codigo-no-encontrado.png)

- Si el código es correcto, aparece el **nombre del empleado** en verde. Compruebe que sea la persona correcta.

  ![Responsable encontrado](img/36-codigo-encontrado.png)

> El código de empleado **nunca** se muestra en listados, tickets ni movimientos; en todas partes solo aparece el **nombre** del responsable.

**Paso 4.** Pulse **Confirmar y aplicar**. Al terminar aparece el aviso «Ensamble 28 aplicado».

![Aviso de ensamble aplicado](img/38-aviso-aplicado.png)

La pantalla muestra el resumen con los **cinco movimientos** generados: **Egreso**, **Ingreso**, **Recepción**, **Entrega** y **Motivo**. Cada uno indica su número, las líneas, el costo y el precio. El ensamble queda con la etiqueta **Aplicado** y muestra el **Responsable** y la **Fecha aplicación**.

![Ensamble aplicado](img/37-aplicado-resumen.png)

Desde aquí puede pulsar **Ver materias primas**, empezar un **Nuevo ensamble** o **Volver a la lista**.

> Si al aplicar falta existencia de algún insumo, el sistema avisa «Faltan existencias para aplicar el ensamble», muestra la tabla de faltantes y **no** aplica nada. Corrija los renglones y vuelva a aplicar.

## 14. Consultar un ensamble aplicado e imprimir el ticket

Abra el ensamble desde el listado: pulse la fila o el **ojo**. Un ensamble aplicado se muestra en modo de solo lectura y tiene dos pestañas:

- **Renglones**: los platos que se aplicaron.
- **Materias primas**: los insumos que se descontaron, con su costo. Al pie muestra el **Total costo** del egreso.

![Materias primas de un ensamble aplicado](img/39-materias-primas.png)

### Imprimir el ticket

Pulse **Imprimir**, arriba a la derecha dentro del ensamble, o la **impresora** de la fila en el listado. Se abre la ventana de impresión del navegador: elija la impresora de tickets y confirme. (El ticket de un borrador se explica en la sección 12.)

![Botón Imprimir](img/40-detalle-aplicado.png)

El ticket trae el número del ensamble, las fechas, el origen, el destino, el motivo, el usuario, los platos con sus opciones, el total del costo, el responsable, la observación y los números de los cinco movimientos.

![Ticket del ensamble](img/41-ticket.png)

## 15. Comprobar los movimientos en el Visor de Movimientos de MIX

Este paso es opcional y sirve para confirmar cómo quedó el inventario en MIX.

### 14.1 Entrar al visor

Abra el Visor de Movimientos (http://172.26.200.22:100/Modulos/Inventarios/Visores/Movimientos.aspx). Ingrese con su **usuario y contraseña de MIX** (pueden ser distintos a los de Mix4) y pulse **Ingresar**.

![Ingreso al visor de MIX](img/42-visor-ingreso.png)

### 14.2 Buscar los movimientos

1. En **Bodega**, escriba parte del nombre (por ejemplo «115») y elija la bodega de la lista.
2. En **DEL** y **AL**, ponga la fecha en que se aplicó el ensamble.
3. Pulse **Actualizar**.

![Filtros del visor](img/43-visor-filtros.png)

Pulse un movimiento de la lista de la izquierda para ver sus artículos en **Detalle Movimiento**, a la derecha. Con **Excel** o **CSV** puede descargar la información.

### 14.3 Qué movimiento aparece en cada bodega

Cada ensamble aplicado genera cinco movimientos: tres en la **cafetería** y dos en el **destino**.

| Tipo en el visor | Bodega donde aparece | Qué representa | En el ejemplo |
|---|---|---|---|
| **Ensamble POS Egreso** | Cafetería (115CAF) | Salida de los **insumos** que se usaron para preparar los platos. | N.º 17857868, 9 artículos |
| **Ensamble POS Ingreso** | Cafetería (115CAF) | Entrada de los **platos y opciones** preparados. | N.º 17857869, 5 artículos |
| **Entrega de Producto** (egreso) | Cafetería (115CAF) | Salida de esos platos **hacia el destino**. | N.º 17857871 |
| **Recepcion de Producto** (ingreso) | Destino (GESTION TALENTO HUMANO) | Entrada de los platos **en el destino**. | N.º 17857870 |
| **Movimiento del motivo** (por ejemplo, **Consumo Personal**) | Destino (GESTION TALENTO HUMANO) | El destino **consume** lo recibido, según el motivo elegido. | N.º 17857872 |

**En la cafetería (115CAF)** se ven el egreso, el ingreso y la entrega:

![Movimientos en 115CAF](img/44-visor-115caf-lista.png)

Egreso: los insumos que se descontaron (carne, frijol, café, aceite, etc.).

![Detalle del egreso](img/45-visor-115caf-egreso.png)

Ingreso: los platos y opciones preparados (Chapin, Jamaica, Latte, Pan con ajo, Sopa frijol).

![Detalle del ingreso](img/46-visor-115caf-ingreso.png)

Entrega de Producto: los mismos platos saliendo hacia GESTION TALENTO HUMANO.

![Detalle de la entrega](img/47-visor-115caf-entrega.png)

**En el destino (GESTION TALENTO HUMANO)** se ven la recepción y el movimiento del motivo. Para verlos, cambie la **Bodega** del visor a GESTION TALENTO HUMANO y pulse **Actualizar**.

![Movimientos en GESTION TALENTO HUMANO](img/48-visor-gth-lista.png)

Recepcion de Producto: los platos que llegaron al destino.

![Detalle de la recepción](img/49-visor-gth-recepcion.png)

Consumo Personal: el motivo, con los mismos platos.

![Detalle del movimiento del motivo](img/50-visor-gth-consumo.png)

### 14.4 Cómo leer las observaciones

Los cinco movimientos llevan la misma observación, con este orden:

**Ensamble {número} · {motivo} - Responsable: {nombre del responsable} - {observaciones del ensamble}**

En el ejemplo:

> Ensamble 28 · Consumo Personal - Responsable: Santos Edwin Fernando Baquiax Ixchajchal - Refacción para la capacitación del personal (ejemplo del manual)

Si el ensamble no tiene observaciones, esa última parte no aparece. Como la columna es angosta, para leer el texto completo arrastre hacia la derecha el borde del título **Observaciones** o descargue la lista con **Excel**.

## 16. Reglas importantes

- Un ensamble **aplicado no se puede modificar, eliminar ni deshacer**. Revise todo antes de confirmar.
- **No se puede aplicar sin responsable.** El responsable debe ser un **empleado de alta**; un código de un empleado dado de baja o inexistente se rechaza.
- El **código de empleado no es el DPI**. Si escribe un DPI, el sistema no encuentra a nadie.
- El código de empleado **nunca se muestra**; solo el nombre del responsable.
- Los platos solo forman parte del ensamble cuando se pulsa **Agregar**, o **Guardar cambios** al editar.
- El encabezado (motivo, destino y observaciones) se **guarda solo**.
- Solo verá y podrá usar las **cafeterías que tiene asignadas**.
- El destino no puede ser la misma cafetería de origen.
- Si falta existencia de algún insumo, **no se aplica nada**: o se aplica todo el ensamble o no se aplica.
- El ticket de un **borrador** se puede imprimir en cualquier momento y queda marcado `*** BORRADOR - SIN APLICAR ***`; imprimirlo **no mueve el inventario**.

## 17. Mensajes frecuentes y qué hacer

| Mensaje | Por qué aparece | Qué hacer |
|---|---|---|
| «Agregue al menos un renglón.» | El ensamble no tiene platos. | Agregue al menos un plato. |
| «Elija un motivo» / «Seleccione el destino.» | Falta el motivo o el destino. | Elíjalos en el encabezado. |
| «Guarde o descarte el renglón en edición antes de aplicar.» | Hay un plato a medio agregar o a medio editar. | Pulse **Agregar** o **Guardar cambios**, o **Descartar cambios de renglón**. |
| «Este renglón aún no está guardado en el ensamble. Use «Agregar» para incluirlo.» | Eligió un plato pero no lo agregó. | Pulse **Agregar**, o **Limpiar** si no lo quiere. |
| «Ya existe este renglón: se sumará la cantidad.» | Ese plato con esas mismas opciones ya está en la lista. | Es normal: la cantidad se suma al renglón existente. |
| «Ingrese una cantidad mayor a 0» / «Cantidad mínima 0.00001» | La cantidad es cero, negativa o muy pequeña. | Corrija la cantidad. |
| «No aplicable» y la pestaña **Faltantes** con datos | No hay existencia suficiente de algún insumo. | Reduzca la cantidad, cambie la opción o solicite la reposición del insumo. |
| «Faltan existencias para aplicar el ensamble» | Al aplicar, la existencia ya no alcanzaba. | Revise la tabla de faltantes, corrija y vuelva a aplicar. |
| «No se encontró un empleado de alta con ese código» | El código no existe, es de un empleado dado de baja o es un DPI. | Verifique el código de empleado con el responsable o con Gestión de Talento Humano. |
| «No tiene cafeterías asignadas para crear ensambles.» | Su usuario no tiene cafeterías asignadas. | Solicite la asignación a Informática. |
| «No tiene asignada la bodega indicada.» | Intentó trabajar con una cafetería que no tiene asignada. | Solicite la asignación o use una de sus cafeterías. |
| «El ensamble no existe o no pertenece a sus bodegas.» | El ensamble es de una cafetería que no tiene asignada o el número no existe. | Revise el número del ensamble. |
| «No hay ensambles para estos filtros» | Ningún ensamble cumple los filtros. | Amplíe el rango de fechas o quite algún filtro. |
| «No se pudo guardar» (en el encabezado) | No se pudo guardar el encabezado. | Revise su conexión y vuelva a hacer el cambio. |
| «La sesión expiró. Inicie sesión nuevamente.» | Pasó mucho tiempo sin actividad. | Vuelva a ingresar con su usuario y contraseña. |

## 18. Preguntas frecuentes

**¿Puedo cambiar algo después de aplicar?**
No. Un ensamble aplicado queda cerrado y este módulo no permite modificarlo ni anularlo. Por eso es importante revisar el resumen antes de pulsar **Confirmar y aplicar**.

**¿Puedo dejar un ensamble a medias?**
Sí. El borrador queda guardado. Búsquelo en el listado (Estado: Borrador) y pulse **Continuar**.

**¿Por qué no se activa el botón Aplicar ensamble?**
Lea el mensaje que aparece debajo de la barra de abajo; siempre explica qué falta.

**¿Dónde veo el código del responsable?**
En ningún lado. Por seguridad, el sistema guarda quién fue el responsable, pero en pantalla, tickets y movimientos solo muestra su nombre.

**¿Por qué algunos artículos tienen costo 0 (por ejemplo, Pan con ajo)?**
Son artículos sin fórmula y con costo 0 en el catálogo. Entran al inventario de los platos, pero no descuentan insumos.

**¿Por qué el costo del egreso y el del ingreso no son exactamente iguales?**
Los costos se redondean a cinco decimales y algunos artículos no tienen fórmula, así que puede haber diferencias muy pequeñas (en el ejemplo, 23.69859 contra 23.69861). Es normal.

**No encuentro mi cafetería en la lista de bodegas.**
Solo aparecen las cafeterías que tiene asignadas. Solicite la asignación a Informática.

**¿Desde qué pantalla se imprime el ticket otra vez?**
Desde el listado, con la **impresora** de la fila, o dentro del ensamble con **Imprimir**. Puede imprimirlo las veces que necesite.

**El sistema dice que no hay existencia, pero los insumos sí están en la cafetería. ¿Puedo entregar los platos?**
Sí. Imprima el ticket del borrador (sección 12) y entregue los platos. Cuando el sistema ya tenga la existencia, por ejemplo después de registrar el ingreso, vuelva al borrador con **Continuar** y aplíquelo.

**¿Dónde quedó el módulo? Antes estaba en Producción.**
Ahora está en **Inventarios › Movimientos › Ensamble POS**. Si tenía guardado el enlace anterior, lo lleva automáticamente a la nueva ubicación.
