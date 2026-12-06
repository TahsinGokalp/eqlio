---
title: Accesibilidad para diseñadores
summary: Contraste, tamaño de los objetivos, indicador de foco, no depender solo del color y movimiento.
---

Muchas barreras se deciden antes de escribir una sola línea de código: en los colores de la paleta, el tamaño de un botón, el aspecto del estado de foco o una animación que no se puede detener. Corregirlas en el diseño cuesta mucho menos que corregirlas después en cada componente. Esta guía recoge lo que conviene fijar en el diseño y entregar en la especificación. Cada sección enlaza con las reglas que lo comprueban y con los criterios de conformidad en los que se basan.

## Dar suficiente contraste al texto y a los controles

El texto necesita una relación de contraste de al menos 4,5:1 con su fondo; el texto grande (24 px, o unos 18,7 px en negrita) necesita 3:1. Los bordes de los campos y botones, los iconos que transmiten información y el indicador de foco necesitan 3:1 con lo que tienen al lado. El texto de marcador de posición gris claro y el texto blanco sobre un color de marca vivo son los fallos más habituales.

- Compruebe cada pareja de colores de texto y fondo de la paleta, en cada tema, antes de cerrar la paleta. La herramienta de contraste de color de Eqlio comprueba una paleta entera a la vez.
- Compruebe el texto sobre imágenes y degradados en el punto más claro que tenga detrás, o póngalo sobre un fondo sólido.
- Los controles desactivados están exentos, pero deben seguir reconociéndose como controles.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Hacer objetivos lo bastante grandes para acertar

Los controles pequeños y muy juntos son difíciles de pulsar para las personas con temblores, con destreza limitada o que usan un teléfono. Cada objetivo necesita al menos 24 por 24 píxeles CSS, o suficiente espacio alrededor para que un círculo de 24 píxeles centrado en él no toque otro objetivo. En pantallas táctiles, procure llegar a 44 por 44 siempre que pueda.

- Haga que se pueda hacer clic en toda la fila, la tarjeta o la etiqueta, no solo en el pequeño icono o en el texto que contiene.
- Deje espacio entre los botones de icono de las barras de herramientas y entre los enlaces de las listas densas.
- Los enlaces dentro de un texto corrido están exentos, pero evite acumular varios enlaces cortos en una misma línea.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Diseñar un indicador de foco que se vea

Los usuarios de teclado siguen el foco como los usuarios de ratón siguen el puntero. Si el estado de foco se elimina o apenas cambia, se pierden. Diseñe el estado de foco junto con el estado de paso del ratón, para cada componente interactivo, y asegúrese de que las cabeceras fijas y los banners nunca lo tapen.

- Use un contorno sólido de al menos 2 px de grosor con un contraste de 3:1 con el fondo, con una pequeña separación para que no toque el elemento.
- No confíe solo en un cambio de color o en una sombra tenue.
- Muéstrelo al menos con el foco del teclado; `:focus-visible` permite omitirlo en los clics del ratón.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## No depender solo del color

Aproximadamente uno de cada doce hombres no ve algunos colores como la mayoría de las personas, y el color se pierde por completo en los modos de colores forzados y en algunas pantallas. Lo que dice el color debe decirlo también otra cosa: un texto, un icono, un patrón o una forma.

- Subraye los enlaces dentro de un texto corrido, o haga que se distingan del texto que los rodea por algo más que el color.
- Marque los errores, los campos obligatorios y los estados con un texto o un icono además de un color.
- En los gráficos, rotule directamente las líneas y los segmentos o use patrones, no solo una leyenda de colores.

```html incorrect
<p>Lea primero nuestras <a href="/terms" style="color: #2563eb; text-decoration: none">condiciones</a>.</p>
<span style="color: #dc2626">Error</span>
```

```html correct
<p>Lea primero nuestras <a href="/terms" style="color: #2563eb; text-decoration: underline">condiciones</a>.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Error</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Dejar que el diseño se adapte y el texto crezca

Hay personas que amplían al 200 % o más, agrandan el texto o aumentan su espaciado para poder leerlo. Un diseño que solo funciona a un tamaño oculta el contenido o lo superpone. Diseñe para una vista de 320 px de ancho y deje que los contenedores crezcan con su texto en lugar de fijar su altura.

- A 320 px, el contenido se desplaza en una sola dirección; las tablas de datos, los mapas y los diagramas pueden desplazarse en horizontal dentro de su propio recuadro.
- Deje espacio para el texto traducido, que puede ser un tercio más largo que el inglés.
- No desactive el zoom en los dispositivos móviles.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Mantener el movimiento tranquilo y bajo el control del usuario

El contenido que se mueve, parpadea o se desplaza aparta la vista de la tarea, dificulta la lectura a las personas con problemas de atención o de lectura, y los movimientos amplios pueden marear a las personas con trastornos vestibulares. Todo lo que se mueva solo durante más de cinco segundos necesita una forma de pausarlo, detenerlo u ocultarlo, y nada puede destellar más de tres veces por segundo.

- Dé a los carruseles y a los videos de reproducción automática un botón de pausa visible, y no los inicie con sonido.
- Respete el ajuste de movimiento reducido con una alternativa más tranquila, no solo con una animación más corta.
- Use el movimiento para explicar un cambio, no para decorar.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
