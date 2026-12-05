---
title: Añadir los estados y propiedades que necesita un rol
criteria: 4.1.2
---

## Qué significa

Un elemento tiene un `role` que necesita ciertos estados o propiedades ARIA para funcionar, y falta al menos uno de ellos. Por ejemplo, `role="checkbox"` y `role="switch"` necesitan `aria-checked`, `role="slider"` necesita `aria-valuenow` y `role="combobox"` necesita `aria-expanded`. Los elementos nativos como `<input type="checkbox">` proporcionan esta información por sí mismos; los componentes personalizados creados con `<div>` o `<span>` deben proporcionarla en el código.

Sin el atributo necesario, la tecnología de apoyo no puede comunicar la situación actual del componente. Un lector de pantalla puede decir "casilla de verificación" sin decir si está marcada, o "control deslizante" sin un valor, así que el usuario no puede saber en qué estado está el control ni si su acción ha cambiado algo.

La comprobación encuentra los atributos que faltan. No puede saber si los valores que usted establece se mantienen actualizados mientras el usuario interactúa, así que eso sigue necesitando pruebas.

## A quién afecta

- Los usuarios de lector de pantalla, que no oyen si un control está activado o desactivado, abierto o cerrado, ni qué valor tiene.
- Los usuarios de línea braille, que pierden la misma información de estado.
- Los usuarios de control por voz y de pulsador, cuyas herramientas pueden describir el control de forma incorrecta.

## Cómo corregirlo

1. Siempre que sea posible, use en su lugar el elemento nativo: `<input type="checkbox">`, `<input type="range">` o `<select>`. Así el navegador gestiona el estado por usted.
2. Si mantiene el componente personalizado, añada cada atributo necesario con un valor inicial válido, como `aria-checked="false"`.
3. Actualice el atributo mediante script cada vez que cambie el estado, ya sea con el ratón, el teclado o la pantalla táctil.
4. Compruebe que el `role` es el que pretendía. Si un atributo necesario no tiene sentido para su componente, quizá el componente necesite otro rol.
5. Pruebe el componente con un lector de pantalla para confirmar que el estado se anuncia y cambia cuando lo maneja.

## Ejemplos

```html incorrect
<div role="checkbox" tabindex="0">Avisarme por correo electrónico de las novedades</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Seleccione una ciudad</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Avisarme por correo electrónico de las novedades</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Seleccione una ciudad</div>
```
