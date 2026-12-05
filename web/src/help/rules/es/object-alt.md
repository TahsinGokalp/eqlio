---
title: Dar una alternativa textual a los objetos incrustados
criteria: 1.1.1
---

## Qué significa

Un elemento `<object>` no tiene alternativa textual. No tiene `aria-label`, `aria-labelledby` ni `title`, ni contenido alternativo legible entre sus etiquetas. Un lector de pantalla solo puede decir que hay algo incrustado, no qué es.

`<object>` se usa para incrustar cosas como PDF, imágenes, archivos SVG o contenido de complementos antiguos. Muestre lo que muestre, las personas que no pueden verlo, o cuyo navegador no puede mostrarlo, necesitan saber qué contiene y de qué otra forma pueden acceder a ello.

## A quién afecta

- Las personas ciegas y con baja visión que usan un lector de pantalla o una línea braille.
- Las personas cuyo navegador o dispositivo no puede mostrar el contenido incrustado.
- Los usuarios del control por voz, que necesitan un nombre para referirse al contenido.

## Cómo corregirlo

1. Dé al `<object>` un nombre breve con `aria-label`, o haga que `aria-labelledby` apunte a un encabezado o un pie visible.
2. Ponga contenido alternativo entre las etiquetas de apertura y de cierre, como una frase que describa el contenido y un enlace para descargarlo. Los navegadores lo muestran cuando no pueden mostrar el objeto.
3. Para un documento incrustado, enlácelo también directamente, para que las personas puedan abrirlo en la herramienta que les convenga.
4. Si el objeto es puramente decorativo, dele `role="presentation"` o `role="none"` para que se ignore; esto es poco frecuente.
5. Siempre que sea posible, use en su lugar un elemento más adecuado: `<img>` con `alt` para las imágenes, `<video>` para los videos.

La comprobación puede saber si existe un nombre o un texto alternativo. Una persona tiene que juzgar si realmente describe el contenido.

## Ejemplos

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Informe anual 2025">
  <p>Su navegador no puede mostrar este PDF.
    <a href="/reports/annual-2025.pdf">Descargar el informe anual 2025 (PDF, 2 MB)</a>.</p>
</object>
```
