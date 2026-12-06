---
title: No reproducir sonido automáticamente sin una forma de detenerlo
criteria: 1.4.2
---

## Qué significa

Un elemento `<video>` o `<audio>` tiene el atributo `autoplay` y reproduce sonido durante más de tres segundos al abrirse la página, y el elemento no tiene ningún control para pausarlo o bajar el volumen.

El sonido que empieza solo compite con todo lo demás que el usuario está escuchando. A los usuarios de lectores de pantalla puede taparles la voz de la que dependen para encontrar precisamente el control que lo detendría.

## A quién afecta

- Los usuarios de lectores de pantalla, cuya salida de voz queda tapada por el sonido de la página.
- Las personas con discapacidades cognitivas o de atención, a quienes un sonido inesperado distrae con facilidad.
- Las personas con audífonos o con sensibilidad al ruido.
- Cualquier persona que esté en un lugar silencioso, en el trabajo o en un espacio público.

## Cómo corregirlo

1. Elimine `autoplay` y deje que el usuario inicie la reproducción.
2. Si el contenido multimedia tiene que empezar solo, añada el atributo `muted` para que se reproduzca sin sonido hasta que el usuario lo active.
3. Añada el atributo `controls`, o sus propios botones de pausa y volumen claramente etiquetados y colocados antes del contenido multimedia, para que sean fáciles de encontrar.
4. Si el sonido es breve, manténgalo por debajo de tres segundos y no lo repita en bucle.
5. Asegúrese de que el control detenga solo el sonido de la página, no el volumen de todo el dispositivo.

La comprobación examina los atributos del elemento y, cuando puede, la duración del contenido multimedia. No siempre puede saber la duración de antemano, ni si un control personalizado situado en otra parte de la página detiene el sonido, así que puede pedirle que lo confirme a mano.

## Ejemplos

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
