---
title: Ofrecer una forma de saltar el contenido repetido
criteria: 2.4.1
---

## Qué significa

La página no ofrece ninguna forma de saltar los bloques que se repiten en cada página, como la cabecera del sitio y la navegación principal. La comprobación busca al menos uno de estos elementos: una región (landmark) `<main>` (o `role="main"`), un enlace para saltar al contenido que haga referencia al contenido principal, o encabezados que marquen dónde empiezan las secciones. No encontró ninguno.

Sin ellos, un usuario de teclado tiene que recorrer con el tabulador todos los elementos del menú en cada página antes de llegar al contenido, y un usuario de lector de pantalla no tiene ninguna forma rápida de saltar a donde empieza realmente la página.

La comprobación automática solo puede confirmar que existe uno de estos mecanismos. No puede saber si un enlace para saltar al contenido funciona realmente, si el elemento `<main>` envuelve el contenido correcto ni si los encabezados están bien colocados. Pruébelos a mano.

## A quién afecta

- Los usuarios de teclado, que pueden necesitar docenas de pulsaciones para pasar la navegación en cada página.
- Los usuarios de lector de pantalla, que dependen de las regiones y los encabezados para moverse por una página.
- Las personas con discapacidad motriz que usan pulsadores u otros métodos de entrada lentos, para quienes cada paso adicional es costoso.

## Cómo corregirlo

1. Envuelva el contenido principal de cada página en un único elemento `<main>`.
2. Use `<header>`, `<nav>` y `<footer>` para las demás regiones, de modo que la tecnología de apoyo pueda enumerarlas como regiones (landmarks).
3. Añada un enlace "Saltar al contenido principal" como primer elemento enfocable. Puede estar oculto hasta que reciba el foco, pero entonces debe hacerse visible.
4. Haga que el enlace apunte al `id` del contenido principal y compruebe que el foco se mueve realmente allí al usarlo.
5. Dé un encabezado al contenido principal, normalmente un `<h1>`, para que la navegación por encabezados también funcione.

## Ejemplos

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Historial de pedidos</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Saltar al contenido principal</a>
  <header><nav aria-label="Principal">...</nav></header>
  <main id="main"><h1>Historial de pedidos</h1>...</main>
</body>
```
