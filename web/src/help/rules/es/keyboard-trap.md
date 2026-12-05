---
title: Permitir que el foco del teclado salga de cualquier parte de la página
criteria: 2.1.2
---

## Qué significa

Los usuarios de teclado deben poder mover el foco hacia una parte de la página y volver a sacarlo solo con el teclado. Una trampa de teclado es un lugar donde el foco se queda atascado: Tab vuelve una y otra vez al mismo elemento, o da vueltas dentro del mismo grupo de elementos, y ninguna tecla lo saca de ahí. Los reproductores incrustados, los editores y los cuadros de diálogo mal construidos son causas habituales.

Durante el análisis, un navegador real recorre la página pulsando Tab y, cuando el foco deja de avanzar, prueba Escape. La comprobación informa de un fallo cuando Tab mantiene el foco en un elemento, o lo hace dar vueltas dentro de una parte de la página que no tiene ningún botón ni enlace, y Escape no lo libera. Marca esa parte para revisión cuando el foco da vueltas dentro de una parte que tiene botones o enlaces y Escape no lo libera, porque uno de ellos puede cerrarla, como el botón de cerrar de un cuadro de diálogo.

La comprobación solo usa Tab y Escape. Puede que de un componente se salga de otra forma documentada, y una persona tiene que decidir si esa forma es clara para los usuarios. Revise con el teclado las partes señaladas.

## A quién afecta

- Los usuarios de teclado, que no pueden llegar al resto de la página y pueden tener que volver a cargarla o desistir.
- Los usuarios de lectores de pantalla, que recorren la página con el teclado.
- Las personas que usan pulsadores u otros medios de entrada similares al teclado.

## Cómo corregirlo

1. Permita que Tab y Mayús+Tab saquen el foco de cualquier componente, incluidos los reproductores incrustados y los editores de texto.
2. Si un componente necesita Tab para sí mismo, indique a los usuarios antes de que entren cómo salir, y haga que esa forma funcione.
3. Los cuadros de diálogo que mantienen el foco dentro mientras están abiertos deben cerrarse con Escape y con un botón de cerrar visible.
4. Cuando se cierre un cuadro de diálogo, devuelva el foco al elemento que lo abrió.
5. Recorra toda la página con Tab y Mayús+Tab y compruebe que siempre puede seguir avanzando.

## Ejemplos

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Editar dirección</h2>
  …
  <button type="button" onclick="closeDialog()">Cerrar</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
