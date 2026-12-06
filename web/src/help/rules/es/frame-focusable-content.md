---
title: Permitir que los usuarios de teclado lleguen al contenido de los marcos
criteria: 2.1.1
---

## Qué significa

Un `<iframe>` o un `<frame>` tiene `tabindex="-1"`, pero el documento que contiene tiene enlaces, botones, campos de formulario u otros elementos que pueden recibir el foco. Un `tabindex` negativo en un marco saca el marco del orden de tabulación, y en varios navegadores eso también significa que la tecla Tab nunca entra en el documento incrustado. Todo lo interactivo que hay dentro solo se puede usar entonces con el ratón o con la pantalla táctil.

Los autores suelen añadir `tabindex="-1"` para impedir que un contenido incrustado "robe" el foco, o porque suponen que el marco es decorativo. Si el marco contiene algo que una persona podría manejar, como un reproductor de video, un mapa, un formulario de pago o un chat, esa suposición deja fuera a los usuarios de teclado.

La comprobación solo puede examinar el interior de los marcos cuyo contenido puede leer. Un marco cargado desde otro origen puede omitirse, así que una persona sigue teniendo que recorrer con el tabulador los contenidos incrustados de terceros.

## A quién afecta

- Las personas que solo usan el teclado, entre ellas muchas con discapacidad motriz o temblores.
- Los usuarios de lector de pantalla, que se mueven por la página con el teclado y quizá nunca oigan los controles del marco.
- Las personas que usan pulsadores u otros dispositivos de entrada que funcionan como un teclado.
- Los usuarios avanzados que simplemente prefieren el teclado y pierden el acceso a una parte de la página.

## Cómo corregirlo

1. Quite `tabindex="-1"` del marco si su contenido tiene algo enfocable. Los marcos forman parte del orden de tabulación por sí mismos; rara vez necesitan un `tabindex`.
2. Si el marco debe ocultarse realmente a todo el mundo, ocúltelo por completo con el atributo `hidden` o con `display: none` en lugar de solo sacarlo del orden de tabulación.
3. Si el contenido incrustado es puramente decorativo y no tiene controles, asegúrese de que el documento del marco tampoco tiene elementos enfocables, para que no haga falta saltarse el marco.
4. Después del cambio, recorra la página con el tabulador y confirme que el foco entra en el marco, recorre sus controles en un orden lógico y vuelve a salir.
5. Para los contenidos incrustados de terceros, revise los ajustes del proveedor; algunos ofrecen una opción que mantiene sus controles accesibles con el teclado.

## Ejemplos

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Reservar una mesa"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Reservar una mesa"></iframe>
```
