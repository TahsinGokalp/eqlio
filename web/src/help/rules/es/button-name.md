---
title: Dar un nombre accesible a cada botón
criteria: 4.1.2
---

## Qué significa

Un elemento `<button>`, o un elemento con `role="button"`, no tiene nombre accesible. La tecnología de apoyo lo anuncia solo como "botón", así que las personas no pueden saber qué hace antes de pulsarlo.

Es frecuente en los botones con icono: una "X" de cierre dibujada con un SVG, un icono de menú de hamburguesa o un botón cuyo único contenido es una imagen sin texto `alt`. También ocurre cuando la etiqueta existe pero está oculta con `aria-hidden="true"` o `display: none`.

La comprobación automática encuentra los botones que no tienen ningún nombre. No puede juzgar si un nombre tiene sentido; "Clic", "Botón" o "Icono" pasan la comprobación pero no dicen nada a los usuarios. Lea usted mismo los nombres.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen "botón" sin ninguna pista sobre su acción.
- Los usuarios de control por voz, que necesitan un nombre que decir para pulsar el botón.
- Las personas que usan la lista de controles del navegador para moverse por una página, donde los botones sin nombre parecen idénticos.

## Cómo corregirlo

1. Ponga texto visible dentro del botón siempre que pueda. Ayuda a todo el mundo, no solo a los usuarios de tecnología de apoyo.
2. Para un botón que solo tiene un icono, añada `aria-label` con la acción ("Cerrar", "Abrir menú"), o incluya texto oculto visualmente, y ponga `aria-hidden="true"` en el icono decorativo.
3. Si el botón contiene un `<img>`, dé a la imagen un `alt` que describa la acción.
4. Para `<input type="button">` o `<input type="submit">`, establezca el atributo `value`.
5. Nombre la acción, no el icono: "Buscar", no "Lupa".
6. Cuando varios botones hacen cosas parecidas, haga que cada nombre sea distinto, por ejemplo "Eliminar taza azul" en lugar de cinco botones "Eliminar".

## Ejemplos

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Cerrar"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Buscar"></button>
```
