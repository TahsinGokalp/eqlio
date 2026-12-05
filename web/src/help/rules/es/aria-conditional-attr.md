---
title: Usar los atributos ARIA solo donde el rol del elemento los permite
criteria: 4.1.2
---

## Qué significa

Algunos atributos ARIA solo se permiten en un elemento en determinadas condiciones. Esta regla examina dos casos frecuentes:

- Una casilla de verificación nativa, `<input type="checkbox">`, tiene un valor de `aria-checked` que contradice su estado real de marcado. El navegador ya informa de si la casilla está marcada, así que `aria-checked` no añade nada y, cuando no está actualizado, da información contradictoria a la tecnología de apoyo.
- Una fila de tabla (`<tr>`) usa, dentro de una tabla normal, atributos que solo corresponden a las filas de una cuadrícula de árbol, como `aria-expanded`, `aria-level`, `aria-posinset` o `aria-setsize`. Las filas de una tabla simple no se pueden expandir ni anidar, así que estos atributos no se admiten ahí.

En ambos casos, un lector de pantalla puede anunciar un estado incorrecto, o ignorar el atributo, de modo que la información que el autor quería transmitir nunca llega.

## A quién afecta

- Los usuarios de lector de pantalla, que pueden oír "no marcada" para una casilla que está marcada, o no saber que una fila se puede expandir.
- Los usuarios de línea braille, que reciben el mismo estado incorrecto o ausente.
- Los usuarios de control por voz, cuyas herramientas describen los controles a partir de la misma información.

## Cómo corregirlo

1. En las casillas de verificación nativas, elimine `aria-checked` y deje que el atributo y la propiedad `checked` lleven el estado. Para un estado "parcialmente marcado", establezca en su lugar la propiedad `indeterminate` del elemento mediante script.
2. Si por algún motivo necesita conservar `aria-checked`, asegúrese de que el script lo actualiza cada vez que cambia la casilla, para que los dos nunca se contradigan. Eliminarlo es más sencillo y más seguro.
3. Para las filas de tabla que se expanden, se contraen o se anidan, determine si la tabla es realmente una cuadrícula de árbol. Si lo es, ponga `role="treegrid"` en el `<table>` y proporcione el comportamiento con teclado que necesita una cuadrícula de árbol.
4. Si la tabla es una tabla de datos simple, elimine de sus filas los atributos propios de los árboles y ofrezca el control de mostrar/ocultar como un botón dentro de una celda, con `aria-expanded` en ese botón.
5. La comprobación informa de la discrepancia; una persona aún tiene que confirmar que el estado restante coincide con lo que se muestra en pantalla.

## Ejemplos

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Enviarme el boletín</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Enviarme el boletín</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Facturas 2025</td><td>12 archivos</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Facturas 2025</button></td>
    <td>12 archivos</td>
  </tr>
</table>
```
