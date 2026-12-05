---
title: Mantener el texto legible con un espaciado mayor
criteria: 1.4.12
---

## Qué significa

Algunas personas leen con más facilidad con más espacio entre líneas, párrafos, letras y palabras, y lo ajustan con una extensión del navegador o con su propia hoja de estilos. La página no debe perder contenido cuando lo hacen: ningún texto puede quedar cortado ni solaparse con otro texto.

Durante el análisis, un navegador real aplica a cada elemento el espaciado que indica el criterio de conformidad: altura de línea de 1,5 veces el tamaño de letra, espacio después de los párrafos de 2 veces el tamaño de letra, espaciado entre letras de 0,12 veces y espaciado entre palabras de 0,16 veces. La comprobación compara el texto antes y después. Informa de un fallo por cada caja con desbordamiento oculto que ahora corta un texto que antes mostraba completo, normalmente una caja con una altura o un ancho fijos.

El texto acortado con puntos suspensivos o con un límite de líneas, y el texto que ahora se solapa con otro texto, se dejan para revisión: el texto completo puede estar disponible en otro lugar, o el solapamiento puede ser intencionado. La comprobación examina la página tal como se carga; compruebe a mano los menús, los cuadros de diálogo y la información sobre herramientas.

## A quién afecta

- Las personas con dislexia o con baja visión que necesitan más espacio para leer.
- Las personas que usan sus propias hojas de estilos o herramientas de lectura.

## Cómo corregirlo

1. No dé a las cajas que contienen texto una `height` fija; use `min-height` o deje que crezcan.
2. Evite `overflow: hidden` en las cajas con texto, salvo que el texto se muestre completo de otra forma.
3. Dimensione los botones, las pestañas y las etiquetas con relleno (padding) en lugar de anchos y altos fijos.
4. Deje espacio para líneas más largas en la navegación y en las tarjetas, por ejemplo permitiendo que los elementos pasen a otra línea.
5. Pruebe con un bookmarklet o una extensión de espaciado de texto y compruebe que todo el texto sigue visible.

## Ejemplos

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
