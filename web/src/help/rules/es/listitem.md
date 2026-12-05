---
title: Colocar los elementos de lista dentro de una lista
criteria: 1.3.1
---

## Qué significa

Un elemento `<li>` no está dentro de un elemento `<ul>`, `<ol>` o `<menu>` (ni de un elemento con `role="list"`). Un elemento de lista solo tiene significado como parte de una lista. Por sí solo, los navegadores pueden seguir dibujando una viñeta, pero la tecnología de apoyo no sabe a qué lista pertenece, cuántos elementos hay ni dónde empieza y termina la lista.

Esto suele ocurrir cuando los elementos de lista se reparten entre componentes, cuando un `<div>` envolvente sustituye al elemento de lista, o cuando se cambia con ARIA el rol de la lista contenedora, por ejemplo `<ul role="navigation">`.

La comprobación verifica el elemento padre. No puede saber si un conjunto de elementos está agrupado como sugiere el diseño visual, así que una persona debe mirar cómo se presentan los elementos.

## A quién afecta

- Los usuarios de lectores de pantalla, que de otro modo oirían "lista, 4 elementos" y podrían pasar de un elemento a otro.
- Los usuarios de líneas braille, cuya salida depende de la estructura de lista.
- Las personas que usan modos de lectura o sus propias hojas de estilos, que dependen de un marcado correcto para disponer el contenido.

## Cómo corregirlo

1. Envuelva los elementos `<li>` en un `<ul>` (para elementos sin orden) o en un `<ol>` (cuando el orden importa).
2. Si un componente genera elementos `<li>` sueltos, asegúrese de que el componente padre genere el elemento de lista que los rodea.
3. No sustituya el rol de la lista contenedora. Si necesita una región (landmark) de navegación, envuelva la lista en un elemento `<nav>` en lugar de dar a la lista `role="navigation"`.
4. Si el elemento no forma parte de ninguna lista, sustituya el `<li>` por un elemento más adecuado, como un `<p>` o un `<div>`.
5. Si elimina las viñetas con CSS, mantenga el marcado de lista; algunos navegadores pierden la semántica de lista cuando se establece `list-style: none`, así que añadir `role="list"` al `<ul>` puede ayudar.

## Ejemplos

```html incorrect
<div class="menu">
  <li><a href="/">Inicio</a></li>
  <li><a href="/contact">Contacto</a></li>
</div>
```

```html correct
<nav aria-label="Principal">
  <ul class="menu">
    <li><a href="/">Inicio</a></li>
    <li><a href="/contact">Contacto</a></li>
  </ul>
</nav>
```
