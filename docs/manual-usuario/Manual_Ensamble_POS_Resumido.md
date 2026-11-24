# Manual de usuario — Ensamble POS (versión resumida)

El **Ensamble POS** registra los platos que una cafetería entrega a un área de la empresa, por ejemplo, la refacción de una capacitación o el consumo del personal. Usted indica la cafetería, los platos, el motivo, el destino y el responsable. Al **aplicar**, el sistema descuenta los insumos y genera solo los movimientos de inventario.

> Las imágenes corresponden al ensamble de ejemplo **N.º 28**: cafetería **115CAF**, destino **GESTION TALENTO HUMANO**, motivo **Consumo Personal**.

**Antes de empezar necesita:**

- Usuario de Mix4 con acceso al módulo y la cafetería asignada.
- El **código de empleado** del responsable (no es el DPI).
- Existencia suficiente de los insumos en la cafetería.

## 1. Entrar al módulo

Ingrese a Mix4 con su usuario y contraseña. En el menú de la izquierda abra **Inventarios › Movimientos › Ensamble POS**. También puede escribir «Ensamble» en **Buscar modulos**.

Verá el listado de ensambles de sus cafeterías:

![Listado de Ensamble POS](img/corto-listado.png)

| En el listado | Para qué sirve |
|---|---|
| **Nuevo ensamble** | Crear un ensamble. |
| Cuadros de arriba | Cuántos ensambles, borradores y aplicados hay, y el costo aplicado. |
| **Rango de fechas**, **Bodegas**, **Fecha**, **Estado** | Buscar ensambles. **Limpiar** quita los filtros. |
| Cuadros bajo cada título de columna | Filtrar por número, usuario, responsable, motivo, destino, renglones (`>=2`, `1..3`), costo (`>0`) o movimiento. |
| Título de una columna | Ordenar: un clic ▲, otro ▼ y otro quita el orden. |
| **Continuar** / impresora / papelera (borrador) | Seguir trabajando el borrador, imprimir su ticket o eliminarlo. |
| Ojo / lista / impresora (aplicado) | Ver el ensamble, ver las materias primas o imprimir el ticket. |

> Si la tabla no cabe en la pantalla, deslícela hacia la derecha para ver los botones. El botón de tres rayas (arriba a la izquierda) esconde el menú y da más espacio.

## 2. Crear el ensamble

1. Pulse **Nuevo ensamble**.
2. Elija la **Bodega** (su cafetería); puede escribir para buscarla.
3. Pulse **Crear borrador**. El sistema le asigna un número y lo abre.

![Ventana Nuevo ensamble](img/14-nuevo-bodega-elegida.png)

## 3. Llenar el ensamble

Esta es la pantalla del ensamble en borrador:

![Ensamble en borrador](img/corto-documento.png)

**Encabezado**

- **Motivo**: por qué se entrega (Consumo Personal, Capacitaciones, Promociones, Degustaciones o Control de Calidad DEIN).
- **Destino**: el área que recibe los platos.
- **Observaciones** (opcional): hasta 500 caracteres.

El encabezado **se guarda solo**; no hay botón de guardar.

**Agregar platos** (cuadro **Agregar plato**)

1. Elija el **Plato fuerte**; escriba parte del nombre para buscarlo.
2. Indique la **Cantidad** (puede usar **−** y **+**).
3. Si el plato tiene opciones (**Bebida**, **Pan**, **Sopa**, etc.), elija cada una o **(ninguna)**.

   ![Opciones de un plato](img/20-opcion-lista.png)

4. Pulse **Agregar**. Mientras no lo pulse, el plato no forma parte del ensamble.
5. Repita con cada plato. **Repetir opciones del último renglón** copia las opciones del plato anterior.

**Corregir platos** (lista **Renglones del ensamble**)

- **Ojo**: ver las opciones del plato.
- **Lápiz**: editar; termine con **Guardar cambios** o **Cancelar edición**.
- **Papelera** (en el extremo derecho): quitar el plato.

**Vista previa** (a la derecha)

- **Aplicable** (verde): todo está bien. **No aplicable** (rojo): pulse «N motivos» para ver qué falta.
- Pestañas: **Acumulado** (insumos que se van a descontar), **Por ítem** (cada plato y opción) y **Faltantes** (insumos sin existencia suficiente).

Si hay faltantes, reduzca la cantidad, cambie la opción o pida que se reponga el insumo. Si el insumo sí está físicamente, vea la sección 4. El borrador queda guardado: puede salir y retomarlo después con **Continuar** desde el listado.

## 4. Imprimir un borrador (entregar antes de aplicar)

Si la cafetería **tiene los insumos físicamente pero el sistema todavía no muestra la existencia**, el ensamble aún no se puede aplicar. Puede imprimir el ticket del borrador, entregar los platos y aplicar después.

