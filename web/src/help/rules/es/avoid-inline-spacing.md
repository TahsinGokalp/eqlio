---
title: Permitir que los usuarios cambien el espaciado del texto definido en estilos en línea
criteria: 1.4.12
---

## Qué significa

Un elemento define `line-height`, `letter-spacing` o `word-spacing` en su atributo `style` y lo marca con `!important`. Los estilos en línea marcados como importantes se imponen a casi cualquier hoja de estilos del usuario, extensión del navegador o herramienta de lectura, así que las personas que necesitan un espaciado mayor para leer con comodidad no pueden cambiarlo en este texto.

WCAG espera que las personas puedan aumentar el interlineado a 1,5 veces el tamaño de la fuente, el espaciado entre párrafos a 2 veces, el espaciado entre letras a 0,12 veces y el espaciado entre palabras a 0,16 veces sin perder contenido ni funcionalidad. Eso solo es posible si la página no bloquea esos valores.

La comprobación automática solo examina los atributos `style` en línea. No puede ver las reglas `!important` de sus hojas de estilos, y no prueba si el texto se superpone o se corta cuando aumenta el espaciado. Pruebe un bookmarklet de espaciado del texto o una hoja de estilos del usuario para comprobar toda la página.

## A quién afecta

- Las personas con dislexia, que a menudo leen con más facilidad con más espacio entre letras, palabras y líneas.
- Las personas con baja visión, que pueden combinar un espaciado mayor con el zoom.
- Las personas con discapacidad cognitiva, que se benefician de un texto menos apretado.

## Cómo corregirlo

1. Quite `!important` de las declaraciones en línea de `line-height`, `letter-spacing` y `word-spacing`.
2. Mejor aún, pase el espaciado a su hoja de estilos, donde es más fácil de gestionar y de cambiar.
3. Evite las alturas fijas en los contenedores de texto, para que las líneas puedan ajustarse y la caja pueda crecer cuando aumenta el espaciado.
4. Evite `overflow: hidden` en las cajas de texto, salvo que esté seguro de que el contenido sigue cabiendo con un espaciado mayor.
5. Pruebe con los valores de espaciado indicados arriba y compruebe que ningún texto se corta, se superpone ni queda oculto.

## Ejemplos

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  La entrega tarda de tres a cinco días hábiles.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  La entrega tarda de tres a cinco días hábiles.
</p>
```
