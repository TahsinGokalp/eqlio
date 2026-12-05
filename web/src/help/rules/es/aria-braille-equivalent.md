---
title: Acompañar las etiquetas solo para braille de un equivalente de texto normal
criteria: 4.1.2
---

## Qué significa

Un elemento usa `aria-braillelabel` o `aria-brailleroledescription` sin el atributo normal al que debe acompañar. Estos atributos de braille permiten a los autores dar una versión más corta o con un formato especial de un nombre o de una descripción de rol para las líneas braille. Están pensados como un complemento, nunca como la única fuente de esa información.

Las parejas son:

- `aria-braillelabel` solo tiene sentido en un elemento que ya tiene un nombre accesible, procedente de su contenido, de un `<label>`, de `aria-label` o de `aria-labelledby`.
- `aria-brailleroledescription` solo tiene sentido junto con un `aria-roledescription`.

Cuando falta la versión normal, la salida de voz y la mayoría de las demás herramientas no tienen nada que anunciar, y las líneas braille que no admiten los atributos más recientes tampoco. Solo un pequeño grupo de usuarios recibiría el texto, y el control queda sin nombre para todos los demás.

## A quién afecta

- Los usuarios de lector de pantalla que escuchan con voz, que no reciben ningún nombre ni ninguna descripción de rol personalizada.
- Los usuarios de braille cuya línea braille o cuyo lector de pantalla aún no admite los atributos de braille.
- Los usuarios de control por voz, que necesitan un nombre que decir en voz alta.

## Cómo corregirlo

1. Para cada `aria-braillelabel`, asegúrese primero de que el elemento tiene un nombre accesible adecuado. Añada texto visible, un `<label>`, `aria-label` o `aria-labelledby`.
2. Para cada `aria-brailleroledescription`, añada un `aria-roledescription` con el texto completo.
3. Pregúntese si de verdad necesita el atributo de braille. En la mayoría de los casos el nombre normal funciona bien en braille, y la versión específica para braille debe reservarse para abreviaturas o símbolos reales que los usuarios de braille esperan.
4. Mantenga la versión de braille coherente en significado con la normal; debe ser una forma más corta, no una información distinta.
5. La comprobación confirma que existe un equivalente normal. No puede juzgar si el texto en braille es una abreviatura razonable, así que, si puede, pida que lo revise alguien que lea braille.

## Ejemplos

```html incorrect
<button type="button" aria-braillelabel="env">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="dia">Resultados trimestrales</article>
```

```html correct
<button type="button" aria-label="Enviar" aria-braillelabel="env">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="diapositiva" aria-brailleroledescription="dia">Resultados trimestrales</article>
```
