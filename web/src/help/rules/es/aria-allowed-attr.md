---
title: Usar solo atributos ARIA que correspondan al rol del elemento
criteria: 4.1.2
---

## Qué significa

Un elemento lleva un atributo `aria-*` que su rol no admite. Cada rol, tanto si procede del propio elemento HTML como de un atributo `role`, tiene un conjunto de estados y propiedades que tienen sentido para él. Un botón puede estar pulsado, una casilla de verificación puede estar marcada, una pestaña puede estar seleccionada, pero un botón no puede estar "marcado" y un encabezado no puede estar "expandido".

Cuando un atributo no corresponde al rol, los navegadores y la tecnología de apoyo suelen ignorarlo. El autor quería transmitir algo, como un estado activado/desactivado, pero el usuario nunca lo oye. En algunas combinaciones el resultado es peor: un lector de pantalla puede anunciar una mezcla confusa de estados que no coincide con lo que se ve en pantalla.

La comprobación compara cada atributo con la lista de atributos permitidos del rol. No puede saber qué pretendía usted, así que tendrá que decidir si lo incorrecto es el atributo o el rol.

## A quién afecta

- Los usuarios de lector de pantalla, que se pierden información de estado u oyen estados que no tienen sentido para el control.
- Los usuarios de línea braille, que reciben la misma información ausente o contradictoria.
- Los usuarios de control por voz y de pulsador, cuyas herramientas dependen de los roles y estados para describir y manejar los controles.

## Cómo corregirlo

1. Averigüe qué rol tiene el elemento. Sin atributo `role`, es el rol propio del elemento, por ejemplo `button` para `<button>`.
2. Decida qué quiere expresar. Si un botón de alternancia debe indicar "activado" o "desactivado", el atributo admitido es `aria-pressed`, no `aria-checked`.
3. Sustituya el atributo por el que el rol admite, o elimínelo si no hay nada que transmitir.
4. Si el componente se comporta realmente como otro control, cambie el rol (o mejor, el elemento) para que coincida, por ejemplo una casilla de verificación real en lugar de un botón con estado marcado.
5. Los atributos globales como `aria-label`, `aria-describedby` y `aria-hidden` están permitidos en la mayoría de los roles; esta regla suele referirse a atributos de estado.
6. Pruebe el resultado con un lector de pantalla para confirmar que el estado se anuncia y se actualiza cuando cambia.

## Ejemplos

```html incorrect
<button type="button" aria-checked="true">Negrita</button>
<h2 aria-expanded="false">Datos de envío</h2>
```

```html correct
<button type="button" aria-pressed="true">Negrita</button>
<h2><button type="button" aria-expanded="false">Datos de envío</button></h2>
```
