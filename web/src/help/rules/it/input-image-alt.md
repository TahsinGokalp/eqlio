---
title: Dai ai pulsanti immagine un testo alternativo che dica che cosa fanno
criteria: 1.1.1, 4.1.2
---

## Che cosa significa

Un `<input type="image">` non ha un'alternativa testuale. Questo tipo di input è un pulsante di invio disegnato con un'immagine, quindi l'immagine è l'unica etichetta che ha. Senza un attributo `alt` (o un `aria-label` o `aria-labelledby`), la tecnologia assistiva non ha nulla da annunciare tranne "pulsante", oppure legge il nome del file dell'immagine.

Poiché l'immagine fa da pulsante, il suo testo alternativo deve descrivere l'azione, non l'immagine. Un'icona a forma di lente d'ingrandimento deve essere annunciata come "Cerca", non come "Lente d'ingrandimento".

La verifica può trovare un'alternativa mancante o vuota. Non può giudicare se il testo corrisponda a ciò che il pulsante fa davvero, quindi una persona dovrebbe esaminarlo.

## Chi ne è colpito

- Le persone cieche e ipovedenti che usano uno screen reader o un display braille.
- Chi usa il controllo vocale, che ha bisogno di un nome da pronunciare per attivare il pulsante.
- Chi naviga con le immagini disattivate, o le cui immagini non si caricano, e altrimenti vedrebbe un controllo vuoto.
- Le persone con disabilità cognitive, che traggono vantaggio da una parola d'azione chiara.

## Come correggere

1. Aggiungi un attributo `alt` a ogni `<input type="image">`.
2. Scrivi l'azione che il pulsante esegue: "Cerca", "Accedi", "Vai alla cassa".
3. Se l'immagine contiene del testo, includi quel testo in `alt`.
4. Non usare `alt=""`. A differenza di un'immagine decorativa, un pulsante immagine ha sempre bisogno di un nome, perché è un controllo.
5. Valuta di usare un `<button type="submit">` con un `<img>` o un SVG in linea al suo interno; è più facile da formattare e da etichettare.

## Esempi

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Termini di ricerca">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Termini di ricerca">
  <input type="image" src="/icons/magnifier.svg" alt="Cerca">
</form>
```
