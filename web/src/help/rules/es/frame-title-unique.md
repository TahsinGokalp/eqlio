---
title: Dar a cada marco un título que lo distinga de los demás
criteria: 4.1.2
---

## Qué significa

Dos o más elementos `<iframe>` o `<frame>` de la página comparten el mismo nombre accesible, normalmente el mismo atributo `title`. Los lectores de pantalla pueden enumerar todos los marcos de una página y permitir saltar directamente a uno. Cuando varias entradas de esa lista dicen lo mismo, por ejemplo "Contenido incrustado" tres veces, la persona tiene que entrar en cada una para saber qué contiene.

El nombre de un marco funciona como el letrero de una puerta. Solo ayuda si los letreros de puertas distintas son distintos. La comprobación compara los nombres y señala los duplicados exactos. No puede saber si dos nombres distintos siguen siendo demasiado imprecisos para distinguirlos, como "Video" y "Reproductor de video"; eso requiere el criterio de una persona.

Si dos marcos cargan realmente el mismo contenido, darles el mismo nombre puede ser correcto. En ese caso, pregúntese si hace falta que los dos marcos estén en la página.

## A quién afecta

- Los usuarios de lector de pantalla que recorren una lista de marcos o pasan de un marco a otro.
- Los usuarios de control por voz, que pueden decir el nombre de un marco para llevar el foco a él.
- Las personas con discapacidad cognitiva, que se benefician de etiquetas claras y distintas para cada zona de una página.

## Cómo corregirlo

1. Localice los marcos que comparten un nombre y averigüe qué contiene realmente cada uno.
2. Reescriba cada `title` para que describa ese marco en concreto: "Mapa de nuestra oficina de Berlín" y "Mapa de nuestra oficina de Múnich" en lugar de "Mapa" dos veces.
3. Mantenga los títulos cortos y ponga primero la palabra que los distingue, para que las personas oigan la diferencia enseguida.
4. Si los marcos se generan a partir de una plantilla, pase a la plantilla el tema concreto en lugar de una cadena fija.
5. Si también hay un `aria-label` o un `aria-labelledby`, recuerde que se impone a `title`; haga que ese nombre también sea único.

## Ejemplos

```html incorrect
<iframe src="https://video.example/v/123" title="Video"></iframe>
<iframe src="https://video.example/v/456" title="Video"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Video: configurar su cuenta"></iframe>
<iframe src="https://video.example/v/456" title="Video: invitar a su equipo"></iframe>
```
