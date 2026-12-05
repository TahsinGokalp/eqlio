---
title: Dar a los botones de imagen un texto alternativo que diga lo que hacen
criteria: 1.1.1, 4.1.2
---

## Qué significa

Un `<input type="image">` no tiene alternativa textual. Este tipo de input es un botón de envío dibujado con una imagen, así que la imagen es la única etiqueta que tiene. Sin un atributo `alt` (o un `aria-label` o `aria-labelledby`), la tecnología de apoyo no tiene nada que anunciar salvo "botón", o lee en voz alta el nombre del archivo de la imagen.

Como la imagen actúa como un botón, su texto alternativo debe describir la acción, no la imagen. Un icono de lupa debe anunciarse como "Buscar", no como "Lupa".

La comprobación puede encontrar una alternativa que falta o está vacía. No puede juzgar si el texto corresponde a lo que el botón hace realmente, así que una persona debe revisarlo.

## A quién afecta

- Las personas ciegas y con baja visión que usan un lector de pantalla o una línea braille.
- Los usuarios del control por voz, que necesitan un nombre que decir para activar el botón.
- Las personas que navegan con las imágenes desactivadas, o cuyas imágenes no se cargan, que de otro modo verían un control vacío.
- Las personas con discapacidad cognitiva, a quienes les ayuda una palabra de acción clara.

## Cómo corregirlo

1. Añada un atributo `alt` a cada `<input type="image">`.
2. Escriba la acción que realiza el botón: "Buscar", "Iniciar sesión", "Ir al pago".
3. Si la imagen contiene texto, incluya ese texto en `alt`.
4. No use `alt=""`. A diferencia de una imagen decorativa, un botón de imagen siempre necesita un nombre, porque es un control.
5. Considere usar un `<button type="submit">` con un `<img>` o un SVG en línea dentro; es más fácil de diseñar y de etiquetar.

## Ejemplos

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Términos de búsqueda">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Términos de búsqueda">
  <input type="image" src="/icons/magnifier.svg" alt="Buscar">
</form>
```
