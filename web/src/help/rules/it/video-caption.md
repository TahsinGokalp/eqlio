---
title: Fornisci i sottotitoli per i video
criteria: 1.2.2
---

## Che cosa significa

Un elemento `<video>` non ha un elemento `<track>` con `kind="captions"`. Se il video contiene parlato o suoni importanti, chi non può sentire l'audio non ha modo di seguirlo.

I sottotitoli mostrano le parole pronunciate come testo sincronizzato con il video, e indicano anche i suoni che contano, come musica, risate o un campanello. I sottotitoli che traducono solo i dialoghi non sono la stessa cosa, perché presuppongono che lo spettatore possa sentire gli altri suoni.

## Chi ne è colpito

- Le persone sorde e con ipoacusia.
- Chi guarda senza audio, per esempio in biblioteca, sui mezzi pubblici o con un altoparlante guasto.
- Chi non padroneggia la lingua parlata, o capisce meglio leggendo.
- Le persone con alcune disabilità cognitive o dell'attenzione, che traggono vantaggio dal vedere e sentire le parole.

## Come correggere

1. Crea un file di sottotitoli, di solito in formato WebVTT, che copra tutto il parlato, i cambi di chi parla e i suoni importanti.
2. Aggiungilo al video con `<track kind="captions" src="…" srclang="…" label="…">`. Aggiungi `default` se i sottotitoli devono essere attivi fin dall'inizio.
3. Confronta i sottotitoli con l'audio: i sottotitoli automatici contengono spesso errori e vanno revisionati.
4. Se il video non ha audio, o non ha suoni significativi, i sottotitoli non servono; indicalo come muto o dichiara che non ha audio.
5. Se il video è esso stesso un tipo di media alternativo a un testo già presente nella pagina, ed è chiaramente indicato come tale, i sottotitoli non sono richiesti.

La verifica cerca solo una traccia di sottotitoli. Non può dire se i sottotitoli siano accurati, completi o sincronizzati, e non vede i sottotitoli impressi nell'immagine. Deve esaminarli una persona.

## Esempi

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.it.vtt" srclang="it" label="Italiano" default>
</video>
```
