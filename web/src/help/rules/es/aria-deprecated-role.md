---
title: Sustituir los roles ARIA obsoletos por los actuales
criteria: 4.1.2
---

## Qué significa

Un elemento usa un valor de `role` que las especificaciones ARIA han declarado obsoleto. Los roles obsoletos se siguen enumerando por compatibilidad con versiones anteriores, pero se indica a los autores que no los usen, y los navegadores y la tecnología de apoyo pueden dejar de admitirlos o puede que nunca los hayan admitido bien. Algunos ejemplos son `directory` y los roles de publicación digital `doc-biblioentry` y `doc-endnote`.

Un rol obsoleto puede anunciarse como algo impreciso, o descartarse, de modo que el elemento se trata como si no tuviera rol. En ambos casos, la estructura que el autor pretendía, como una lista de entradas, no se transmite de forma fiable.

La comprobación reconoce los roles que son obsoletos en las especificaciones que conoce. Un rol puede quedar obsoleto en una versión posterior, así que conviene consultar la especificación vigente cuando cree componentes nuevos.

## A quién afecta

- Los usuarios de lector de pantalla, que quizá no oigan que un conjunto de elementos es una lista ni cuántos elementos contiene.
- Los usuarios de línea braille, que pierden las mismas pistas de estructura.
- Las personas que navegan por tipo de elemento, por ejemplo saltando de una lista a otra.

## Cómo corregirlo

1. Para `role="directory"`, use en su lugar una lista simple: un `<ul>` o un `<ol>` con elementos `<li>`, o `role="list"` y `role="listitem"` si no puede usar elementos nativos.
2. Para los elementos `doc-endnote`, quite el rol de cada nota y coloque las notas como elementos de lista dentro de una lista, en el contenedor marcado con `role="doc-endnotes"`.
3. Para los elementos `doc-biblioentry`, haga lo mismo dentro de un contenedor marcado con `role="doc-bibliography"`: elementos de lista dentro de una lista.
4. Si se añadió un rol solo como punto de enganche para estilos o scripts, use en su lugar una clase o un atributo de datos.
5. Compruebe el resultado con un lector de pantalla para confirmar que se anuncian la lista y su número de elementos.

## Ejemplos

```html incorrect
<ul role="directory">
  <li><a href="#intro">Introducción</a></li>
  <li><a href="#setup">Configuración</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Introducción</a></li>
  <li><a href="#setup">Configuración</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Datos de la encuesta de 2024.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Datos de la encuesta de 2024.</li>
  </ol>
</section>
```
