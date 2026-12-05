---
title: Dar un nombre a cada medidor
criteria: 1.1.1
---

## Qué significa

Un elemento con `role="meter"` no tiene nombre accesible. Un medidor muestra una medida dentro de un intervalo conocido, como el uso del disco, el nivel de la batería o la seguridad de una contraseña. Visualmente, la barra y su color lo dicen todo, pero la tecnología de apoyo solo puede comunicar el número, así que sin nombre un lector de pantalla dice algo como "medidor, 70 por ciento" sin ninguna indicación de qué se está midiendo.

Cuando una página tiene más de un medidor, el problema crece: el usuario oye varios números y no puede distinguirlos.

La comprobación encuentra los medidores que no tienen ningún nombre. No puede juzgar si el nombre que usted añade explica bien la medida, ni si el propio valor se comunica de forma útil.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen un valor sin saber a qué se refiere.
- Los usuarios de línea braille, que reciben el mismo número sin más.
- Las personas con discapacidad cognitiva que usan herramientas de lectura para entender los gráficos de la pantalla.

## Cómo corregirlo

1. Si el medidor tiene una etiqueta visible, dé a la etiqueta un `id` y haga referencia a ella con `aria-labelledby` en el medidor.
2. Si no hay etiqueta visible, añada un `aria-label` que nombre la medida, como "Almacenamiento usado".
3. Considere usar en su lugar el elemento nativo `<meter>`, etiquetado con un `<label for>`.
4. Si el número sin más no tiene sentido por sí solo, añada `aria-valuetext` con una versión legible, por ejemplo "7 de 10 GB".
5. No use un medidor para el progreso de una tarea; para eso está `progressbar`.

## Ejemplos

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Almacenamiento usado</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 de 10 GB">
  <div class="fill" style="width: 70%"></div>
</div>
```
