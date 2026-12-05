---
title: Evitar que el elemento con el foco quede detrás de contenido fijo
criteria: 2.4.11
---

## Qué significa

Cuando un elemento recibe el foco del teclado, al menos una parte de él debe seguir visible. Las cabeceras fijas, los avisos de cookies, los botones de chat y otros elementos fijos o adheridos suelen permanecer en la pantalla mientras la página se desplaza, y pueden tapar el elemento que acaba de recibir el foco.

Durante el análisis, un navegador real recorre la página pulsando Tab. La comprobación informa de un fallo cuando el elemento con el foco queda totalmente tapado por un elemento fijo o adherido que tiene fondo propio. Marca un elemento para revisión cuando el elemento que lo tapa no tiene fondo, porque el elemento con el foco puede seguir viéndose a través de él. Los elementos tapados solo en parte no se señalan.

La comprobación examina la página tal como se cargó. Los avisos que aparecen más tarde, o los menús que se abren sobre el contenido, pueden tapar el foco en otras situaciones, así que recorra también usted la página con Tab.

## A quién afecta

- Los usuarios de teclado, que pierden la noción de dónde están cuando el elemento con el foco desaparece detrás de un aviso.
- Las personas con baja visión que usan zoom, para quienes los elementos fijos ocupan una parte mayor de la pantalla.
- Las personas con dificultades de atención o de memoria, que necesitan ver lo que están a punto de activar.

## Cómo corregirlo

1. Añada `scroll-padding-top` al contenedor que se desplaza (a menudo `html`) con la altura de la cabecera fija, para que los elementos con el foco se desplacen hasta quedar visibles debajo de ella.
2. Use `scroll-margin` en los elementos que necesiten espacio adicional, por ejemplo delante de un pie de página fijo.
3. Coloque los avisos de cookies y otros avisos de forma que no tapen el contenido, por ejemplo en la parte superior de la página, dentro del flujo normal.
4. Permita cerrar los avisos y las ventanas de chat, y no los vuelva a abrir en cada página.
5. Recorra la página con Tab, también con un zoom elevado, y compruebe que el elemento con el foco siempre se puede ver.

## Ejemplos

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
