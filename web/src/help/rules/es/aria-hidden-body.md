---
title: No ocultar toda la página a la tecnología de apoyo
criteria: 1.3.1, 4.1.2
---

## Qué significa

El elemento `<body>` tiene `aria-hidden="true"`. Ese atributo elimina un elemento y todo su contenido del árbol de accesibilidad, así que en el body oculta la página entera. Los usuarios que ven siguen viendo y usando todo, pero un lector de pantalla no encuentra nada que leer, o se comporta de forma imprevisible cuando el usuario llega con el tabulador a controles que, según se le ha indicado, no existen.

Esto suele ocurrir por accidente. Los scripts de cuadros de diálogo y menús a veces ponen `aria-hidden` en el fondo para mantener a los usuarios de lector de pantalla dentro de un cuadro de diálogo abierto, y un error, o un cuadro de diálogo colocado entre los hijos directos del body, puede acabar ocultando el propio body. A veces el atributo se queda puesto después de cerrar el cuadro de diálogo.

La comprobación encuentra el atributo en el body en el momento en que se probó la página. Si solo aparece en ciertos estados, pruebe también esos estados.

## A quién afecta

- Los usuarios de lector de pantalla, que pueden encontrarse con una página en blanco o sin ningún contenido.
- Los usuarios de línea braille, por el mismo motivo.
- Los usuarios de control por voz, cuyas herramientas quizá no encuentren ningún enlace ni botón que activar.

## Cómo corregirlo

1. Quite `aria-hidden` de `<body>`. No tiene ningún uso correcto ahí.
2. Si lo añade un script, localice el código (a menudo una biblioteca de ventanas modales, paneles laterales o menús) y cámbielo para que actúe sobre el contenido que queda detrás del cuadro de diálogo, no sobre el body.
3. Para mantener el foco y la lectura dentro de un cuadro de diálogo modal abierto, considere el atributo `inert` en el contenido de la página fuera del cuadro de diálogo, o un `<dialog>` nativo abierto con `showModal()`, que se encarga de ello por usted.
4. Coloque los cuadros de diálogo fuera del contenedor del contenido principal, para que ese contenedor pueda ocultarse o volverse inerte sin afectar al cuadro de diálogo.
5. Asegúrese de que todo lo que añada al abrir un cuadro de diálogo se elimine de nuevo al cerrarlo.

## Ejemplos

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Iniciar sesión">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Iniciar sesión">…</div>
</body>
```
