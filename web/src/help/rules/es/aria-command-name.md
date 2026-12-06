---
title: Dar un nombre a los botones, enlaces y elementos de menú personalizados
criteria: 4.1.2
---

## Qué significa

Un elemento con `role="button"`, `role="link"` o `role="menuitem"` no tiene nombre accesible. Son controles personalizados creados con elementos como `<div>` o `<span>`. Como no son botones ni enlaces nativos, solo obtienen un nombre de su contenido de texto, de `aria-label`, de `aria-labelledby` o de `title`, y aquí ninguno de ellos aporta nada utilizable.

Una causa frecuente es un control que solo tiene un icono: el contenido visible es un SVG o un glifo de una fuente de iconos, así que no hay texto que la tecnología de apoyo pueda leer. Un lector de pantalla anuncia entonces solo "botón" o "enlace", y el usuario tiene que adivinar qué hace.

La comprobación puede encontrar un control sin nombre. No puede saber si un nombre que sí encuentra es claro y exacto, así que eso sigue necesitando una revisión humana.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen el rol sin ninguna indicación de lo que hace el control.
- Los usuarios de control por voz, que no pueden activar un control que no pueden nombrar.
- Las personas que usan la lista de enlaces y botones del navegador o de la tecnología de apoyo para moverse por una página.

## Cómo corregirlo

1. Siempre que sea posible, sustituya el control personalizado por un `<button>` o un `<a href>` nativos. Incluyen de serie el manejo con teclado y el rol correcto, aunque siguen necesitando un nombre.
2. Si el control tiene texto visible, asegúrese de que es texto real dentro del elemento y de que no está oculto a la tecnología de apoyo.
3. Para un control que solo tiene un icono, añada un `aria-label` que diga qué hace ("Cerrar", "Página siguiente"), o añada dentro texto oculto visualmente.
4. Si ya existe una etiqueta visible en otro lugar, haga referencia a ella con `aria-labelledby`.
5. Marque el propio icono decorativo con `aria-hidden="true"` para que no añada ruido.
6. Use como nombre la acción o el destino, no una descripción del icono: "Buscar", no "Lupa".

## Ejemplos

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Cerrar">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Ayuda</span>
```
