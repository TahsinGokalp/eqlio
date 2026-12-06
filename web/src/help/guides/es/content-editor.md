---
title: Accesibilidad para editores de contenido
summary: Encabezados, alternativas textuales, texto de los enlaces, tablas, lenguaje claro y publicación de documentos y videos.
---

Una plantilla accesible se puede llenar igualmente de contenido que deja fuera a las personas: una imagen sin alternativa textual, un enlace "haga clic aquí", una tabla hecha con espacios, un video sin subtítulos. Los editores deciden estas cosas a diario, normalmente en el editor de un sistema de gestión de contenidos y no en el código. Esta guía recoge lo que conviene revisar antes de publicar. Los ejemplos muestran el HTML que genera su editor; en la mayoría de los editores, esas mismas opciones son botones y campos. Cada sección enlaza con las reglas que lo comprueban y con los criterios de conformidad en los que se basan.

## Estructurar la página con un título y encabezados

Los usuarios de lectores de pantalla saltan de encabezado en encabezado para orientarse, igual que los lectores videntes echan un vistazo. Los encabezados solo ayudan cuando son encabezados de verdad, no texto en negrita, y cuando sus niveles muestran la estructura. El título de la página, que aparece en la pestaña del navegador, es lo primero que se anuncia.

- Dé a cada página un título único que empiece por lo propio de esa página: "Horario – Biblioteca Municipal".
- Use un único encabezado de primer nivel para el tema de la página y luego encabezados de segundo nivel para sus secciones, sin saltarse niveles.
- Elija el nivel de un encabezado por su lugar en la estructura, no por lo grande que se ve.

```html incorrect
<title>Página</title>
<p><b>Horario</b></p>
<h4>Festivos</h4>
```

```html correct
<title>Horario – Biblioteca Municipal</title>
<h1>Horario</h1>
<h2>Festivos</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Escribir alternativas textuales para las imágenes

Una alternativa textual sustituye a la imagen para las personas que no pueden verla. Escriba lo que la imagen transmite al lector en ese lugar, en una frase o menos; la misma foto puede necesitar un texto distinto en páginas distintas. Una imagen que solo decora lleva una alternativa vacía, para que los lectores de pantalla la omitan.

- No empiece por "Imagen de"; los lectores de pantalla ya dicen que se trata de una imagen.
- Para una imagen que es un enlace, diga adónde lleva el enlace.
- Para un gráfico o una infografía, dé una alternativa breve y ponga la información completa en el texto o en una tabla al lado.
- No ponga texto en las imágenes; si no hay más remedio, repítalo entero en la alternativa.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="Los doce miembros del equipo de soporte delante de la nueva oficina">
<img src="sales-chart.png" alt="Las ventas subieron cada trimestre de 2026; las cifras están en la tabla de abajo.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Hacer que el texto del enlace diga adónde lleva

Muchas personas recorren los enlaces de una página como una lista, sin el texto que los rodea. "Haga clic aquí", "Leer más" y las direcciones sin más suenan todos igual en esa lista. El texto del enlace, solo o junto con su frase, debe decir adónde lleva el enlace.

- Ponga dentro del enlace las palabras que dicen qué es el destino.
- Indique el formato y el tamaño de una descarga: "Informe anual (PDF, 2 MB)".
- Dé el mismo texto a los enlaces que llevan al mismo destino, y textos distintos a los que llevan a destinos distintos.

```html incorrect
<p>Nuestro informe anual ya está disponible. <a href="/report.pdf">Haga clic aquí</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Descargue el <a href="/report.pdf">informe anual 2026 (PDF, 2 MB)</a>.</p>
<a href="https://example.com/a/b?id=4031">Solicitud del carné de la biblioteca</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Usar tablas para los datos, con celdas de encabezado

Un lector de pantalla lee una tabla de datos celda a celda y anuncia el encabezado de cada columna y fila, siempre que la tabla tenga celdas de encabezado de verdad. Use las tablas solo para datos, nunca para colocar texto uno al lado de otro, y manténgalas sencillas.

- Marque como celdas de encabezado la primera fila y, cuando nombra las filas, la primera columna.
- Dé a la tabla un título o un encabezado justo antes que diga lo que muestra.
- Evite las celdas combinadas y las filas vacías usadas como separación; divida una tabla compleja en varias sencillas.

```html incorrect
<table>
  <tr><td><b>Día</b></td><td><b>Horario</b></td></tr>
  <tr><td>Lunes</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Horario</caption>
  <tr><th scope="col">Día</th><th scope="col">Horario</th></tr>
  <tr><th scope="row">Lunes</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Escribir con claridad y marcar el idioma

Un texto claro ayuda a todo el mundo, y a muchas personas más que a la mayoría: a las personas con discapacidades cognitivas o del aprendizaje, a quienes leen en una segunda lengua, a quienes tienen prisa. Los lectores de pantalla también necesitan saber el idioma del texto para pronunciarlo correctamente.

- Ponga primero la información más importante; use frases cortas y palabras de uso común.
- Explique las abreviaturas y los términos técnicos la primera vez que los use.
- Divida los textos largos con encabezados y listas.
- Cuando un pasaje está en un idioma distinto al de la página, marque su idioma; la mayoría de los editores tienen una opción para ello.

```html incorrect
<p>Las solicitudes deberán presentarse con posterioridad a la recepción de la documentación preceptiva remitida por el SAC.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Envíe su solicitud cuando el Servicio de Atención al Cliente le haya enviado los formularios.</p>
<p>Nuestro lema: <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Publicar documentos y videos con cuidado

Un PDF o un video forma parte de la página y necesita el mismo cuidado. Un PDF escaneado es solo una imagen de un texto; un video sin subtítulos deja fuera a todas las personas que no pueden oírlo.

- Prefiera una página web a un documento. Cuando publique un PDF, expórtelo como PDF etiquetado a partir de un original con encabezados, título, idioma y alternativas textuales.
- Dé a cada video con voz subtítulos revisados, no solo generados automáticamente, y una transcripción para el audio.
- Describa en el propio video, o en una audiodescripción, lo que se muestra y no se dice.
- No deje que el audio o el video empiecen a reproducirse solos con sonido.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.es.vtt" srclang="es" label="Español">
</video>
<p><a href="welcome-transcript.html">Transcripción del video de bienvenida</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
