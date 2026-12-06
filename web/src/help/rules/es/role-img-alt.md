---
title: Dar un nombre a los elementos marcados como imágenes
criteria: 1.1.1
---

## Qué significa

Un elemento tiene `role="img"` pero no tiene alternativa textual: no tiene `aria-label`, ni `aria-labelledby`, ni `title`. El rol indica a la tecnología de apoyo que trate el elemento y todo lo que contiene como una sola imagen, así que cualquier texto o elemento hijo que contenga queda oculto. Sin un nombre, un lector de pantalla anuncia "imagen" y nada más.

Esto suele ocurrir con iconos dibujados con CSS, imágenes de fondo, valoraciones con estrellas, emojis y grupos de formas que juntas forman una sola imagen.

## A quién afecta

- Las personas ciegas y con baja visión que usan un lector de pantalla o una línea braille.
- Los usuarios del control por voz, que necesitan un nombre para referirse a la imagen.
- Las personas que usan herramientas que leen en voz alta el contenido de la página.

## Cómo corregirlo

1. Añada un `aria-label` con una descripción breve de lo que la imagen comunica al usuario, como "Valoración: 4 de 5".
2. Si un texto visible en la página ya la describe, use `aria-labelledby` con el `id` de ese texto.
3. Si el elemento es decorativo, elimine `role="img"` y ocúltelo con `aria-hidden="true"` en lugar de darle un nombre vacío.
4. Si el elemento es una imagen real, considere usar un elemento `<img>` con `alt` en lugar de un rol.
5. No dependa solo de `title`: no se muestra a los usuarios de teclado ni de pantallas táctiles, y algunos lectores de pantalla lo ignoran.

La comprobación puede saber si existe un nombre. No puede saber si el nombre dice lo que un usuario que ve aprendería de la imagen; una persona debe comprobarlo.

## Ejemplos

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Valoración: 4 de 5"></div>
<span role="img" aria-label="Celebración">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