1. Pulse **Imprimir** dentro del borrador, o la **impresora** de su fila en el listado.
2. Si hay un plato a medio agregar o a medio editar, el sistema pregunta: **Agregar e imprimir** (o **Guardar cambios e imprimir**), **Imprimir sin ese plato** o **Cancelar**.
3. Elija la impresora de tickets.

El ticket lleva la marca `*** BORRADOR - SIN APLICAR ***` y no trae costos ni movimientos. **No mueve el inventario**: cuando el sistema tenga la existencia, abra el borrador con **Continuar** y aplíquelo.

![Ticket de un borrador](img/32c-ticket-borrador.png)

## 5. Aplicar el ensamble

1. Revise que la vista previa diga **Aplicable** y pulse **Aplicar ensamble** en la barra de abajo. Si el botón está gris, debajo se explica qué falta.
2. Revise el resumen: motivo, destino, total de unidades y total de costo.
3. Escriba el **Código de empleado** del responsable. El sistema lo busca solo y muestra el **nombre** en verde. Si dice «No se encontró un empleado de alta con ese código», revise el código.
4. Pulse **Confirmar y aplicar**.

![Ventana Aplicar ensamble con el responsable encontrado](img/36-codigo-encontrado.png)

Al terminar aparece «Ensamble N aplicado» con los **cinco movimientos** generados: **Egreso**, **Ingreso**, **Recepción**, **Entrega** y **Motivo**. El ensamble queda **Aplicado** y muestra el responsable y la fecha de aplicación.

![Ensamble aplicado](img/corto-aplicado.png)

> **Aplicar no se puede deshacer.** Un ensamble aplicado no se modifica ni se elimina. Si falta existencia, el sistema no aplica nada y muestra los faltantes.

## 6. Imprimir el ticket

Pulse **Imprimir** dentro del ensamble, o la **impresora** de la fila en el listado. Elija la impresora de tickets en la ventana de impresión del navegador. El ticket se puede imprimir las veces que necesite.

![Ticket del ensamble](img/41-ticket.png)

## 7. Comprobar en el Visor de Movimientos de MIX (opcional)

1. Abra http://172.26.200.22:100/Modulos/Inventarios/Visores/Movimientos.aspx e ingrese con su usuario de MIX.
2. En **Bodega** escriba parte del nombre y elíjala. Ponga la fecha de aplicación en **DEL** y **AL**, y pulse **Actualizar**.
3. Pulse un movimiento para ver sus artículos en **Detalle Movimiento**.

| Movimiento | Dónde aparece | Qué representa |
|---|---|---|
| **Ensamble POS Egreso** | Cafetería | Salida de los insumos usados. |
| **Ensamble POS Ingreso** | Cafetería | Entrada de los platos preparados. |
| **Entrega de Producto** | Cafetería | Salida de los platos hacia el destino. |
| **Recepcion de Producto** | Destino | Entrada de los platos en el destino. |
| Movimiento del **motivo** (p. ej. **Consumo Personal**) | Destino | El destino consume lo recibido. |

En la cafetería (115CAF):

![Movimientos en la cafetería](img/corto-visor-115caf.png)

En el destino (GESTION TALENTO HUMANO):

![Movimientos en el destino](img/corto-visor-gth.png)

Los cinco movimientos llevan la observación **«Ensamble {número} · {motivo} - Responsable: {nombre} - {observaciones}»**. Para leerla completa, arrastre el borde del título **Observaciones** o descargue la lista con **Excel**.

## 8. Mensajes frecuentes

| Mensaje | Qué hacer |
|---|---|
| «Agregue al menos un renglón.» | Agregue un plato con **Agregar**. |
| «Elija un motivo» / «Seleccione el destino.» | Complete el encabezado. |
| «Guarde o descarte el renglón en edición antes de aplicar.» | Pulse **Agregar** o **Guardar cambios**, o **Descartar cambios de renglón**. |
| «Ya existe este renglón: se sumará la cantidad.» | Es normal: la cantidad se suma al plato que ya está en la lista. |
| «No aplicable» / «Faltan existencias para aplicar el ensamble» | Revise la pestaña **Faltantes** y corrija cantidades u opciones. |
| «No se encontró un empleado de alta con ese código» | Verifique el código de empleado (no es el DPI) o si el empleado está de alta. |
| «No tiene cafeterías asignadas para crear ensambles.» | Solicite la asignación a Informática. |
| «No hay ensambles para estos filtros» | Amplíe el rango de fechas o quite filtros. |
| «La sesión expiró. Inicie sesión nuevamente.» | Vuelva a ingresar. |

## 9. Reglas clave

- No se puede aplicar sin un responsable que sea **empleado de alta**.
- El código de empleado **nunca se muestra**; en pantalla, ticket y movimientos solo aparece el **nombre**.
- Los platos cuentan solo después de pulsar **Agregar**; el encabezado se guarda solo.
- Solo se eliminan **borradores**. Un ensamble aplicado no se modifica ni se deshace.
- Si falta existencia de cualquier insumo, **no se aplica nada**; si sí hay existencia física, imprima el ticket del borrador y aplique después.
