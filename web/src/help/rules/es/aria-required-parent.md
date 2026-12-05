---
title: Colocar los elementos de un componente dentro del contenedor al que pertenecen
criteria: 1.3.1
---

## Qué significa

Un elemento tiene un `role` que solo tiene sentido dentro de un tipo concreto de contenedor, pero no está dentro de uno. Por ejemplo, un `tab` debe estar en un `tablist`, un `option` en un `listbox` o en un `group` dentro de él, un `listitem` en un `list`, un `menuitem` en un `menu` o un `menubar`, un `treeitem` en un `tree`, y un `row` en un `table`, `grid`, `treegrid` o `rowgroup`.

El elemento y su contenedor funcionan como una unidad. La tecnología de apoyo usa el contenedor para comunicar cuántos elementos hay, en qué posición del conjunto está el actual y qué teclas permiten moverse entre ellos. Un elemento huérfano puede anunciarse sin ese contexto, con un rol incorrecto o no como un elemento interactivo en absoluto.

La comprobación busca el contenedor necesario entre los antecesores del elemento. No puede saber si el componente en su conjunto se comporta como prometen sus roles, así que siguen siendo necesarias las pruebas con teclado y con lector de pantalla.

## A quién afecta

- Los usuarios de lector de pantalla, que se pierden posiciones como "pestaña 2 de 4" y quizá no reconozcan los elementos como parte de un mismo control.
- Los usuarios de línea braille, por el mismo motivo.
- Los usuarios de teclado, cuando el comportamiento esperado de las teclas de flecha depende del contenedor.

## Cómo corregirlo

1. Envuelva los elementos en un elemento con el rol de contenedor necesario, como `role="tablist"` alrededor de un conjunto de pestañas.
2. Busque elementos intermedios que añadan su propio rol, como un `<ul>` o un `<li>`, y quite el rol o márquelos con `role="none"` para que la relación no se rompa.
3. Si los elementos se generan en un componente distinto del de su contenedor, asegúrese de que el código final los sigue anidando correctamente.
4. Si el elemento no forma parte realmente de un componente así, quite su rol y use HTML simple.
5. Dé un nombre al contenedor, por ejemplo con `aria-label`, cuando haya más de un componente similar en la página.

## Ejemplos

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Resumen</button>
  <button role="tab" aria-selected="false">Opiniones</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Detalles del producto">
  <button role="tab" aria-selected="true">Resumen</button>
  <button role="tab" aria-selected="false">Opiniones</button>
</div>
```
