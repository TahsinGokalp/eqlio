---
title: Dar una alternativa textual a cada imagen
criteria: 1.1.1
---

## Qué significa

Un elemento `<img>` no tiene una alternativa textual que la tecnología de apoyo pueda leer: no tiene atributo `alt`, ni tampoco `aria-label`, `aria-labelledby` o `title`. Sin ella, un lector de pantalla lee en su lugar el nombre del archivo, u omite la imagen y deja un hueco que el usuario no puede ver.

Cada imagen requiere una decisión. Si transmite información, la alternativa dice cuál es esa información. Si es solo decorativa, un `alt=""` vacío indica a la tecnología de apoyo que la omita.

## A quién afecta

- Las personas ciegas y con baja visión que usan un lector de pantalla o una línea braille.
- Las personas que navegan con las imágenes desactivadas, o con una conexión lenta en la que las imágenes no se cargan.
- Los usuarios del control por voz, que necesitan un nombre que decir cuando una imagen es un enlace o un botón.

## Cómo corregirlo

1. Añada un atributo `alt` a cada `<img>`.
2. Para una imagen informativa, describa su propósito con una frase breve, no su aspecto: "Logotipo de la empresa" es menos útil que el nombre de la empresa.
3. Para una imagen dentro de un enlace o un botón sin otro texto, describa adónde lleva el enlace o qué hace el botón.
4. Para una imagen puramente decorativa, use `alt=""` (sin espacio entre las comillas), o pásela al CSS.
5. No empiece por "Imagen de" o "Foto de"; los lectores de pantalla ya anuncian que se trata de una imagen.
6. Si un gráfico o un diagrama necesita más de una frase, mantenga el `alt` breve y dé la descripción completa en el texto que lo acompaña.

## Ejemplos

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Panadería Northwind">
<a href="/cart"><img src="/icons/cart.svg" alt="Carrito de compra"></a>
<img src="/images/divider.png" alt="">
```
