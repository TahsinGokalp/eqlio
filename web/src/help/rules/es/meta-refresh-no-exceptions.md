---
title: No volver a cargar ni redirigir nunca la página con un temporizador
criteria: 2.2.4, 3.2.5
---

## Qué significa

La página tiene un elemento `<meta http-equiv="refresh">` con un retardo. Pasados esos segundos, el navegador vuelve a cargar la página o lleva al usuario a otra dirección, sin que el usuario lo haya pedido.

El nivel A ya señala un temporizador así cuando es inferior a 20 horas. El nivel AAA no admite ninguna excepción: las interrupciones deben depender del usuario (2.2.4 Interrupciones), y la página solo debe cambiar cuando el usuario lo pida (3.2.5 Cambios a petición). Por eso aquí se señala cualquier actualización con retardo, por largo que sea. Una redirección con un retardo de cero no se señala, porque ocurre antes de que el usuario empiece a usar la página.

Esta es una regla de nivel AAA. WCAG no recomienda exigir el nivel AAA como política general para sitios enteros, y los resultados de esta regla no cambian la puntuación.

## A quién afecta

- Los usuarios de lectores de pantalla, a quienes se devuelve al principio de la página y que tienen que empezar a escuchar de nuevo.
- Las personas que leen despacio o necesitan más tiempo, como las personas con discapacidad cognitiva o de aprendizaje.
- Las personas con discapacidad motriz, que pueden necesitar más tiempo para terminar un formulario o llegar a un enlace.
- Cualquier persona a la que interrumpan a mitad de una tarea y que, al volver, encuentra que la página ha cambiado.

## Cómo corregirlo

1. Elimine el elemento `<meta http-equiv="refresh">`.
2. Si la página se ha trasladado, use una redirección del servidor (una respuesta HTTP 301 o 302) en lugar de una temporizada.
3. Si el contenido necesita actualizarse, ofrezca al usuario un control visible para actualizarlo, o actualice solo la parte que ha cambiado cuando el usuario active las actualizaciones automáticas.

La comprobación solo examina el elemento `<meta>`. Los temporizadores iniciados por scripts no se detectan, así que revíselos a mano.

## Ejemplos

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Menú del día</title>
</head>
```

```html correct
<head>
  <title>Menú del día</title>
</head>
<body>
  <button type="button" id="refresh-menu">Mostrar el menú más reciente</button>
</body>
```
