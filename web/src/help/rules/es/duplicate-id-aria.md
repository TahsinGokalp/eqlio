---
title: Usar valores id únicos en los elementos a los que hacen referencia las etiquetas y ARIA
criteria: 4.1.2
---

## Qué significa

Dos o más elementos de la página comparten el mismo `id`, y ese `id` lo usa un `<label for>` o un atributo ARIA como `aria-labelledby`, `aria-describedby` o `aria-controls`. Un `id` debe identificar exactamente un elemento. Cuando no es así, el navegador elige solo uno de ellos, normalmente el primero, y la referencia puede acabar en el elemento equivocado.

El resultado es un campo de formulario que recibe la etiqueta equivocada, un botón descrito por un mensaje que no tiene relación con él o un control que hace referencia al panel equivocado. En pantalla no parece haber nada mal, pero la tecnología de apoyo comunica a los usuarios algo distinto de lo que ven.

La comprobación automática encuentra los valores `id` repetidos a los que se hace referencia. No puede saber qué elemento debía ser el destino; tendrá que decidirlo a partir del contenido.

## A quién afecta

- Los usuarios de lector de pantalla, que pueden oír una etiqueta o una descripción que pertenece a otro campo.
- Los usuarios de control por voz, que pueden decir la etiqueta visible y descubrir que el nombre que el navegador tiene para el campo es distinto.
- Las personas que hacen clic en una etiqueta para llevar el foco a un campo o para marcarlo, cuando el clic va a otro campo.

## Cómo corregirlo

1. Busque en la página cada `id` señalado y localice todos los elementos que lo usan.
2. Dé a cada elemento su propio `id` y actualice los valores de `for`, `aria-labelledby`, `aria-describedby` o `aria-controls` que hacen referencia a él.
3. Cuando el mismo componente aparezca más de una vez, genere los valores `id` en el código (por ejemplo con un contador o con una función auxiliar del framework) en lugar de escribirlos a mano.
4. Compruebe que las copias ocultas, como una versión para móvil y otra para escritorio del mismo formulario, no reutilizan valores `id`.
5. Pruebe los campos corregidos con un lector de pantalla para confirmar que cada uno anuncia la etiqueta correcta.

## Ejemplos

```html incorrect
<label for="qty">Cantidad de tazas</label>
<input id="qty" type="number">
<label for="qty">Cantidad de platos</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Cantidad de tazas</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Cantidad de platos</label>
<input id="qty-plates" type="number">
```
