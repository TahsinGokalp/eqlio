---
title: Permitir que el contenido quepa en una pantalla estrecha sin desplazamiento horizontal
criteria: 1.4.10
---

## Qué significa

Las personas que amplían un navegador de escritorio al 400 % ven la página en una ventana gráfica de solo 320 píxeles CSS de ancho, el ancho de un teléfono pequeño. El contenido debe entonces reajustarse en una sola columna que solo se desplace hacia arriba y hacia abajo. Si tienen que desplazarse hacia los lados para leer cada línea, o si parte del contenido queda cortada en el borde, la página es difícil o imposible de usar.

Durante el análisis, un navegador real estrecha la página a 320 píxeles CSS. La comprobación informa de un fallo por cada elemento que sobresale por el lateral de la pantalla, y señala el más externo. Las tablas de datos, el código, los mapas, los videos, los marcos y otros contenidos que necesitan dos dimensiones pueden desplazarse hacia los lados, como permite el criterio de conformidad, y no se señalan. También informa del texto que una caja con desbordamiento oculto pasa a cortar con ese ancho.

Algunos resultados se dejan para revisión: una imagen o un dibujo más ancho que la pantalla, una parte de la página que se desplaza hacia los lados dentro de su propia caja, una caja que corta contenido lateral, como un carrusel, el texto acortado con puntos suspensivos y el texto que pasa a solaparse con otro texto. Pueden ser intencionados o necesitar dos dimensiones; una persona decide. La comprobación examina la página tal como se carga; los menús, los cuadros de diálogo y otros estados deben comprobarse a mano.

## A quién afecta

- Las personas con baja visión que amplían la página para leerla.
- Las personas que usan un teléfono o una ventana de navegador estrecha.
- Las personas con dificultades de lectura o de atención, que pierden el hilo cuando se desplazan de un lado a otro en cada línea.

## Cómo corregirlo

1. Use diseños flexibles (flexbox, grid) y anchos relativos en lugar de anchos fijos en píxeles.
2. Permita que las imágenes y los contenidos multimedia se reduzcan con `max-width: 100%` y `height: auto`.
3. Use media queries para apilar columnas, barras de herramientas y navegación en anchos estrechos.
4. Permita que las palabras y las direcciones largas se partan con `overflow-wrap: anywhere`.
5. Ponga las tablas de datos anchas y el código en un contenedor que se desplace hacia los lados por sí solo, para que el resto de la página no lo haga.
6. Amplíe la página al 400 % en un navegador de escritorio de 1280 píxeles de ancho y compruebe que nada requiere desplazamiento horizontal.

## Ejemplos

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
