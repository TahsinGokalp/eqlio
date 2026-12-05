---
title: Dar una etiqueta de texto a los botones input
criteria: 4.1.2
---

## Qué significa

Un `<input>` de tipo `button`, `submit` o `reset` no tiene nombre accesible. En estos botones, la etiqueta visible procede del atributo `value`. Un input `type="button"` sin `value`, o con uno vacío, aparece como un botón en blanco, y la tecnología de apoyo anuncia solo "botón", sin nada que diga lo que hace.

Los inputs de envío y de restablecimiento reciben del navegador una etiqueta predeterminada ("Enviar", "Restablecer") cuando falta `value`, así que normalmente superan la comprobación. La regla los señala igualmente cuando se indica explícitamente `value=""`, lo que elimina esa etiqueta predeterminada.

La comprobación puede saber si existe un nombre. No puede saber si "Ir" o "Aceptar" es suficientemente claro en su contexto; una persona debe leer la etiqueta junto al formulario al que pertenece.

## A quién afecta

- Los usuarios de lectores de pantalla, que oyen "botón" sin ninguna pista de lo que hará.
- Los usuarios del control por voz, que necesitan un nombre que decir para pulsar el botón.
- Los usuarios que ven la pantalla, que ven un control vacío o poco claro cuando falta el `value`.
- Las personas con discapacidad cognitiva, que dependen de etiquetas claras y específicas.

## Cómo corregirlo

1. Añada un atributo `value` que diga lo que hace el botón: `value="Buscar"`, `value="Añadir al carrito"`.
2. Prefiera un verbo específico a uno genérico; "Enviar mensaje" es más claro que "Enviar".
3. Si necesita un icono o un contenido más complejo, use en su lugar un elemento `<button>`, que puede contener texto e imágenes.
4. Use `aria-label` solo cuando no haya forma de dar al botón un texto visible, y manténgalo coherente con el icono que se muestre.
5. Elimine `value=""` de los inputs de envío y de restablecimiento, salvo que lo sustituya por un texto real.
6. Evite `type="reset"` siempre que pueda; es fácil pulsarlo por error y borra lo que el usuario ha introducido.

## Ejemplos

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Aplicar filtros" onclick="applyFilters()">
<input type="submit" value="Enviar mensaje">
```
