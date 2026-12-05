---
title: Ofrecer subtítulos para los videos
criteria: 1.2.2
---

## Qué significa

Un elemento `<video>` no tiene ningún elemento `<track>` con `kind="captions"`. Si el video contiene habla o sonidos importantes, las personas que no pueden oír el audio no tienen forma de seguirlo.

Los subtítulos muestran las palabras habladas como texto, sincronizado con el video, y también indican los sonidos que importan, como la música, las risas o un timbre. Los subtítulos que solo traducen los diálogos no son lo mismo, porque dan por hecho que el espectador puede oír los demás sonidos.

## A quién afecta

- Las personas sordas y con dificultades auditivas.
- Las personas que ven el video sin sonido, por ejemplo en una biblioteca, en el transporte público o con un altavoz averiado.
- Las personas que no dominan el idioma hablado, o que entienden mejor leyendo.
- Las personas con algunas discapacidades cognitivas o de atención, a quienes les ayuda ver y oír las palabras.

## Cómo corregirlo

1. Cree un archivo de subtítulos, normalmente en formato WebVTT, que cubra todo lo que se dice, los cambios de hablante y los sonidos importantes.
2. Añádalo al video con `<track kind="captions" src="…" srclang="…" label="…">`. Añada `default` si los subtítulos deben estar activados desde el principio.
3. Compare los subtítulos con el audio: los subtítulos automáticos suelen contener errores y hay que corregirlos.
4. Si el video no tiene audio, o ningún sonido significativo, los subtítulos no son necesarios; márquelo como silenciado o indique que no tiene sonido.
5. Si el video es en sí mismo una alternativa multimedia a un texto que ya está en la página, y se presenta claramente como tal, los subtítulos no son obligatorios.

La comprobación solo busca una pista de subtítulos. No puede saber si los subtítulos son exactos, completos o están sincronizados, y no ve los subtítulos incrustados en la imagen. Una persona tiene que revisarlos.

## Ejemplos

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.es.vtt" srclang="es" label="Español" default>
</video>
```
