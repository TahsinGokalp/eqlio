---
title: Mantener visibles los bordes de los controles y los iconos con colores forzados
criteria: 1.4.11
---

## Qué significa

Con colores forzados, como un tema de alto contraste en Windows, el navegador sustituye los colores de la página por un pequeño conjunto que la persona ha elegido. Los colores de fondo toman el color de fondo del tema, y los degradados de fondo y las sombras (`box-shadow`) se eliminan. Un botón o un campo de formulario cuya forma solo se veía gracias a uno de ellos pierde su borde, y ya no se ve dónde está. Un icono dibujado como una forma de color puede convertirse en un bloque plano de un solo color, o desaparecer.

Esta comprobación solo se ejecuta cuando el proyecto activa el modo de colores forzados. Durante el análisis, un navegador real activa `forced-colors: active`. La comprobación informa de los controles, como botones, campos de formulario y elementos con `role="button"`, que no tienen borde y cuya forma solo se veía gracias a un color de fondo, un degradado o una sombra. También informa de las imágenes pequeñas sin texto, como los iconos SVG, de máscara CSS o de fondo de hasta 96 píxeles, que se convierten en un solo color plano. Un caso típico es un icono dibujado con `mask-image` y `background-color`.

Todos los resultados se marcan para revisión: la comprobación ve que el borde o la imagen han cambiado, no si el control se puede seguir usando. En el mismo modo, el análisis también compara cada elemento enfocable con y sin foco, e informa del foco que ya no se puede ver con la regla de teclado `keyboard-focus-visible`, también para revisión.

## A quién afecta

- Las personas con baja visión que usan un tema de alto contraste para leer la pantalla.
- Las personas con sensibilidad a la luz o migraña que usan colores forzados oscuros.
- Las personas con dificultades de lectura que eligen sus propios colores para cansarse menos.

## Cómo corregirlo

1. Dé a los botones y los campos un borde transparente, como `border: 1px solid transparent`. Los colores forzados lo hacen visible.
2. Dibuje los iconos SVG con `currentColor`, para que tomen el color de texto que eligió la persona.
3. Para los iconos dibujados con una máscara CSS, establezca `background-color: CanvasText` o `ButtonText` dentro de `@media (forced-colors: active)`, o use `forced-color-adjust` con cuidado.
4. No confíe en `box-shadow` para el foco ni para el borde de un control; use `outline`, que los colores forzados conservan.
5. Active usted mismo un tema de alto contraste y compruebe que todos los controles e iconos siguen viéndose.

## Ejemplos

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
