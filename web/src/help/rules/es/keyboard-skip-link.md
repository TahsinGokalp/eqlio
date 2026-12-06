---
title: Empezar la página con un enlace para saltar al contenido que funcione
criteria: 2.4.1
---

## Qué significa

Un enlace para saltar al contenido permite a los usuarios de teclado pasar por encima de la cabecera y la navegación que se repiten en cada página e ir directamente al contenido principal. Suele ser el primer enlace de la página, oculto hasta que recibe el foco.

Durante el análisis, un navegador real recorre la página pulsando Tab. La comprobación informa de un fallo cuando una de las tres primeras paradas de Tab es un enlace a un lugar de la misma página, pero su destino no existe o seguirlo no mueve el foco hasta allí. Marca la página para revisión cuando no hay un enlace así entre las primeras paradas y hay al menos cinco paradas antes del contenido principal, o diez en una página sin una región (landmark) `<main>`.

Una página sin enlace para saltar al contenido puede permitir de todos modos evitar los bloques repetidos mediante regiones y encabezados, entre los que los usuarios de lectores de pantalla pueden saltar. La comprobación no puede juzgar si eso es suficiente, así que una persona decide en las páginas marcadas para revisión.

## A quién afecta

- Los usuarios de teclado, que de otro modo tendrían que recorrer con Tab toda la navegación en cada página.
- Las personas que usan pulsadores u otros métodos de entrada lentos, para quienes cada paso adicional es costoso.
- Los usuarios de magnificadores de pantalla, que pueden no ver dónde empieza el contenido principal.

## Cómo corregirlo

1. Haga que un enlace "Saltar al contenido principal" sea el primer elemento enfocable de la página.
2. Haga que apunte al `id` del contenido principal, por ejemplo `href="#main"` y `<main id="main">`.
3. Si seguir el enlace no mueve el foco en todos los navegadores, añada `tabindex="-1"` al destino.
4. El enlace puede estar oculto hasta que recibe el foco, pero entonces debe hacerse visible.
5. Siga el enlace con el teclado y compruebe que la siguiente pulsación de Tab va al primer elemento del contenido principal.

## Ejemplos

```html incorrect
<a href="#content" class="skip-link">Saltar al contenido principal</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Saltar al contenido principal</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
