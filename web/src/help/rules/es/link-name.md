---
title: Dar a cada enlace un texto que diga adónde lleva
criteria: 2.4.4, 4.1.2
---

## Qué significa

Un enlace no tiene nombre accesible. Puede contener solo una imagen sin texto `alt`, una fuente de iconos o un SVG sin etiqueta, o nada en absoluto. Un lector de pantalla anuncia entonces "enlace" y quizá la dirección, y el usuario no tiene forma de saber adónde lleva.

Los enlaces son una de las principales formas de moverse por un sitio. Los usuarios de lectores de pantalla a menudo abren una lista de todos los enlaces de una página y eligen uno de ella, así que el nombre de cada enlace tiene que tener sentido, idealmente incluso fuera de contexto.

La comprobación puede encontrar enlaces sin ningún nombre. No puede juzgar si un nombre como "Haga clic aquí" o "Más" es suficientemente claro; estos superan la comprobación, pero una persona debe revisarlos, sobre todo cuando varios enlaces de la página comparten el mismo texto impreciso.

## A quién afecta

- Los usuarios de lectores de pantalla, que no oyen nada útil cuando llegan al enlace.
- Los usuarios del control por voz, que necesitan un nombre que decir para seguir el enlace.
- Los usuarios de teclado con baja visión, que pueden usar el zoom y ver solo una parte del contexto que rodea un enlace.
- Las personas con discapacidad cognitiva, a quienes les ayuda un texto de enlace que indique claramente el destino.

## Cómo corregirlo

1. Ponga un texto descriptivo dentro del elemento `<a>`: "Descargar el informe anual de 2024" en lugar de "Descargar".
2. Para un enlace de imagen, dé al `<img>` un `alt` que describa el destino o la acción.
3. Para un enlace de icono, añada un texto oculto visualmente dentro del enlace, o un `aria-label` en el `<a>`, y oculte el propio icono con `aria-hidden="true"`.
4. Evite que varios enlaces con el mismo texto apunten a lugares distintos. Haga que cada uno sea específico, o añada un contexto que forme parte del nombre.
5. Elimine los elementos `<a>` vacíos que hayan quedado de plantillas o anclas.
6. Asegúrese de que el enlace tenga un `href`; un `<a>` sin él no es un enlace.

## Ejemplos

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Su cuenta"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Inicio de la Biblioteca Lakeside"></a>
```
