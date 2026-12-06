---
title: Dar un nombre a los campos de entrada personalizados
criteria: 4.1.2
---

## Qué significa

Un elemento con un rol de campo de entrada no tiene nombre accesible. Los roles afectados son `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` y `textbox`. Son campos personalizados, normalmente creados con elementos `<div>` y script, así que no pueden usar un `<label for>` como los controles de formulario nativos. Su nombre tiene que venir de `aria-label`, `aria-labelledby` o `title`.

Un campo sin nombre se anuncia solo por su rol, por ejemplo "editar texto" o "control deslizante". El usuario no puede saber qué escribir o elegir. El texto de marcador de posición o un encabezado cercano no cuentan, salvo que estén vinculados al campo en el código.

La comprobación encuentra los campos que no tienen ningún nombre. No puede saber si un nombre es exacto o coincide con la etiqueta visible; eso debe revisarlo una persona.

## A quién afecta

- Los usuarios de lector de pantalla, que llegan a un campo sin saber para qué sirve.
- Los usuarios de control por voz, que suelen activar un campo diciendo su etiqueta visible; eso solo funciona si la etiqueta es también el nombre del campo.
- Las personas con discapacidad cognitiva que usan herramientas que leen las etiquetas en voz alta o simplifican los formularios.

## Cómo corregirlo

1. Considere usar en su lugar un elemento nativo: `<input>`, `<select>` o `<textarea>` con un `<label>` cubren la mayoría de las necesidades e incluyen el manejo con teclado.
2. Si mantiene el campo personalizado, dele una etiqueta visible y vincúlela con `aria-labelledby`, haciendo referencia al `id` de la etiqueta.
3. Si no hay espacio para una etiqueta visible, use `aria-label`, pero asegúrese de que el propósito sigue estando claro para los usuarios que ven, por ejemplo mediante un icono y su información sobre herramientas.
4. Haga que el nombre coincida con el texto de la etiqueta visible, o que al menos empiece por él, para que funcionen los comandos de voz.
5. No dependa solo de `aria-placeholder` ni del texto de marcador de posición; es una pista, no un nombre.

## Ejemplos

```html incorrect
<p>Notas para la entrega</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Notas para la entrega</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Volumen"></div>
```
