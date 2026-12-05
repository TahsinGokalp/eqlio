---
title: Mostrar dónde está el foco del teclado
criteria: 2.4.7
---

## Qué significa

Cuando alguien pulsa Tab, el elemento que recibe el foco debe cambiar de forma visible, para que la persona vea dónde está en la página. Durante el análisis, un navegador real recorre la página pulsando Tab. En cada parada compara el elemento y la zona que lo rodea (8 píxeles por cada lado) con y sin foco.

La comprobación informa de un fallo cuando no cambia nada en la pantalla, normalmente porque la página elimina el contorno del navegador con `outline: none` y no pone nada en su lugar. Marca un elemento para revisión cuando el cambio es muy pequeño, o cuando el foco llega a un elemento que está fuera de la pantalla o no tiene tamaño, como los enlaces de un menú cerrado que solo se ha desplazado fuera de la vista.

La comprobación puede saber que algo ha cambiado, no si el cambio es fácil de percibir. Una línea fina y pálida puede superar la comprobación y aun así ser difícil de ver. Revise usted mismo los elementos señalados y recorra la página con Tab para ver adónde va el foco.

## A quién afecta

- Los usuarios de teclado, que no pueden saber qué enlace o botón están a punto de activar.
- Las personas con baja visión o con dificultades de atención, que necesitan un indicador de foco claro e intenso para no perder el hilo.
- Las personas que usan pulsadores o control por voz junto con el teclado.

## Cómo corregirlo

1. Dé a cada elemento enfocable un estilo de foco visible, por ejemplo con `:focus-visible`.
2. Use un contorno con cierta separación respecto al elemento, en un color con suficiente contraste tanto con el elemento como con el fondo.
3. No establezca nunca `outline: none` ni `outline: 0` sin un sustituto que sea al menos igual de fácil de ver.
4. Oculte los enlaces de los menús y paneles cerrados con `display: none`, `visibility: hidden` o el atributo `inert`, para que el foco no llegue a algo que no se puede ver.
5. Recorra la página con Tab y compruebe que siempre puede ver dónde está el foco.

## Ejemplos

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Productos</a>
  <a href="/contact">Contacto</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Productos</a>
  <a href="/contact">Contacto</a>
</nav>
```
