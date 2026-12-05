---
title: Hacer que el orden de tabulación siga el orden visual
criteria: 2.4.3
---

## Qué significa

Cuando alguien pulsa Tab, el foco debe recorrer la página en un orden que corresponda a su significado, normalmente el orden en que se lee el contenido. Si el foco salta de un lado a otro, las personas pierden el hilo y pueden pasar por alto partes de la página.

Durante el análisis, un navegador real recorre la página pulsando Tab. La comprobación nunca informa de un fallo, solo marca elementos para revisión: cuando el foco salta hacia arriba en la página más de media altura de pantalla, y cuando un elemento tiene un `tabindex` positivo. Las paradas en elementos fijos o adheridos, como una cabecera fija, no se tienen en cuenta para los saltos.

No todos los saltos son un problema: el foco puede volver con razón a una barra lateral, o pasar a la siguiente columna de un diseño. Una persona tiene que decidir si el orden sigue teniendo sentido, así que recorra usted mismo con Tab los lugares señalados.

## A quién afecta

- Los usuarios de teclado, que esperan que el foco se mueva en el orden de lectura.
- Los usuarios de magnificadores de pantalla, que solo ven una parte de la pantalla y pierden el hilo cuando el foco salta.
- Los usuarios de lectores de pantalla, para quienes el orden del código decide el orden en que se lee la página.
- Las personas con dificultades de atención o de memoria.

## Cómo corregirlo

1. Ponga los elementos en el código en el mismo orden en que aparecen en la pantalla.
2. No use un `tabindex` positivo (como `tabindex="1"`). Use `tabindex="0"` o ningún `tabindex`, y cambie en su lugar el orden del código.
3. Evite el CSS que cambia el orden visual de forma que cambie el significado, como `order`, `flex-direction: row-reverse` o el posicionamiento absoluto.
4. Recorra la página con Tab y compruebe que el orden tiene sentido.

## Ejemplos

```html incorrect
<form>
  <label for="name">Nombre</label>
  <input id="name" tabindex="2">
  <label for="email">Correo electrónico</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Enviar</button>
</form>
```

```html correct
<form>
  <label for="name">Nombre</label>
  <input id="name">
  <label for="email">Correo electrónico</label>
  <input id="email">
  <button>Enviar</button>
</form>
```
