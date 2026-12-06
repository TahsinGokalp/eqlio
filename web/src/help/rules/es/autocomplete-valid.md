---
title: Usar valores de autocomplete válidos en los campos de datos personales
criteria: 1.3.5
---

## Qué significa

Un campo de formulario tiene un atributo `autocomplete` cuyo valor el navegador no reconoce, o el valor no corresponde al tipo de campo. HTML define un conjunto fijo de tokens como `name`, `email`, `tel`, `street-address` y `postal-code`. Cuando un campo usa uno de ellos correctamente, los navegadores pueden rellenarlo con los datos guardados, y las herramientas de apoyo pueden añadirle iconos o etiquetas conocidos.

Un valor inventado (`autocomplete="mail"`), una errata, tokens en el orden equivocado o un token que choca con el tipo de campo (como `autocomplete="email"` en una casilla de verificación) hacen que nada de esto funcione.

La comprobación automática puede confirmar que un valor es válido y corresponde al tipo de campo. No puede saber si a un campo que recoge datos personales le falta por completo el atributo `autocomplete`, ni si el token describe lo que el campo pide realmente. Revise ambas cosas a mano.

## A quién afecta

- Las personas con discapacidad motriz, para quienes escribir es lento o cansado y el autorrelleno ahorra un esfuerzo real.
- Las personas con discapacidad cognitiva o de memoria, a quienes puede costarles recordar o escribir datos como un código postal.
- Las personas que usan herramientas que añaden símbolos o etiquetas simplificadas a los tipos de campo conocidos.
- Los usuarios de dispositivos móviles, que se benefician de pulsar menos teclas.

## Cómo corregirlo

1. Para cada campo que pregunta por el usuario, elija el token que corresponde a su propósito: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code`, etc.
2. Corrija la ortografía y el orden. Las partes opcionales van primero: un nombre de sección (`section-…`), después `shipping` o `billing`, después `home`, `work` o `mobile` para los campos de contacto, y después el token del campo.
3. Asegúrese de que el token corresponde al tipo de campo; `tel` va en un campo de texto o de teléfono, no en un campo numérico.
4. Use `autocomplete="off"` solo cuando haya un motivo real, como un código de un solo uso; es válido, pero elimina la ventaja.
5. No use `autocomplete` para guardar sus propias etiquetas; use en su lugar un atributo `data-`.

## Ejemplos

```html incorrect
<label for="em">Correo electrónico</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Código postal</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">Correo electrónico</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Código postal</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
