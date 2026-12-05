---
title: Mantener el texto completo cuando la página se amplía al 200 %
criteria: 1.4.4
---

## Qué significa

Las personas con baja visión amplían las páginas para que el texto se vea más grande. Con un zoom del 200 % todo el texto debe seguir estando ahí: nada puede quedar cortado, oculto detrás de otro contenido ni solapado con otro texto.

Durante el análisis, un navegador real dispone la página como con un zoom del 200 %, con una ventana gráfica la mitad de ancha y la mitad de alta en píxeles CSS, como hace un navegador. La comprobación compara el texto antes y después. Informa de un fallo por cada caja con desbordamiento oculto que ahora corta un texto que antes mostraba completo, normalmente una caja con una altura o un ancho fijos que ya no contiene su texto.

El texto acortado con puntos suspensivos o con un límite de líneas, y el texto que ahora se solapa con otro texto, se dejan para revisión. Cuando el primer tamaño de pantalla del análisis es más estrecho de 640 píxeles, la comprobación no se ejecuta: la mitad sería más estrecha que los 320 píxeles que ya cubre la comprobación de reajuste del contenido. La comprobación no prueba la ampliación solo del texto, que ofrecen algunos navegadores; pruébela a mano.

## A quién afecta

- Las personas con baja visión que amplían la página para leerla.
- Las personas mayores que prefieren un texto más grande.
- Las personas que leen en pantallas pequeñas o lejanas.

## Cómo corregirlo

1. Use unidades relativas (`rem`, `em`, `%`) para los tamaños de letra y las cajas que contienen texto.
2. No dé a las cajas que contienen texto una `height` o un `width` fijos con `overflow: hidden`.
3. Permita que la navegación y las barras de herramientas pasen a otra línea o se plieguen en un menú en anchos estrechos.
4. No impida el zoom con `maximum-scale` o `user-scalable=no` en el elemento meta viewport.
5. Amplíe la página al 200 % en un navegador y compruebe que todo el texto se muestra completo.

## Ejemplos

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
