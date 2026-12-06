---
title: Hacer que los enlaces con el mismo nombre lleven al mismo lugar
criteria: 2.4.9
---

## Qué significa

La página tiene varios enlaces con el mismo nombre accesible que llevan a lugares distintos, o enlaces con el mismo nombre cuyo propósito es diferente. El nivel AAA pide que el propósito de cada enlace pueda entenderse solo con el texto del enlace, sin la frase, el párrafo o el elemento de lista que lo rodea.

Muchos usuarios de lectores de pantalla recorren una página abriendo una lista de todos sus enlaces. En esa lista, "Leer más", "Detalles" o "Haga clic aquí" aparecen varias veces sin contexto, y nadie puede saber cuál necesita.

La comprobación automática compara los enlaces que comparten nombre y pide a una persona que revise los que llevan a direcciones distintas. Si dos direcciones son realmente el mismo recurso, y si un nombre describe bien su enlace, necesita que una persona lo juzgue.

Este es un criterio de nivel AAA. WCAG no recomienda exigir el nivel AAA como política general para sitios enteros, y los resultados de esta regla no cambian la puntuación.

## A quién afecta

- Los usuarios de lectores de pantalla que navegan con una lista de enlaces o saltan de un enlace a otro.
- Los usuarios del control por voz, que dicen el texto del enlace para seguirlo.
- Las personas con discapacidad cognitiva, a quienes les ayuda un texto de enlace que se entiende por sí solo.

## Cómo corregirlo

1. Escriba un texto de enlace que diga adónde lleva el enlace o qué hace, por ejemplo "Leer más sobre nuestra política de devoluciones".
2. Si el texto visible tiene que ser corto, añada las palabras que faltan dentro del propio enlace, por ejemplo con un texto oculto visualmente dentro del enlace.
3. Dé el mismo nombre a los enlaces que llevan al mismo lugar, y nombres distintos a los enlaces que llevan a lugares distintos.
4. Evite nombres genéricos como "Haga clic aquí", "Más" y "Detalles" por sí solos.

## Ejemplos

```html incorrect
<h2>Devoluciones</h2>
<p>Puede devolver los artículos en un plazo de 30 días. <a href="/returns">Leer más</a></p>
<h2>Entrega</h2>
<p>Entregamos en dos días hábiles. <a href="/delivery">Leer más</a></p>
```

```html correct
<h2>Devoluciones</h2>
<p>Puede devolver los artículos en un plazo de 30 días. <a href="/returns">Leer más sobre las devoluciones</a></p>
<h2>Entrega</h2>
<p>Entregamos en dos días hábiles. <a href="/delivery">Leer más sobre la entrega</a></p>
```
