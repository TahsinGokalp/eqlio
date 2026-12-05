---
title: Usar un código de idioma válido en el elemento html
criteria: 3.1.1
---

## Qué significa

El elemento `<html>` tiene un atributo `lang`, pero su valor no es una etiqueta de idioma reconocible. Las causas frecuentes son el nombre completo de un idioma (`lang="english"`), un código de país usado como si fuera un idioma (`lang="uk"` para el inglés, que en realidad significa ucraniano), un guion bajo en lugar de un guion (`lang="en_US"`) o un valor provisional que quedó de una plantilla.

Los navegadores y los lectores de pantalla leen este valor para elegir una voz, unas reglas de pronunciación y unos diccionarios. Si no lo entienden, lo ignoran y recurren a un valor predeterminado, lo que tiene el mismo efecto que un atributo ausente. Un valor válido pero incorrecto, como `uk`, es peor: el texto se lee con las reglas de otro idioma.

La comprobación verifica que la subetiqueta del idioma principal es un código conocido. No puede saber si ese código coincide con el idioma del texto, así que una persona debe confirmar igualmente que el contenido y el valor concuerdan.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen la página con una voz o un acento equivocados.
- Las personas que usan herramientas de lectura en voz alta como apoyo a la lectura.
- Los usuarios de braille, cuya salida en braille depende de las tablas de idioma elegidas.
- Las personas que usan la traducción automática, que puede identificar mal el idioma de origen.

## Cómo corregirlo

1. Sustituya el valor por una etiqueta de idioma válida. La primera parte es un código de idioma de dos o tres letras: `en`, `tr`, `de`, `fr`, `ja`.
2. Si añade una región, sepárela con un guion, no con un guion bajo: `en-US`, `de-AT`, `pt-BR`.
3. No use códigos de país en lugar de códigos de idioma. Por ejemplo, use `sv` para el sueco (no `se`), `da` para el danés (no `dk`) y `en` para el inglés (no `uk` ni `gb`).
4. Si el valor procede de un ajuste del servidor o del framework, corríjalo en el origen para que todas las páginas reciban la etiqueta corregida.
5. Compruebe las mismas reglas en los atributos `lang` de otros elementos de la página.

## Ejemplos

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
