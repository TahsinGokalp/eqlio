---
title: Dai un nome agli elementi contrassegnati come immagini
criteria: 1.1.1
---

## Che cosa significa

Un elemento ha `role="img"` ma nessuna alternativa testuale: non ha `aria-label`, `aria-labelledby` né `title`. Il ruolo dice alla tecnologia assistiva di trattare l'elemento e tutto ciò che contiene come un'unica immagine, quindi il testo o gli elementi figli al suo interno vengono nascosti. Senza un nome, uno screen reader annuncia "immagine" e nient'altro.

Succede spesso con icone disegnate in CSS, immagini di sfondo, valutazioni a stelle, emoji e gruppi di forme che insieme compongono un'unica immagine.

## Chi ne è colpito

- Le persone cieche e ipovedenti che usano uno screen reader o un display braille.
- Chi usa il controllo vocale, che ha bisogno di un nome per riferirsi all'immagine.
- Chi usa strumenti che leggono ad alta voce il contenuto della pagina.

## Come correggere

1. Aggiungi `aria-label` con una breve descrizione di ciò che l'immagine comunica all'utente, come "Valutazione 4 su 5".
2. Se un testo visibile nella pagina la descrive già, usa `aria-labelledby` con l'`id` di quel testo.
3. Se l'elemento è decorativo, rimuovi `role="img"` e nascondilo con `aria-hidden="true"` invece di dargli un nome vuoto.
4. Se l'elemento è una vera immagine, valuta di usare un elemento `<img>` con `alt` invece di un ruolo.
5. Evita di affidarti al solo `title`: non viene mostrato a chi usa la tastiera o lo schermo touch, e alcuni screen reader lo ignorano.

La verifica può dire se esiste un nome. Non può dire se il nome comunichi ciò che una persona vedente ricava dall'immagine; deve verificarlo una persona.

## Esempi

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Valutazione 4 su 5"></div>
<span role="img" aria-label="Festa">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
