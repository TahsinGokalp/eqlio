---
title: Dar un nombre a cada barra de progreso
criteria: 1.1.1
---

## Qué significa

Un elemento con `role="progressbar"` no tiene nombre accesible. Una barra de progreso muestra cuánto ha avanzado una tarea, como una carga de archivos, una instalación o un formulario de varios pasos. Los usuarios que ven la entienden por su posición y por el texto que pueda haber cerca. La tecnología de apoyo puede comunicar el valor, pero sin nombre un lector de pantalla solo dice "barra de progreso, 45 por ciento", y el usuario no sabe a qué tarea corresponde.

Esto importa sobre todo cuando se están cargando varias cosas a la vez, o cuando la barra de progreso aparece después de una acción y el usuario necesita saber que está relacionada con lo que acaba de hacer.

La comprobación encuentra las barras de progreso sin nombre. No puede saber si el nombre describe la tarea con claridad, ni si el valor se actualiza a medida que avanza la tarea.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen un porcentaje sin contexto.
- Los usuarios de línea braille, que ven el mismo valor sin etiqueta.
- Las personas con discapacidad cognitiva que dependen de etiquetas claras para entender lo que está pasando en la página.

## Cómo corregirlo

1. Si hay texto visible que describe la tarea, dele un `id` y haga referencia a él con `aria-labelledby` en la barra de progreso.
2. Si no hay texto visible, añada un `aria-label` como "Cargando informe.pdf".
3. Considere el elemento nativo `<progress>`, etiquetado con un `<label for>`.
4. Mantenga `aria-valuenow` actualizado a medida que avanza la tarea. Si el progreso no se puede medir, omita `aria-valuenow` para que la barra se comunique como indeterminada.
5. Use `aria-valuetext` cuando un número sin más no sea claro, por ejemplo "Paso 2 de 4".
6. Cuando la tarea termine, indíqueselo al usuario, por ejemplo con un mensaje de estado, en lugar de dejar que la barra desaparezca sin avisar.

## Ejemplos

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="Cargando informe.pdf">
  <div class="bar" style="width: 45%"></div>
</div>
```
