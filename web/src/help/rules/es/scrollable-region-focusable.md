---
title: Hacer que las zonas desplazables se puedan alcanzar con el teclado
criteria: 2.1.1, 2.1.3
---

## Qué significa

Un elemento de la página tiene su propia barra de desplazamiento, porque su contenido es más grande que la caja y su `overflow` tiene el valor `auto` o `scroll`. Pero ni el elemento ni nada de lo que contiene puede recibir el foco del teclado.

Los usuarios de ratón y de pantallas táctiles pueden desplazar la zona, pero los usuarios de teclado no pueden mover el foco hasta ella, así que las teclas de flecha y Avance de página desplazan en su lugar toda la página. El contenido que queda cortado no se puede leer nunca. Algunos navegadores ya hacen enfocables por sí solos estas zonas, pero no todos, así que la página no debe contar con ello.

## A quién afecta

- Los usuarios de teclado, que no pueden desplazar la zona para ver el contenido oculto.
- Las personas con discapacidad motriz que usan pulsadores u otros medios de entrada similares al teclado.
- Los usuarios de lectores de pantalla, que pueden no saber que la zona se desplaza ni qué contiene.

## Cómo corregirlo

1. Añada `tabindex="0"` al elemento desplazable para que los usuarios de teclado puedan darle el foco y desplazarlo con las teclas de flecha.
2. Dele un nombre y un rol para que los lectores de pantalla anuncien qué es, por ejemplo `role="region"` con `aria-label` o con `aria-labelledby` apuntando a su encabezado.
3. Asegúrese de que el contorno del foco se vea claramente en el elemento.
4. Si la zona contiene enlaces o campos de formulario, compruebe que al darles el foco también se desplaza hasta la vista la parte oculta; si todo el contenido se puede alcanzar así, no hace falta una parada de tabulación adicional.
5. Pregúntese si el desplazamiento interior es realmente necesario. Dejar que el contenido crezca con la página suele ser más sencillo para todos.

La comprobación encuentra zonas desplazables sin ningún elemento enfocable. No puede saber si se puede alcanzar cada parte del contenido, así que pruebe con el teclado.

## Ejemplos

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Términos y condiciones …</p>
  <p>Más texto que no cabe …</p>
</div>
```

```html correct
<h2 id="terms-heading">Términos y condiciones</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Términos y condiciones …</p>
  <p>Más texto que no cabe …</p>
</div>
```
