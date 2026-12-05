---
title: Dar una etiqueta a cada campo de formulario
criteria: 4.1.2
---

## Qué significa

Un campo de formulario como un `<input>`, un `<select>` o un `<textarea>` no tiene nombre accesible. Nada indica a la tecnología de apoyo para qué sirve el campo: no está asociado a un elemento `<label>`, no tiene `aria-label` ni `aria-labelledby`, y no tiene `title`. Un lector de pantalla dice entonces solo "texto editable" o "cuadro combinado", y el usuario tiene que adivinar qué escribir.

El texto de marcador de posición (placeholder) no es un sustituto fiable. Desaparece en cuanto el usuario empieza a escribir, suele tener poco contraste, y los navegadores y la tecnología de apoyo no lo tratan como etiqueta de forma coherente.

La comprobación puede saber si un campo tiene nombre. No puede saber si el nombre es claro o corresponde a lo que el campo pide realmente; una persona debe leer las etiquetas en su contexto.

## A quién afecta

- Los usuarios de lectores de pantalla, que no pueden ver el texto cercano y dependen del nombre del campo.
- Los usuarios del control por voz, que dicen la etiqueta de un campo para ir a él.
- Las personas con discapacidad cognitiva o problemas de memoria, que necesitan que la etiqueta siga visible mientras escriben.
- Las personas con discapacidad motriz, a quienes les ayuda un `<label>` en el que se puede hacer clic, porque agranda el objetivo.

## Cómo corregirlo

1. Añada un `<label>` visible para cada campo y asócielo con `for` y un `id` correspondiente, o coloque el campo dentro del `<label>`.
2. Haga que el texto de la etiqueta describa lo que hay que introducir: "Dirección de correo electrónico", "Fecha de nacimiento".
3. Si una etiqueta visible realmente no cabe en el diseño, como en un único campo de búsqueda junto a un botón "Buscar", use `aria-label` o haga que `aria-labelledby` apunte a un texto existente.
4. No dependa solo de `placeholder`. Puede mantenerlo para un valor de ejemplo, pero añada también una etiqueta real.
5. Para un grupo de botones de opción o casillas de verificación, etiquete cada opción y coloque el grupo dentro de un `<fieldset>` con una `<legend>`.
6. Los campos ocultos (`type="hidden"`) no necesitan etiqueta.

## Ejemplos

```html incorrect
<p>Correo electrónico</p>
<input type="email" name="email" placeholder="nombre@example.com">
```

```html correct
<label for="email">Correo electrónico</label>
<input type="email" id="email" name="email" placeholder="nombre@example.com">
```
