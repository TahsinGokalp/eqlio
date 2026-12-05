---
title: Usar solo valores de rol ARIA válidos
criteria: 4.1.2
---

## Qué significa

Un elemento tiene un atributo `role` cuyo valor no es un rol ARIA real y utilizable. Puede ser una errata (`navgation`), un valor inventado (`nav`, `card`, `tooltip-trigger`) o un rol abstracto. Los roles abstractos como `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` y `composite` solo existen para organizar la especificación; los autores no deben ponerlos en los elementos.

Los navegadores ignoran los valores de rol que no reconocen. Si ninguno de los valores del atributo es válido, el elemento vuelve a su rol nativo, o a ningún rol con sentido en el caso de un `<div>` o un `<span>`. Probablemente el autor quería una región (landmark), un componente o una estructura distinta, y los usuarios de tecnología de apoyo nunca la reciben.

La comprobación confirma que cada valor de rol es un rol válido y no abstracto. No puede saber si el rol que usted elige es el adecuado para el elemento, así que eso sigue requiriendo criterio.

## A quién afecta

- Los usuarios de lector de pantalla, que pierden regiones para navegar u oyen controles sin el rol previsto.
- Los usuarios de línea braille, que reciben la misma información ausente.
- Los usuarios de control por voz, cuyos comandos dependen de saber qué tipo de control es un elemento.

## Cómo corregirlo

1. Compruebe la ortografía con la lista de roles de la especificación ARIA. Los valores de rol se escriben en minúsculas.
2. Sustituya los valores inventados o abstractos por el rol concreto que necesita, como `navigation`, `button` o `tabpanel`.
3. Mejor aún, use el elemento nativo que ya tiene ese rol: `<nav>`, `<button>`, `<main>`, `<header>`, etc.
4. Si el valor solo era un punto de enganche para estilos o scripts, páselo a una clase o a un atributo de datos.
5. Si indica varios roles como alternativas, asegúrese de que al menos el primero es válido y está ampliamente admitido.

## Ejemplos

```html incorrect
<div role="nav">
  <a href="/">Inicio</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Comentario"></div>
```

```html correct
<nav>
  <a href="/">Inicio</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Comentario"></div>
```
