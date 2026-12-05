---
title: Hacer que el atributo headers apunte a celdas de encabezado de la misma tabla
criteria: 1.3.1
---

## Qué significa

Una celda de una tabla tiene un atributo `headers`, pero uno o varios de los valores `id` que contiene no corresponden a ninguna celda de la misma tabla. Puede que el `id` esté mal escrito, pertenezca a una celda de otra tabla, falte por completo o remita a la propia celda.

El atributo `headers` enumera las celdas de encabezado que describen una celda de datos, para que un lector de pantalla pueda anunciarlas mientras el usuario recorre la tabla. Cuando la relación está rota, el usuario oye los encabezados equivocados o ninguno, y pierde la noción de lo que significa un valor.

## A quién afecta

- Los usuarios de lectores de pantalla, que dependen de los encabezados anunciados para entender cada valor.
- Los usuarios de líneas braille, que leen una celda cada vez.
- Las personas que usan herramientas que convierten las tablas a otros formatos, como los modos de lectura.

## Cómo corregirlo

1. Para cada `id` del atributo `headers`, compruebe que existe en la misma tabla una celda de encabezado con exactamente ese `id`. Los valores distinguen entre mayúsculas y minúsculas y se separan con espacios.
2. Corrija los valores mal escritos y elimine los que ya no existan.
3. Asegúrese de que ninguna celda incluya su propio `id`.
4. Dé a cada celda de encabezado un `id` único, y use `<th>` para esas celdas.
5. En una tabla sencilla con una fila de encabezados de columna y quizá una columna de encabezados de fila, normalmente puede eliminar `headers` y usar en su lugar `<th>` con `scope`.

La comprobación confirma que las referencias se resuelven. No puede saber si los encabezados elegidos son los correctos para cada celda, así que lea la tabla con un lector de pantalla o compruebe la correspondencia a mano.

## Ejemplos

```html incorrect
<table>
  <tr><th id="item">Artículo</th><th id="price">Precio</th></tr>
  <tr><td headers="itme">Té</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Artículo</th><th id="price">Precio</th></tr>
  <tr><td headers="item">Té</td><td headers="price">3,50</td></tr>
</table>
```
