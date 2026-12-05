---
title: Limitar las listas de descripciones a términos y descripciones
criteria: 1.3.1
---

## Qué significa

Un elemento `<dl>` contiene algo distinto de lo que puede contener una lista de descripciones. Un `<dl>` es una lista de grupos de nombre y valor: cada grupo tiene uno o varios términos `<dt>` seguidos de una o varias descripciones `<dd>`. Directamente dentro de un `<dl>` solo puede haber elementos `<dt>` y `<dd>`, elementos `<div>` que envuelvan cada uno un grupo completo, y `<script>` o `<template>`.

Cuando un `<p>`, un `<span>`, un encabezado o texto suelto está directamente en la lista, o un `<dd>` aparece antes de cualquier `<dt>`, la estructura está rota. La tecnología de apoyo puede comunicar un número de elementos incorrecto, saltarse contenido o no emparejar los términos con sus descripciones.

La comprobación automática examina la estructura del código. No puede saber si una lista de descripciones es la elección adecuada; una persona tiene que decidir si el contenido es realmente un conjunto de términos y valores.

## A quién afecta

- Los usuarios de lector de pantalla, que dependen de la estructura de la lista para oír cuántos elementos hay y qué descripción corresponde a cada término.
- Los usuarios de línea braille, que reciben la misma estructura de otra forma.
- Las personas que usan herramientas de lectura o de cambio de formato que dependen de un código correcto.

## Cómo corregirlo

1. Asegúrese de que cada hijo del `<dl>` es un `<dt>`, un `<dd>`, un `<div>`, un `<script>` o un `<template>`.
2. Ponga cada grupo en orden: primero el término o los términos `<dt>`, después la descripción o las descripciones `<dd>`.
3. Saque los encabezados, párrafos y demás contenido del `<dl>`, o póngalos dentro de un `<dd>`.
4. Si necesita un contenedor para los estilos, use un `<div>` alrededor de exactamente un grupo, y ponga en él solo elementos `<dt>` y `<dd>`.
5. Si el contenido no es un conjunto de términos y valores, use en su lugar una lista simple o párrafos.

## Ejemplos

```html incorrect
<dl>
  <h3>Envío</h3>
  <dd>De 2 a 4 días hábiles</dd>
  <dt>Plazo de entrega</dt>
  <span>Devoluciones: 30 días</span>
</dl>
```

```html correct
<h3>Envío</h3>
<dl>
  <dt>Plazo de entrega</dt>
  <dd>De 2 a 4 días hábiles</dd>
  <div><dt>Devoluciones</dt><dd>30 días</dd></div>
</dl>
```
