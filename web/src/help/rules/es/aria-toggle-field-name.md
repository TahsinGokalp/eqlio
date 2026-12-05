---
title: Dar un nombre a cada interruptor, casilla de verificación y botón de opción personalizados
criteria: 4.1.2
---

## Qué significa

Un elemento creado como control personalizado de activar/desactivar no tiene nombre accesible. La comprobación abarca los elementos con los roles `checkbox`, `switch`, `radio`, `menuitemcheckbox` y `menuitemradio`. La tecnología de apoyo puede anunciar el tipo de control y si está activado o desactivado, pero no qué activa o desactiva.

Los elementos nativos `<input type="checkbox">` e `<input type="radio">` obtienen su nombre de un `<label>`. Un `<div>` o un `<span>` con un rol ARIA no puede usar `<label for>`, así que el nombre tiene que venir de su propio texto, de `aria-label` o de `aria-labelledby`. Cuando no hay ninguno de ellos, el usuario oye algo como "interruptor, desactivado" y nada más.

La comprobación automática encuentra los controles que no tienen ningún nombre. No puede juzgar si un nombre existente describe bien el ajuste; tiene que leerlo una persona.

## A quién afecta

- Los usuarios de lector de pantalla, que no pueden saber qué opción están cambiando.
- Los usuarios de control por voz, que no tienen ningún nombre que decir para manejar el control.
- Las personas con discapacidad cognitiva, que dependen de etiquetas claras junto a los ajustes y se benefician de que la etiqueta visible esté vinculada al control.

## Cómo corregirlo

1. Siempre que pueda, use un `<input type="checkbox">` o un `<input type="radio">` nativos con un `<label>`. Obtienen de serie un nombre, el manejo con teclado y el estado.
2. Para un control personalizado, ponga el texto de la etiqueta dentro del elemento, o haga que `aria-labelledby` haga referencia al `id` de la etiqueta visible que tiene al lado.
3. Use `aria-label` solo cuando no haya texto visible al que hacer referencia, y mantenga la misma redacción que ven los usuarios que ven la pantalla.
4. Para un grupo de botones de opción, dé nombre a cada opción y también al grupo, por ejemplo con `role="radiogroup"` y `aria-labelledby` haciendo referencia a la pregunta.
5. Compruebe que el nombre describe el ajuste ("Notificaciones por correo electrónico"), no el estado ("Activado"); el estado lo da `aria-checked`.

## Ejemplos

```html incorrect
<span>Modo oscuro</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Modo oscuro</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Mostrar cuadrícula</li>
```
