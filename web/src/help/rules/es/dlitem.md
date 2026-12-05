---
title: Colocar los términos y las descripciones dentro de una lista de descripciones
criteria: 1.3.1
---

## Qué significa

Un elemento `<dt>` o `<dd>` no está dentro de un `<dl>`. Estos elementos solo tienen significado como partes de una lista de descripciones: `<dt>` nombra un término y `<dd>` da su descripción o su valor. Fuera de un `<dl>` no son válidos, y los navegadores no los exponen como elementos de lista, así que se pierde la relación entre cada término y su descripción.

Se permite un `<div>` que envuelva un término y su descripción, pero solo cuando ese `<div>` es a su vez un hijo directo de un `<dl>`. Este problema aparece a menudo cuando un componente genera parejas de `<dt>` y `<dd>` y falta el `<dl>` que las rodea o se ha sustituido por otro elemento.

La comprobación automática encuentra los elementos mal colocados. No puede decidir si usted pretendía una lista de descripciones u otra cosa; eso es una valoración sobre el contenido.

## A quién afecta

- Los usuarios de lector de pantalla, que ya no oyen que el contenido es una lista, cuántos elementos tiene ni qué valor corresponde a cada término.
- Los usuarios de línea braille, que pierden la misma estructura.
- Las personas que usan herramientas que cambian el estilo de las páginas o las simplifican, que dependen de un código válido.

## Cómo corregirlo

1. Envuelva los elementos `<dt>` y `<dd>` en un `<dl>`.
2. Si usa un `<div>` para agrupar una pareja por motivos de estilo, asegúrese de que ese `<div>` está directamente dentro del `<dl>` y solo contiene elementos `<dt>` y `<dd>`.
3. Revise las plantillas y los componentes que generan las parejas por separado, y añada el `<dl>` en el elemento padre que los genera.
4. Si el contenido no es realmente un conjunto de términos y descripciones, sustituya `<dt>` y `<dd>` por encabezados y párrafos, o por una lista simple.

## Ejemplos

```html incorrect
<div class="specs">
  <dt>Peso</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Peso</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Color</dt><dd>Verde bosque</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Color</dt><dd>Verde bosque</dd></div>
</dl>
```
