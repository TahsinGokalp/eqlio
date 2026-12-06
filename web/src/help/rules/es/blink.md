---
title: Eliminar el texto parpadeante creado con el elemento blink
criteria: 2.2.2
---

## Qué significa

La página usa un elemento `<blink>`. Era una forma no estándar de hacer que el texto se encendiera y apagara, y no forma parte de HTML. Los navegadores modernos ya no lo animan, pero cualquier navegador o herramienta que todavía lo haga no da a los usuarios ninguna forma de detener el parpadeo.

WCAG pide que todo lo que parpadea, se desplaza o se mueve automáticamente durante más de cinco segundos, junto con otro contenido, se pueda pausar, detener u ocultar. `<blink>` no ofrece ningún control de ese tipo. Incluso cuando no parpadea, es un código no válido que no aporta significado y puede confundir a las herramientas que procesan la página.

La comprobación automática simplemente encuentra el elemento. No puede saber si una animación CSS o un script en otro lugar hace parpadear el texto de la misma forma; búsquelos a mano.

## A quién afecta

- Las personas con discapacidad de atención o cognitiva, a quienes el contenido en movimiento distrae y que quizá no puedan concentrarse en el resto de la página.
- Las personas con baja visión o con dificultades de lectura, que no pueden leer un texto que no deja de desaparecer.
- Los usuarios de magnificador de pantalla, que pueden perder su posición cuando el contenido cambia.
- Las personas con fotosensibilidad, para quienes el contenido que destella puede resultar molesto.

## Cómo corregirlo

1. Elimine el elemento `<blink>` y mantenga su texto en un elemento adecuado, como `<strong>` o `<span>`.
2. Si necesita llamar la atención sobre algo, use un énfasis estático: negrita, un color con suficiente contraste, un icono o un encabezado.
3. No recree el efecto con una animación CSS ni con un script. Si el movimiento es realmente necesario, deténgalo en menos de cinco segundos o proporcione un botón de pausa visible.
4. Respete el ajuste `prefers-reduced-motion` en cualquier animación que conserve.
5. Asegúrese de que el significado no dependa solo del énfasis visual; palabras como "Importante:" ayudan a todo el mundo.

## Ejemplos

```html incorrect
<p><blink>¡La oferta termina esta noche!</blink></p>
```

```html correct
<p><strong>¡La oferta termina esta noche!</strong></p>
```
