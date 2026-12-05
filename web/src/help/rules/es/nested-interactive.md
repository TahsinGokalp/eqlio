---
title: No poner un control dentro de otro control
criteria: 4.1.2
---

## Qué significa

Un elemento interactivo, como un botón, contiene otro elemento que puede recibir el foco del teclado, como un enlace, un campo de formulario o algo con `tabindex`. Algunos roles, como `button`, `checkbox`, `tab`, `switch` e `img`, tratan su contenido como texto simple. La tecnología de apoyo los lee como una sola cosa, así que el control interior queda oculto para ella.

El resultado es una parada del foco que un lector de pantalla anuncia sin nombre o con uno confuso, o un control al que no se puede llegar o que no se puede usar en absoluto. Hacer clic también puede activar los dos controles a la vez, así que el resultado es difícil de prever.

## A quién afecta

- Los usuarios de lectores de pantalla, que pueden oír un control sin nombre o no oír en absoluto el control interior.
- Los usuarios de teclado, que se encuentran con paradas de tabulación adicionales o inesperadas.
- Los usuarios del control por voz, que no pueden dirigirse al control interior por su nombre.
- Las personas que usan pulsadores, que tienen que pasar por cada parada del foco.

## Cómo corregirlo

1. Localice el control exterior y el elemento enfocable que contiene.
2. Saque el control interior para que los dos queden uno al lado del otro, cada uno con su propio nombre.
3. Si toda la zona debe funcionar como un solo control, mantenga un control y convierta el elemento interior en contenido simple (por ejemplo, sustituya un enlace anidado por texto).
4. Si el elemento interior solo necesita que se pueda hacer clic en él con el ratón, elimine su `tabindex` y gestione el clic en el control exterior.
5. En una tarjeta que es un enlace pero que también contiene botones, haga que solo el encabezado sea un enlace y deje los demás controles junto a él.

La comprobación encuentra el anidamiento en el marcado. Una persona tiene que decidir aún cuál de los dos controles necesita realmente el diseño.

## Ejemplos

```html incorrect
<button type="button">
  Descargar informe
  <a href="/help/reports">¿Qué es esto?</a>
</button>
```

```html correct
<button type="button">Descargar informe</button>
<a href="/help/reports">¿Qué es esto?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Acepto las <a href="/terms">condiciones</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Acepto las condiciones</label>
<a href="/terms">Leer las condiciones</a>
```
