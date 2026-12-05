---
title: Dar a cada marco un nombre que describa su contenido
criteria: 4.1.2
---

## Qué significa

Un `<iframe>` o un `<frame>` no tiene nombre accesible. No tiene atributo `title`, o el `title` está vacío, y tampoco tiene `aria-label` ni `aria-labelledby`. Cuando un lector de pantalla llega al marco, solo puede anunciar "marco" o leer la dirección de la página incrustada, lo que rara vez es útil.

Los marcos suelen contener contenido importante: videos, mapas, formularios de pago, ventanas de chat, publicidad. Un nombre permite a las personas decidir si entran en el marco o lo saltan, y volver a encontrarlo en la lista de marcos de la página.

La comprobación puede saber si existe un nombre. No puede saber si el nombre tiene sentido; un `title` como "iframe" o "frame1" pasa la comprobación pero no ayuda a nadie, así que una persona debe leer los nombres.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen el nombre del marco cuando llegan a él o cuando enumeran los marcos de una página.
- Los usuarios de control por voz, que necesitan un nombre que decir cuando quieren ir al marco.
- Las personas que usan líneas braille, en las que un marco sin nombre aparece como un rol sin más.

## Cómo corregirlo

1. Añada un atributo `title` a cada `<iframe>` y `<frame>`.
2. Describa en pocas palabras qué contiene o qué hace el marco: "Mapa de ubicación de la tienda", "Formulario de pago con tarjeta", "Video de demostración del producto".
3. Evite las palabras genéricas usadas solas, como "iframe", "contenido incrustado" o "contenido".
4. Si el marco es decorativo o puramente técnico (por ejemplo, un marco de seguimiento oculto), ocúltelo a todo el mundo con `hidden` o `display: none` y no le dé contenido enfocable, en lugar de dejarlo sin nombre.
5. Si un encabezado visible ya describe el contenido incrustado, puede hacer referencia a él con `aria-labelledby` en lugar de repetir el texto en `title`.
6. Haga que el nombre sea único si hay varios marcos en la página.

## Ejemplos

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Mapa con nuestra tienda en la calle del Puerto"></iframe>
```
