---
title: Usar solo valores permitidos en los atributos ARIA
criteria: 4.1.2
---

## Qué significa

Un atributo ARIA de este elemento tiene un valor que la especificación ARIA no permite. Cada atributo ARIA espera un tipo concreto de valor: `true` o `false`, una palabra de una lista fija, un número o el `id` de otro elemento. Cuando el valor no encaja, los navegadores pueden ignorar el atributo o recurrir a un valor predeterminado, así que la tecnología de apoyo recibe información incorrecta o ninguna información.

Las causas típicas son una errata (`aria-expanded="ture"`), una palabra de la lista equivocada (`aria-live="on"`) o una referencia a un `id` que no está en la página (`aria-controls="menu-1"` cuando el menú tiene otro `id`).

La comprobación automática puede comparar un valor con lo que permite la especificación y buscar los valores `id` a los que se hace referencia. No puede saber si un valor válido coincide con lo que el control hace realmente, como `aria-expanded="false"` en un menú que está abierto; pruébelo con tecnología de apoyo.

## A quién afecta

- Los usuarios de lector de pantalla, que pueden oír un estado incorrecto, como un menú contraído comunicado como expandido, o ningún estado.
- Los usuarios de líneas braille y de otras tecnologías de apoyo que leen las mismas propiedades.
- Los usuarios de control por voz, cuando una referencia rota elimina el nombre que dirían.

## Cómo corregirlo

1. Compare el atributo señalado con los valores que admite. Los estados booleanos admiten `true` o `false`; los atributos de tokens como `aria-live` solo admiten las palabras de su lista (`off`, `polite`, `assertive`).
2. Corrija la ortografía y las mayúsculas. Los valores se escriben en minúsculas.
3. En los atributos que hacen referencia a otros elementos (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`), asegúrese de que cada `id` indicado existe en la página. Separe varios valores `id` con espacios, no con comas.
4. Si el valor lo establece un script, asegúrese de que el script nunca escribe una cadena vacía, `undefined` ni `null`.
5. Elimine por completo un atributo ARIA en lugar de dejarlo con un valor provisional.

## Ejemplos

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menú</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 artículos en el carrito</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menú</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 artículos en el carrito</div>
```
