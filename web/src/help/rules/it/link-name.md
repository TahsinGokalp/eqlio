---
title: Dai a ogni link un testo che dica dove porta
criteria: 2.4.4, 4.1.2
---

## Che cosa significa

Un link non ha un nome accessibile. Può contenere solo un'immagine senza testo `alt`, un'icona di un font di icone o un SVG senza etichetta, oppure niente del tutto. Lo screen reader annuncia allora "link" ed eventualmente l'indirizzo, e l'utente non ha modo di sapere dove porta.

I link sono uno dei modi principali per muoversi in un sito. Chi usa uno screen reader spesso si fa mostrare l'elenco di tutti i link di una pagina e ne sceglie uno, quindi ogni nome di link deve avere senso, idealmente anche fuori dal contesto.

La verifica può trovare i link senza alcun nome. Non può giudicare se un nome come "Clicca qui" o "Altro" sia abbastanza chiaro; questi superano la verifica ma dovrebbero essere esaminati da una persona, soprattutto quando più link della pagina hanno lo stesso testo vago.

## Chi ne è colpito

- Chi usa uno screen reader, che non sente nulla di utile quando raggiunge il link.
- Chi usa il controllo vocale, che ha bisogno di un nome da pronunciare per seguire il link.
- Chi usa la tastiera ed è ipovedente, che può ingrandire la pagina e vedere solo una parte del contesto intorno a un link.
- Le persone con disabilità cognitive, che traggono vantaggio da un testo del link che indica chiaramente la destinazione.

## Come correggere

1. Metti un testo descrittivo dentro l'elemento `<a>`: "Scarica la relazione annuale 2024" invece di "Scarica".
2. Per un link immagine, dai all'`<img>` un `alt` che descriva la destinazione o l'azione.
3. Per un link a icona, aggiungi un testo nascosto visivamente dentro il link, o un `aria-label` sull'`<a>`, e nascondi l'icona stessa con `aria-hidden="true"`.
4. Evita più link con lo stesso testo che portano a posti diversi. Rendi ciascuno specifico, oppure aggiungi un contesto che faccia parte del nome.
5. Rimuovi gli elementi `<a>` vuoti rimasti da modelli o ancore.
6. Assicurati che il link abbia un `href`; un `<a>` senza `href` non è affatto un link.

## Esempi

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Il tuo account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Biblioteca del Lago, pagina iniziale"></a>
```
