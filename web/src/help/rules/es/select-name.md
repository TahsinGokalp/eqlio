---
title: Etiquetar cada lista desplegable
criteria: 4.1.2
---

## Qué significa

Un elemento `<select>` no tiene nombre accesible. No tiene ningún `<label>` asociado, ni tiene `aria-label` ni `aria-labelledby`. Un lector de pantalla anuncia un cuadro combinado y la opción seleccionada, pero no para qué sirve la elección.

Un usuario que ve la pantalla puede adivinar el propósito por el texto cercano o por la primera opción, como "Elegir…". La tecnología de apoyo no establece esa relación, y la primera opción desaparece de la vista en cuanto se selecciona otra.

## A quién afecta

- Los usuarios de lectores de pantalla, que oyen una lista sin ninguna explicación de para qué sirve.
- Los usuarios del control por voz, que necesitan una etiqueta visible que decir para seleccionar el campo.
- Las personas con discapacidad cognitiva, a quienes les ayuda una etiqueta clara y permanente.
- Los usuarios de ratón y de pantallas táctiles, que pueden hacer clic en un `<label>` correcto para dar el foco al campo.

## Cómo corregirlo

1. Añada un `<label>` visible con un atributo `for` que coincida con el `id` del `<select>`, o coloque el `<select>` dentro del `<label>`.
2. Si el diseño tiene un texto visible que hace de etiqueta, como el encabezado de una columna de una tabla, haga que `aria-labelledby` apunte a él.
3. Use `aria-label` solo cuando realmente no haya espacio para un texto visible, y deje claro el propósito por el contexto.
4. No dependa de una opción de marcador de posición como "Seleccionar…" ni de `title` como única etiqueta.
5. Mantenga breve el texto de la etiqueta y haga que coincida con lo que se ve, para que los usuarios del control por voz puedan decirlo.

La comprobación puede saber si existe un nombre. No puede saber si el nombre es claro; una persona debe juzgarlo.

## Ejemplos

```html incorrect
<p>País</p>
<select id="country">
  <option value="">Elegir…</option>
  <option value="de">Alemania</option>
</select>
```

```html correct
<label for="country">País</label>
<select id="country">
  <option value="">Elegir…</option>
  <option value="de">Alemania</option>
</select>
```
