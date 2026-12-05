---
title: Dar una alternativa textual a las imágenes SVG
criteria: 1.1.1
---

## Qué significa

Un elemento `<svg>` tiene `role="img"` (o un rol de imagen similar) pero no tiene alternativa textual. No tiene ningún hijo `<title>`, ni `aria-label`, ni `aria-labelledby`. El rol indica a la tecnología de apoyo que trate el dibujo como una sola imagen, así que un lector de pantalla anuncia "imagen" sin nada que diga lo que muestra.

El SVG en línea se usa para logotipos, iconos, gráficos e ilustraciones. Si el dibujo transmite un significado, ese significado tiene que estar disponible como texto.

## A quién afecta

- Las personas ciegas y con baja visión que usan un lector de pantalla o una línea braille.
- Los usuarios del control por voz, cuando el SVG es el único contenido de un enlace o un botón.
- Las personas que usan herramientas que leen en voz alta el contenido de la página.

## Cómo corregirlo

1. Añada un `<title>` como primer hijo del `<svg>` con una descripción breve, o añada `aria-label` al `<svg>`.
2. Si un pie visible ya lo describe, haga que `aria-labelledby` apunte al `id` de ese pie.
3. Para un gráfico o un diagrama, mantenga breve el nombre y dé todos los detalles en un texto cercano o en una tabla.
4. Si el SVG es decorativo o repite un texto visible que tiene al lado, elimine `role="img"` y añada en su lugar `aria-hidden="true"`.
5. Dentro de un enlace o un botón, el nombre debe describir la acción, como "Buscar", no la forma, como "Lupa".

La comprobación puede saber si hay un nombre. No puede saber si el nombre corresponde a la imagen; una persona debe juzgarlo.

## Ejemplos

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Advertencia</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
