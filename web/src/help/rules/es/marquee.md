---
title: Sustituir el texto en movimiento de marquee por contenido estático
criteria: 2.2.2
---

## Qué significa

La página usa un elemento `<marquee>`. Este hace que el texto o las imágenes se desplacen solos por la pantalla, y no ofrece ninguna forma integrada de que el usuario pause, detenga u oculte el movimiento. El elemento es obsoleto en HTML y los navegadores lo tratan de forma desigual.

El contenido en movimiento es difícil de leer y difícil de ignorar. Los lectores lentos pueden perderse por completo un texto que no deja de desplazarse, y el movimiento desvía la atención del resto de la página. El contenido que se mueve durante más de cinco segundos junto a otro contenido necesita una forma de que el usuario lo pause, lo detenga o lo oculte, y `<marquee>` no tiene ninguna.

La comprobación encuentra el propio elemento. No detecta otros tipos de contenido en movimiento, como las animaciones CSS o los teletipos hechos con scripts, que una persona debe revisar según el mismo requisito.

## A quién afecta

- Las personas con discapacidades cognitivas o relacionadas con la atención, a quienes les cuesta concentrarse en el resto de la página mientras algo no deja de moverse.
- Las personas con baja visión o con dificultades de lectura, como la dislexia, que no pueden leer el texto en movimiento con suficiente rapidez.
- Los usuarios de magnificadores de pantalla, que solo ven una parte de la pantalla y pierden el texto en movimiento cuando sale de la vista.
- Las personas con trastornos vestibulares, a quienes el movimiento puede causar malestar.

## Cómo corregirlo

1. Elimine el elemento `<marquee>` y muestre su contenido como texto normal y estático.
2. Si el contenido es una lista de noticias o avisos, muéstrelo como una lista breve, o muestre un elemento cada vez y permita pasar de uno a otro con botones.
3. Si tiene que mantener el movimiento, constrúyalo con CSS o con un script y ofrezca un control visible para pausarlo o detenerlo que funcione con el teclado.
4. Respete la media query `prefers-reduced-motion` desactivando la animación para las personas que piden menos movimiento.
5. Asegúrese de que el mensaje completo esté disponible sin tener que esperar a que pase desplazándose.

## Ejemplos

```html incorrect
<marquee>Nuestras oficinas cierran el lunes por mantenimiento.</marquee>
```

```html correct
<p class="notice">Nuestras oficinas cierran el lunes por mantenimiento.</p>
```
