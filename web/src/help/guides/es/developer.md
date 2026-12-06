---
title: Accesibilidad para desarrolladores
summary: HTML semántico, uso del teclado, cuándo prescindir de ARIA, formularios y gestión del foco.
---

La mayoría de las barreras se introducen en el código, y la mayoría se pueden evitar en el código. El navegador ya da a los elementos nativos un rol, un nombre, un comportamiento de teclado y el foco; el trabajo consiste sobre todo en no quitárselos. Esta guía recoge los hábitos que evitan los problemas que Eqlio encuentra con más frecuencia. Cada sección enlaza con las reglas que lo comprueban y con los criterios de conformidad en los que se basan.

## Empezar por el elemento que ya hace el trabajo

Un `<button>` se alcanza con Tab, se activa con Intro y Espacio, y se anuncia como botón. Un `<div>` con un controlador de clic no hace nada de eso hasta que usted lo reconstruye a mano, y la versión reconstruida suele quedar incompleta. Use `<a href>` para ir a algún sitio y `<button>` para hacer algo. Marque las listas como listas, los encabezados como encabezados y las regiones de la página con `<header>`, `<nav>`, `<main>` y `<footer>`.

- Dé a cada botón y enlace un nombre en su texto, o en `aria-label` cuando solo muestra un icono.
- No ponga un elemento interactivo dentro de otro, como un botón dentro de un enlace.
- Mantenga `<li>` dentro de `<ul>` u `<ol>`, y `<dt>` y `<dd>` dentro de `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Guardar</div>
<a href="/cart"><button>Carrito</button></a>
```

```html correct
<button type="button" onclick="save()">Guardar</button>
<a href="/cart">Carrito</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Hacer que todo funcione con el teclado

Todo lo que se puede hacer con el ratón debe poder hacerse también con el teclado, en un orden lógico y sin quedarse atrapado. Los controles nativos lo hacen sin esfuerzo. Los widgets personalizados necesitan `tabindex="0"` para poder alcanzarse, controladores de teclas para Intro, Espacio y las flechas donde el patrón los espera, y una salida con Escape o Tab.

- No use un `tabindex` positivo; rompe el orden de la página.
- Una zona desplazable sin contenido enfocable dentro necesita `tabindex="0"` para que el teclado pueda desplazarla.
- Pruébelo usted mismo: aparte el ratón y recorra la página con Tab, Mayús+Tab, Intro, Espacio y Escape.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menú</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menú</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Registro de actividad">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## Usar ARIA solo donde HTML no llega

ARIA cambia lo que anuncia la tecnología de apoyo; no añade comportamiento. Un rol o un estado incorrecto es peor que ninguno, porque promete algo que el elemento no hace. La primera regla de ARIA es no usarlo cuando existe un elemento o un atributo nativo.

- No añada un rol que el elemento ya tiene, como `role="button"` en un `<button>`.
- Use solo roles, atributos y valores que existan, y solo en elementos que los admitan.
- No oculte nunca un elemento enfocable con `aria-hidden="true"`; los usuarios de teclado siguen llegando a él, pero los lectores de pantalla no dicen nada.
- Cuando use un rol, añada todo lo que requiere, como `aria-checked` en `role="checkbox"`, y mantenga los estados actualizados por script.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Enviarme novedades</div>
<a href="/help" aria-hidden="true">Ayuda</a>
```

```html correct
<label><input type="checkbox" name="updates"> Enviarme novedades</label>
<a href="/help">Ayuda</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Etiquetar cada campo de formulario

Un campo necesita una etiqueta visible vinculada a él en el código, para que los lectores de pantalla la anuncien y un clic en la etiqueta lleve el foco al campo. Un marcador de posición no es una etiqueta: desaparece en cuanto alguien escribe. Agrupe los botones de opción y las casillas relacionadas en un `<fieldset>` con un `<legend>`.

- Vincule la etiqueta con `<label for>` o envolviendo el campo.
- Ponga las indicaciones y los mensajes de error junto al campo y vincúlelos con `aria-describedby`; establezca `aria-invalid="true"` en un campo con un error.
- Añada `autocomplete` con un valor válido en los campos sobre el usuario, como `email` o `postal-code`.
- Diga en texto qué ha fallado y cómo corregirlo; un borde rojo por sí solo no basta.

```html incorrect
<input type="email" placeholder="Correo electrónico">
<span class="error">No válido</span>
```

```html correct
<label for="email">Correo electrónico</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Escriba una dirección de correo electrónico como nombre@example.com.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Gestionar el foco cuando cambia la página

Cuando un script cambia lo que hay en pantalla, el foco del teclado tiene que ir a un lugar lógico. Si no, los usuarios de teclado y de lectores de pantalla se quedan en un contenido que ya no existe, o vuelven a empezar desde el principio de la página.

- Cuando se abre un diálogo, lleve el foco a su interior, manténgalo ahí mientras esté abierto y devuélvalo al control que lo abrió cuando se cierre. El elemento nativo `<dialog>` con `showModal()` hace casi todo esto.
- Después de un cambio de página en el cliente, lleve el foco al encabezado principal de la nueva página o a `<main>`, y actualice el título del documento.
- Ponga como primer elemento enfocable de la página un enlace para saltar al contenido principal.
- No deje que las cabeceras fijas, los banners o los botones de chat tapen el elemento con el foco.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">¿Eliminar el proyecto?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Cancelar</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
