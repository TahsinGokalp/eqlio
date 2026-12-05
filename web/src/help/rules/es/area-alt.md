---
title: Dar una alternativa textual a cada zona en la que se puede hacer clic de un mapa de imagen
criteria: 2.4.4, 4.1.2
---

## Qué significa

Un mapa de imagen divide una imagen en varias zonas en las que se puede hacer clic, cada una definida por un elemento `<area>` con un `href`. Al menos una de esas zonas no tiene ningún texto que la tecnología de apoyo pueda usar como nombre: no tiene atributo `alt`, o el `alt` está vacío, y no hay ningún `aria-label` ni `aria-labelledby` que cubra esa falta.

Cada `<area>` se comporta como un enlace. Cuando no tiene nombre, un lector de pantalla puede leer el nombre del archivo o la URL, o anunciar solo "enlace", y el usuario no puede saber adónde lleva. El `alt` del `<img>` principal no da nombre a las zonas; cada una necesita el suyo.

La comprobación puede encontrar una zona sin ningún nombre. No puede saber si el texto que usted escribió corresponde de verdad a la zona que describe, así que revise las alternativas comparándolas con la imagen.

## A quién afecta

- Los usuarios de lector de pantalla y de línea braille, que oyen cada zona como un enlace y dependen de su nombre para elegir una.
- Los usuarios de control por voz, que necesitan un nombre visible o que se pueda pronunciar para activar la zona correcta.
- Las personas que navegan con las imágenes desactivadas, que quizá solo vean el texto del enlace en lugar de la imagen.

## Cómo corregirlo

1. Localice cada `<area>` que tenga un `href` dentro del `<map>`.
2. Dé a cada uno un `alt` que diga adónde lleva el enlace o qué hace, como el nombre de la zona o de la página que abre.
3. Haga que cada nombre sea lo bastante distinto como para diferenciar las zonas cuando aparecen en una lista fuera de contexto.
4. Mantenga también el `alt` del `<img>`; debe describir la imagen en su conjunto, por ejemplo "Plano de las secciones de la tienda".
5. Si las zonas tienen formas sencillas, considere sustituir el mapa de imagen por enlaces normales colocados sobre la imagen, o por una simple lista de enlaces junto a ella. Suele ser más fácil de maquetar y de hacer funcionar en pantallas pequeñas.
6. Un `<area>` sin `href` no es un enlace y esta regla no lo comprueba.

## Ejemplos

```html incorrect
<img src="/images/floor-plan.png" alt="Plano de la tienda" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Plano de la tienda" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Sección de jardín">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Sección de cocina">
</map>
```
