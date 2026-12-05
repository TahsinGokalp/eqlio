---
title: Hacer los controles suficientemente grandes, o dejar espacio a su alrededor
criteria: 2.5.8
---

## Qué significa

Los controles pequeños y muy juntos son fáciles de fallar y fáciles de pulsar por error. Un control debe medir al menos 24 por 24 píxeles CSS, o tener suficiente espacio a su alrededor: un círculo de 24 píxeles CSS centrado en él no debe tocar otro control ni el círculo de otro control pequeño.

La regla `target-size` del propio motor de reglas mide los controles enfocables, como enlaces y botones. Esta comprobación mide los elementos en los que se puede hacer clic que el motor no evalúa, como los elementos con un controlador de clic o un cursor de puntero que no son enfocables, y le deja todos los elementos que el motor ha evaluado, así que ningún control se cuenta dos veces. No señala los enlaces dentro de una frase, cuyo tamaño fija la línea de texto, ni los controles con suficiente espacio a su alrededor.

Informa de un fallo en un control pequeño que tiene un rol, un controlador de clic o un `tabindex`. Deja para revisión un campo de formulario que dibuja el propio navegador (la excepción del agente de usuario del criterio de conformidad), un campo con una etiqueta en la que se puede hacer clic en su lugar, y un elemento que solo se reconoce como clicable por su cursor de puntero. Las demás excepciones, otro control en la misma página que hace lo mismo y es suficientemente grande, y un tamaño que es esencial, necesitan que una persona decida.

## A quién afecta

- Las personas con temblores o con destreza limitada.
- Las personas que usan una pantalla táctil, un puntero de cabeza u otros dispositivos señaladores.
- Cualquier persona que use un dispositivo en movimiento.

## Cómo corregirlo

1. Haga que los botones de icono y otros controles pequeños midan al menos 24 por 24 píxeles CSS, por ejemplo con `min-width`, `min-height` o relleno (padding).
2. Deje espacio entre los controles pequeños, para que sus círculos de 24 píxeles no se toquen.
3. Use elementos `button` y `a` reales en lugar de elementos `div` o `span` clicables; además funcionan con el teclado.
4. Haga que la etiqueta de una casilla de verificación o de un botón de opción forme parte de la zona clicable con un elemento `label`.

## Ejemplos

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
