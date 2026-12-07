---
title: Dai a ogni immagine un'alternativa testuale
criteria: 1.1.1
---

## Che cosa significa

Un elemento `<img>` non ha un'alternativa testuale che la tecnologia assistiva possa leggere: non ha un attributo `alt`, e nemmeno `aria-label`, `aria-labelledby` o `title`. Senza alternativa, uno screen reader ripiega sul nome del file, oppure salta l'immagine e lascia un vuoto che l'utente non può vedere.

Ogni immagine richiede una decisione. Se porta un'informazione, l'alternativa dice qual è quell'informazione. Se è solo decorativa, un `alt=""` vuoto dice alla tecnologia assistiva di ignorarla.

## Chi ne è colpito

- Le persone cieche e ipovedenti che usano uno screen reader o un display braille.
- Chi naviga con le immagini disattivate, o con una connessione lenta in cui le immagini non si caricano.
- Chi usa il controllo vocale, che ha bisogno di un nome da pronunciare quando un'immagine è un link o un pulsante.

## Come correggere

1. Aggiungi un attributo `alt` a ogni `<img>`.
2. Per un'immagine informativa, descrivine lo scopo in poche parole, non l'aspetto: "Logo dell'azienda" è meno utile del nome dell'azienda.
3. Per un'immagine dentro un link o un pulsante senza altro testo, descrivi dove porta il link o che cosa fa il pulsante.
4. Per un'immagine puramente decorativa, usa `alt=""` (senza spazio tra le virgolette), oppure spostala nel CSS.
5. Non iniziare con "Immagine di" o "Foto di": gli screen reader annunciano già che si tratta di un'immagine.
6. Se un grafico o un diagramma richiede più di una frase, mantieni breve l'`alt` e dai la descrizione completa nel testo accanto.

## Esempi

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Panificio Northwind">
<a href="/cart"><img src="/icons/cart.svg" alt="Carrello"></a>
<img src="/images/divider.png" alt="">
```
