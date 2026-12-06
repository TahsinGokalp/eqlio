---
title: Hacer que los elementos clicables se puedan alcanzar con el teclado
criteria: 2.1.1
---

## Qué significa

Todo lo que se puede hacer con un ratón también debe poder hacerse con el teclado. Un `<div>` o un `<span>` que reacciona a los clics parece un botón, pero el navegador no deja que el foco del teclado llegue a él, así que los usuarios de teclado no pueden usarlo.

La comprobación marca para revisión los elementos que parecen clicables, porque tienen un cursor de puntero o un atributo `onclick`, pero no pueden recibir el foco del teclado ni contienen nada que pueda recibirlo. Nunca informa de un fallo: un cursor de puntero por sí solo no demuestra que el elemento haga algo, y la misma acción puede estar disponible de otra forma.

Los controladores de clic añadidos con scripts no se pueden ver desde la página, así que la comprobación puede pasar por alto elementos. Pruebe la página con el teclado para encontrarlos.

## A quién afecta

- Los usuarios de teclado, que no pueden llegar al control ni activarlo.
- Las personas que usan pulsadores u otros medios de entrada similares al teclado.
- Los usuarios de lectores de pantalla, a quienes no se les indica que el elemento es un control.
- Los usuarios del control por voz, que pueden no ser capaces de nombrar el elemento.

## Cómo corregirlo

1. Use un `<button>` para las acciones y un `<a href>` para los enlaces. Pueden recibir el foco y funcionan con Intro y Espacio sin código adicional.
2. Si tiene que construir un control personalizado, dele `tabindex="0"`, un `role` adecuado (como `role="button"`) y la gestión de las teclas Intro y Espacio.
3. Dé al control un indicador de foco visible y un nombre accesible.
4. Quite el cursor de puntero de los elementos que no hacen nada al hacer clic en ellos.

## Ejemplos

```html incorrect
<div class="add-to-cart" onclick="addToCart()">Añadir al carrito</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">Añadir al carrito</button>
```
