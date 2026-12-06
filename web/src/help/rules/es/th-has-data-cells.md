---
title: Asegurarse de que cada encabezado de tabla describa algún dato
criteria: 1.3.1
---

## Qué significa

Una tabla de datos tiene una celda de encabezado, marcada con `<th>` o con un rol de encabezado, que no describe ninguna celda de datos. A menudo un encabezado de columna no tiene celdas debajo, un encabezado de fila no tiene celdas al lado, o se ha usado `<th>` solo para poner el texto en negrita.

Los lectores de pantalla usan las celdas de encabezado para indicar a los usuarios en qué fila y columna están. Un encabezado sin nada que describir hace confusa la estructura de la tabla, y puede indicar que la relación real entre encabezados y datos no está bien marcada.

## A quién afecta

- Los usuarios de lectores de pantalla, que recorren las tablas celda a celda y dependen de los encabezados.
- Los usuarios de líneas braille, que leen una celda cada vez.
- Las personas que usan modos de lectura o herramientas que convierten las tablas a otros formatos.

## Cómo corregirlo

1. Localice la celda de encabezado señalada y mire la fila y la columna a las que pertenece.
2. Si faltan datos, añada las celdas que corresponden debajo o al lado del encabezado. Las celdas `<td>` vacías son correctas donde no hay ningún valor.
3. Si el encabezado no pertenece a la tabla, elimínelo.
4. Si la celda no es un encabezado sino solo un texto destacado, cámbiela a `<td>` y dele estilo con CSS.
5. Si la tabla solo se usa para la maquetación, elimine todos los elementos `<th>` y dele `role="presentation"`, o mejor aún, use CSS para la maquetación.
6. Para los encabezados que abarcan varias columnas o filas, establezca `colspan`, `rowspan` y `scope` para que el navegador pueda saber qué celdas abarcan.

La comprobación puede encontrar encabezados sin celdas de datos correspondientes. Una persona tiene que decidir aún si la estructura de la tabla corresponde a lo que significan los datos.

## Ejemplos

```html incorrect
<table>
  <tr><th>Nombre</th><th>Función</th><th>Teléfono</th></tr>
  <tr><td>Ana Silva</td><td>Editora</td></tr>
  <tr><td>Ben Okafor</td><td>Diseñador</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Nombre</th><th>Función</th></tr>
  <tr><td>Ana Silva</td><td>Editora</td></tr>
  <tr><td>Ben Okafor</td><td>Diseñador</td></tr>
</table>
```
