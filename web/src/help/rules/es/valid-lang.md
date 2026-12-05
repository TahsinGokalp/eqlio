---
title: Usar códigos de idioma válidos para las partes de la página
criteria: 3.1.2
---

## Qué significa

Un elemento dentro de la página tiene un atributo `lang` cuyo valor no es un código de idioma reconocido, como `lang="english"`, `lang="fr_FR"` o un código inventado. El atributo `lang` indica a los programas en qué idioma está un fragmento.

Los lectores de pantalla lo usan para cambiar a la voz y la pronunciación correctas. Con un código no válido siguen leyendo en el idioma principal de la página, así que una cita en francés leída con las reglas del español puede resultar difícil o imposible de entender. Los navegadores también usan el idioma para la división de palabras, la revisión ortográfica y la traducción.

## A quién afecta

- Los usuarios de lectores de pantalla, que oyen mal pronunciados los fragmentos en otros idiomas.
- Los usuarios de braille, cuya línea braille puede usar reglas de contracción equivocadas.
- Las personas que usan herramientas de traducción o funciones de texto a voz.
- Las personas que dependen de una división de palabras y una elección de fuente correctas para leer bien.

## Cómo corregirlo

1. Sustituya el valor por una etiqueta de idioma válida: un código de idioma de dos o tres letras, como `fr`, `de` o `tr`.
2. Si necesita una región, añádala después de un guion, como `en-GB` o `pt-BR`. Use un guion, no un guion bajo.
3. Elimine los atributos `lang` vacíos o sin sentido en lugar de adivinar.
4. Marque solo los fragmentos que realmente estén en otro idioma. Los nombres y las palabras que se han incorporado al idioma principal no suelen necesitar su propio `lang`.
5. Asegúrese de que el elemento `<html>` también tenga un `lang` válido; eso lo comprueba otra regla.

La comprobación confirma que el código es válido. No puede saber si corresponde al idioma real del texto, así que una persona debe comprobarlo.

## Ejemplos

```html incorrect
<p>Como dicen en Londres, <span lang="english">practice makes perfect</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>Como dicen en Londres, <span lang="en">practice makes perfect</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
