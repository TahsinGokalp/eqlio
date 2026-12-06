---
title: Hacer que los enlaces dentro del texto se distingan por algo más que el color
criteria: 1.4.1
---

## Qué significa

Un enlace está dentro de un párrafo u otro bloque de texto, y lo único que lo distingue de las palabras que lo rodean es su color. No tiene subrayado, ni negrita, ni borde ni ninguna otra señal visual. Las personas que no pueden distinguir los dos colores ven una frase normal y no tienen forma de saber que una parte de ella es clicable.

El color por sí solo solo puede bastar si el contraste entre el color del enlace y el color del texto es de al menos 3:1, y el enlace recibe además una señal que no sea de color, como un subrayado, cuando se pasa el puntero por encima o recibe el foco. La mayoría de los colores de enlace elegidos para resultar discretos no alcanzan ese contraste.

La comprobación compara los colores y busca las señales visuales habituales. No siempre puede ver todas las técnicas de estilo, como las imágenes de fondo o los pseudoelementos, así que puede ser necesario que una persona confirme si un enlace señalado es realmente difícil de distinguir.

## A quién afecta

- Las personas con deficiencias en la visión de los colores, que pueden no ver la diferencia de tono.
- Las personas con baja visión, o cualquiera que lea en una pantalla poco luminosa o con reflejos.
- Las personas mayores, cuya percepción del contraste suele estar reducida.
- Las personas con discapacidad cognitiva, a quienes les ayudan estilos de enlace claros y conocidos.

## Cómo corregirlo

1. Subraye los enlaces que aparecen dentro del texto corrido. Es la señal más sencilla y la que más se entiende.
2. Si el diseño debe evitar los subrayados, use otra diferencia visible que no dependa del color, como la negrita junto con un contraste de 3:1 con el texto, además de un subrayado o un contorno al pasar el puntero y al recibir el foco.
3. No elimine el subrayado con `text-decoration: none` sin poner otra señal en su lugar.
4. Revise también los colores de los enlaces visitados; necesitan el mismo tratamiento.
5. Los enlaces independientes, como los menús de navegación o los botones, no están cubiertos por esta regla, ya que su posición ya indica que son interactivos.

## Ejemplos

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
