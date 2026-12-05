---
title: No usar atributos ARIA prohibidos para el elemento
criteria: 4.1.2
---

## Qué significa

Un elemento usa un atributo ARIA que está prohibido expresamente para su rol. El caso más frecuente es un nombre, `aria-label` o `aria-labelledby`, en un elemento que no puede tenerlo. Esto incluye los elementos `<div>` y `<span>` simples sin rol (su rol es `generic`), los elementos con `role="presentation"` o `role="none"`, y roles de nivel de texto como `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` y `caption`.

Los navegadores y los lectores de pantalla tratan estos atributos de forma desigual. Algunos ignoran la etiqueta, de modo que el texto nunca llega al usuario; otros la leen en lugar del contenido, de modo que se pierde el texto visible. En ambos casos, el autor no puede fiarse de lo que se oye.

La comprobación encuentra el atributo prohibido. No puede saber qué pretendía el autor con él, así que tendrá que decidir cómo expresar esa información de forma adecuada.

## A quién afecta

- Los usuarios de lector de pantalla, que pueden perderse la etiqueta o el contenido al que sustituyó, según su software.
- Los usuarios de línea braille, que se encuentran con la misma falta de coherencia.
- Los usuarios de control por voz, que no pueden fiarse de la etiqueta para señalar el elemento.

## Cómo corregirlo

1. Pregúntese para qué servía la etiqueta. Si añade información que los usuarios que ven obtienen de un icono o un símbolo, ponga esa información en texto visible o en texto oculto visualmente dentro del elemento.
2. Si el elemento es en realidad una imagen hecha de texto o símbolos, como una valoración con estrellas, dele `role="img"` y mantenga el `aria-label`.
3. Si el elemento es en realidad interactivo, use un control adecuado como `<button>`, que sí puede tener nombre.
4. Si la etiqueta repite el texto visible, simplemente elimínela.
5. Para `role="none"` o `role="presentation"`, quite el rol o el atributo; un elemento no puede estar a la vez oculto para la semántica y tener nombre.

## Ejemplos

```html incorrect
<span aria-label="Valoración: 4 de 5">★★★★☆</span>
<p aria-label="Importante">El pago vence el primer día del mes.</p>
```

```html correct
<span role="img" aria-label="Valoración: 4 de 5">★★★★☆</span>
<p><strong>Importante:</strong> El pago vence el primer día del mes.</p>
```
