---
title: Dar texto legible a cada información sobre herramientas
criteria: 4.1.2
---

## Qué significa

Un elemento con `role="tooltip"` no tiene nombre accesible. Una información sobre herramientas (tooltip) solo existe para contener un texto breve, así que, cuando está vacía o su contenido está oculto a la tecnología de apoyo, la información adicional que debía dar nunca llega a los usuarios de lector de pantalla.

Las informaciones sobre herramientas suelen rellenarse mediante un script justo antes de aparecer, o contienen solo un icono. Si la comprobación se ejecuta mientras la información sobre herramientas está vacía, o si el texto está en algún lugar al que la tecnología de apoyo no llega, se informa de este problema.

La comprobación puede saber que la información sobre herramientas no tiene nombre. No puede saber si el control que la abre hace realmente referencia a ella, ni si el texto es útil; revíselo a mano.

## A quién afecta

- Los usuarios de lector de pantalla, que se pierden pistas, atajos de teclado o instrucciones de campos que los usuarios que ven obtienen al pasar el ratón por encima.
- Los usuarios de teclado que dependen de la tecnología de apoyo para leer la información sobre herramientas cuando un control recibe el foco.
- Las personas con discapacidad cognitiva, que se benefician de la explicación adicional cuando es a la vez visible y anunciada.

## Cómo corregirlo

1. Ponga el texto dentro del elemento con `role="tooltip"`. El contenido de texto simple es la fuente de nombre más fiable.
2. Si la información sobre herramientas debe ser visualmente compacta, puede usar `aria-label` o `aria-labelledby`, pero el contenido de texto simple suele ser mejor.
3. No ponga `aria-hidden="true"` en la información sobre herramientas ni en su texto.
4. Vincule la información sobre herramientas al control que describe con `aria-describedby` en ese control, haciendo referencia al `id` de la información sobre herramientas. De lo contrario, el texto tiene nombre pero nunca se anuncia en el momento oportuno.
5. Si su script rellena la información sobre herramientas más tarde, asegúrese de que nunca se quede vacía en la página; elimínela o mantenga el texto.
6. Limite las informaciones sobre herramientas a pistas breves y no esenciales. La información que las personas necesitan para completar una tarea debe estar en la propia página.

## Ejemplos

```html incorrect
<button aria-describedby="tip-save">Guardar</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Guardar</button>
<div role="tooltip" id="tip-save">Guarda un borrador. Pulse Ctrl+S para guardar en cualquier momento.</div>
```
