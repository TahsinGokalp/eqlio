---
title: Mantener el contenido oculto fuera del orden del foco del teclado
criteria: 4.1.2
---

## Qué significa

Un elemento marcado con `aria-hidden="true"` todavía puede recibir el foco del teclado, ya sea porque es enfocable en sí mismo o porque contiene enlaces, botones, campos de formulario o elementos con un `tabindex` de cero o más. `aria-hidden` elimina contenido de lo que comunica la tecnología de apoyo, pero no impide que el navegador mueva el foco hasta él.

El resultado es una parada "fantasma" en el orden de tabulación. Un usuario de lector de pantalla pulsa Tab y llega a algo que se anuncia sin nombre ni rol, o que no se anuncia en absoluto. No puede saber qué tiene el foco ni qué pasará si pulsa Intro.

Esto suele deberse a menús fuera de la pantalla, carruseles que ocultan las diapositivas inactivas o contenido duplicado que se ocultó a los lectores de pantalla sin hacerlo también no enfocable.

## A quién afecta

- Los usuarios de lector de pantalla, que llegan a paradas del foco silenciosas o sin sentido.
- Los usuarios de teclado con baja visión, que pueden perder la pista del foco cuando este llega a contenido oculto o fuera de la pantalla.
- Los usuarios de control por voz, que quizá no puedan señalar el elemento que tiene el foco.

## Cómo corregirlo

1. Decida si el contenido debe ocultarse a todo el mundo. Si no debe verse en este momento, ocúltelo por completo con el atributo `hidden` o con `display: none`; así no necesita `aria-hidden` en absoluto.
2. Si el contenido sigue visible pero debe saltarse, haga que nada de su interior pueda recibir el foco: añada `tabindex="-1"` a los enlaces y controles personalizados y `disabled` a los campos de formulario, o use el atributo `inert` en el contenedor.
3. Si el contenido está pensado para usarse, quite `aria-hidden`.
4. Recuerde deshacer estos cambios cuando el contenido vuelva a estar activo, por ejemplo cuando se abre un menú o una diapositiva pasa a ser la actual.
5. La comprobación encuentra contenido enfocable dentro de zonas ocultas; recorra la página con el tabulador para confirmar que el foco nunca desaparece.

## Ejemplos

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Inicio</a>
  <a href="/contact">Contacto</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Inicio</a>
  <a href="/contact">Contacto</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Diapositiva anterior</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Diapositiva anterior</button>
</div>
```
