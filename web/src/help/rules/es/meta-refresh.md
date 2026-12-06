---
title: No volver a cargar ni redirigir la página con un temporizador
criteria: 2.2.1
---

## Qué significa

La página tiene un elemento `<meta http-equiv="refresh">` con un retardo. Pasados esos segundos, el navegador vuelve a cargar la página o lleva al usuario a otra dirección, y el usuario no tiene forma de impedirlo, retrasarlo ni pedir más tiempo.

Un cambio temporizado como este puede quitarle la página a alguien mientras todavía la está leyendo o rellenando un formulario. Pierde su lugar en la página, y lo que haya escrito puede desaparecer. Una redirección con un retardo de cero no se señala, porque ocurre antes de que el usuario empiece a usar la página. Los retardos de 20 horas o más tampoco se señalan, porque el límite de tiempo es lo bastante largo para no molestar a nadie.

## A quién afecta

- Los usuarios de lectores de pantalla, a quienes se devuelve al principio de la página y que tienen que empezar a escuchar de nuevo.
- Las personas que leen despacio o necesitan más tiempo, como las personas con discapacidad cognitiva o de aprendizaje.
- Las personas con discapacidad motriz, que pueden necesitar más tiempo para terminar un formulario o llegar a un enlace.
- Cualquier persona a la que interrumpan a mitad de una tarea y que, al volver, encuentra que la página ha cambiado.

## Cómo corregirlo

1. Elimine el elemento `<meta http-equiv="refresh">`.
2. Si la página se ha trasladado, use una redirección del servidor (una respuesta HTTP 301 o 302) en lugar de una temporizada.
3. Si el contenido necesita actualizarse, actualice con un script solo la parte que ha cambiado, y anuncie el cambio de forma discreta en lugar de volver a cargar toda la página.
4. Si realmente hace falta volver a cargar la página, ofrezca al usuario un control visible para hacerlo, o permítale desactivar la actualización automática, prolongarla o fijar un intervalo más largo antes de que empiece.
5. Si muestra un aviso de "será redirigido", ofrezca también un enlace que el usuario pueda seguir cuando esté listo.

La comprobación solo examina el elemento `<meta>`. Los temporizadores iniciados por scripts no se detectan, así que revíselos a mano.

## Ejemplos

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Resultados en directo</title>
</head>
```

```html correct
<head>
  <title>Resultados en directo</title>
</head>
<body>
  <button type="button" id="refresh-scores">Actualizar resultados</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Esta página se ha trasladado. <a href="/new-location">Ir a la nueva página</a>.</p>
```
