---
title: Poner el tipo de elementos adecuado dentro de los componentes compuestos y las listas
criteria: 1.3.1
---

## Qué significa

Un elemento tiene un `role` que espera determinados roles en sus hijos, pero su contenido no coincide. Algunos roles solo tienen sentido como contenedores de elementos concretos: un `list` contiene elementos `listitem`, un `listbox` contiene elementos `option`, un `tablist` contiene elementos `tab`, un `menu` contiene elementos de menú, un `tree` contiene elementos `treeitem`, y un `table` o un `grid` contiene filas. Aquí el contenedor no tiene los elementos esperados, o contiene directamente elementos con otros roles.

La tecnología de apoyo usa esta estructura para decir cuántos elementos hay, cuál está seleccionado y cómo moverse entre ellos. Cuando está rota, un lector de pantalla puede anunciar "lista, 0 elementos" o no encontrar las opciones en absoluto, o puede que no funcione el comportamiento con teclado que los usuarios esperan.

La comprobación examina los roles del código. No puede saber si los elementos que un script añada más tarde llenarán el contenedor correctamente, así que pruebe el componente en cada estado.

## A quién afecta

- Los usuarios de lector de pantalla, que pierden el número de elementos, las posiciones y la información de selección.
- Los usuarios de línea braille, por el mismo motivo.
- Los usuarios de teclado de tecnologías de apoyo que dependen de la estructura para moverse entre los elementos.

## Cómo corregirlo

1. Averigüe qué roles de hijos exige el rol del contenedor y dé ese rol a cada elemento, como `role="option"` dentro de un `listbox`.
2. Quite cualquier elemento entre el contenedor y sus elementos que añada un rol propio. Un caso frecuente es un `<li>` dentro de `role="tablist"`: el `<li>` conserva su rol de elemento de lista, así que márquelo con `role="none"` o reestructure el código.
3. Saque del contenedor los encabezados, botones y demás contenido no relacionado.
4. Si el contenedor está vacío a propósito mientras se carga el contenido, considere añadir `aria-busy="true"` y llenarlo antes de mostrarlo.
5. Si el elemento no se comporta realmente como ese componente, quite el rol y use HTML simple.

## Ejemplos

```html incorrect
<div role="listbox" tabindex="0" aria-label="Talla">
  <div>Pequeña</div>
  <div>Mediana</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Talla">
  <div role="option" aria-selected="true">Pequeña</div>
  <div role="option" aria-selected="false">Mediana</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Resumen</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Resumen</button></li>
</ul>
```
