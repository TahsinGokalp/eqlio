---
title: Dar un nombre accesible a cada pestaña
criteria: 4.1.2
---

## Qué significa

Un elemento con `role="tab"` no tiene nombre accesible. Una pestaña es el control que se usa para cambiar de panel en un conjunto de pestañas, así que, cuando no tiene nombre, un lector de pantalla anuncia solo "pestaña, 2 de 4" y el usuario tiene que adivinar qué abre cada una.

Esto suele ocurrir cuando una pestaña solo muestra un icono, cuando su texto está oculto a la tecnología de apoyo o cuando `aria-labelledby` hace referencia a un `id` que no existe en la página.

La comprobación automática puede saber que falta un nombre. No puede saber si un nombre que sí encuentra es claro, así que compruebe que el nombre de cada pestaña coincide con el encabezado o el contenido del panel que controla.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen cada pestaña anunciada sin ninguna etiqueta y no pueden distinguir los paneles.
- Los usuarios de control por voz, que necesitan un nombre visible que puedan pronunciar para cambiar de pestaña.
- Las personas que usan líneas braille, que reciben el mismo anuncio vacío en forma de texto.

## Cómo corregirlo

1. Ponga texto visible dentro de cada elemento con `role="tab"`. Es la corrección más sencilla y robusta, y también ayuda a los usuarios que ven.
2. Si una pestaña solo muestra un icono, añada `aria-label` con un nombre corto, o incluya texto oculto visualmente dentro de la pestaña. Marque el propio icono con `aria-hidden="true"` para que no se lea dos veces.
3. Si usa `aria-labelledby`, asegúrese de que cada `id` que indica existe y contiene texto.
4. Mantenga los nombres de las pestañas cortos y distintos. Dos pestañas llamadas "Detalles" en el mismo conjunto confunden tanto como no tener nombres.
5. Asegúrese de que el texto visible y el nombre accesible coinciden, o al menos de que el nombre empieza por las palabras visibles, para que los usuarios de control por voz puedan decir lo que ven.
6. Ya que está, revise el resto del patrón de pestañas: las pestañas están dentro de un elemento con `role="tablist"`, y cada pestaña hace referencia a su panel con `aria-controls`.

## Ejemplos

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Resumen"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Ajustes</button>
</div>
```
