---
title: Usar un solo elemento label por campo de formulario
criteria: 3.3.2
---

## Qué significa

Un campo de formulario está vinculado a más de un elemento `<label>`, ya sea mediante varios elementos `<label for>` con el mismo destino o mediante una mezcla de un `<label>` que lo envuelve y un `<label for>`. Los navegadores y las tecnologías de apoyo tratan esto de forma desigual: algunos leen todas las etiquetas, otros solo la primera y otros solo la última. Los usuarios pueden oír un nombre incompleto o confuso para el campo.

Esto suele ocurrir cuando una pista o un mensaje de error se marca como un segundo `<label>`, o cuando un diseño repite la etiqueta para las pantallas pequeñas.

La comprobación automática cuenta las etiquetas que hacen referencia a un campo. No puede saber cuál contiene el nombre real, ni si el texto adicional es una pista que debería estar en otro lugar; decídalo a partir del contenido.

## A quién afecta

- Los usuarios de lector de pantalla, que pueden oír solo una parte de la etiqueta, u oír una pista donde esperan el nombre del campo.
- Los usuarios de control por voz, que quizá no sepan qué texto de etiqueta decir para llegar al campo.
- Las personas con discapacidad cognitiva, que se benefician de una etiqueta clara y coherente por campo.

## Cómo corregirlo

1. Mantenga un solo `<label>` por campo, que contenga el nombre del campo.
2. Convierta el texto de las pistas, los ejemplos de formato y los mensajes de error en elementos normales, como un `<span>` o un `<p>`, y vincúlelos con `aria-describedby` en el campo.
3. Si una etiqueta necesita realmente combinar varios fragmentos de texto visible, use `aria-labelledby` con una lista de valores `id` en lugar de elementos `<label>` adicionales.
4. No combine un `<label>` que envuelve el campo con un `<label for>` distinto para el mismo campo.
5. Si existe una etiqueta duplicada para otro tamaño de pantalla, muestre u oculte un único elemento con CSS en lugar de tener dos.

## Ejemplos

```html incorrect
<label for="dob">Fecha de nacimiento</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Use el formato DD/MM/AAAA</label>
```

```html correct
<label for="dob">Fecha de nacimiento</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Use el formato DD/MM/AAAA</p>
```
