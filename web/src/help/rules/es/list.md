---
title: Poner directamente dentro de las listas solo elementos de lista
criteria: 1.3.1
---

## Qué significa

Un elemento `<ul>` u `<ol>` tiene un hijo directo que no es un `<li>`. Las listas solo pueden contener elementos `<li>`, además de los elementos `<script>` y `<template>`, que no se muestran. Cualquier otra cosa, como un `<div>`, un `<p>`, texto suelto o un `<li>` cuyo rol se ha cambiado con ARIA, rompe la estructura.

Los lectores de pantalla anuncian una lista con su número de elementos ("lista, 5 elementos") y permiten pasar de un elemento a otro. Cuando la estructura está rota, el recuento puede ser incorrecto, parte del contenido puede omitirse o leerse fuera de la lista, y el paso de un elemento a otro deja de funcionar como se espera.

La comprobación examina solo el marcado. No puede saber si el contenido debería ser una lista en primer lugar, así que una persona debe confirmar que la estructura de lista corresponde a lo que se muestra.

## A quién afecta

- Los usuarios de lectores de pantalla, que dependen de los anuncios de lista y del recuento de elementos para entender los grupos de contenido relacionado.
- Los usuarios de líneas braille, para quienes la estructura de lista determina cómo se presenta el contenido.
- Las personas que usan modos de lectura u hojas de estilos propias, que dependen de un marcado correcto.

## Cómo corregirlo

1. Asegúrese de que cada hijo directo de `<ul>` y `<ol>` sea un `<li>`.
2. Mueva los elementos envolventes, como `<div>`, dentro del `<li>` en lugar de alrededor de él.
3. Si un encabezado o una nota pertenece a la lista en su conjunto, colóquelo antes de la lista, no dentro de ella.
4. No cambie el rol de un `<li>` ni de la propia lista con `role="presentation"` u otro rol, salvo que quiera eliminar a propósito el significado de lista.
5. Si un framework inserta elementos envolventes alrededor de cada elemento, configúrelo para que genere el `<li>` directamente o para que ponga el envoltorio dentro del elemento.
6. Si el contenido no es realmente una lista, use otros elementos en lugar de forzarlo a serlo.

## Ejemplos

```html incorrect
<ul>
  <h3>Horario de apertura</h3>
  <div><li>De lunes a viernes: de 9:00 a 18:00</li></div>
  <li>Sábado: de 10:00 a 14:00</li>
</ul>
```

```html correct
<h3>Horario de apertura</h3>
<ul>
  <li>De lunes a viernes: de 9:00 a 18:00</li>
  <li>Sábado: de 10:00 a 14:00</li>
</ul>
```
