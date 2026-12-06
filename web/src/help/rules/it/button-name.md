---
title: Dai un nome accessibile a ogni pulsante
criteria: 4.1.2
---

## Cosa significa

Un elemento `<button>`, o un elemento con `role="button"`, non ha un nome accessibile. La tecnologia assistiva lo annuncia solo come "pulsante", quindi le persone non possono sapere cosa fa prima di premerlo.

Succede spesso con i pulsanti a icona: una "X" di chiusura disegnata con un SVG, l'icona di un menu hamburger, o un pulsante il cui unico contenuto è un'immagine senza testo `alt`. Succede anche quando l'etichetta esiste ma è nascosta con `aria-hidden="true"` o `display: none`.

La verifica automatica trova i pulsanti senza alcun nome. Non può giudicare se un nome è significativo; "Clicca", "Pulsante" o "Icona" superano la verifica ma non dicono nulla agli utenti. Leggi tu stesso i nomi.

## Chi ne risente

- Gli utenti di screen reader, che sentono "pulsante" senza alcuna indicazione sulla sua azione.
- Gli utenti del controllo vocale, che hanno bisogno di un nome da pronunciare per premere il pulsante.
- Le persone che usano l'elenco dei controlli del browser per spostarsi nella pagina, dove i pulsanti senza nome sembrano tutti uguali.

## Come correggere

1. Quando puoi, inserisci un testo visibile all'interno del pulsante. Aiuta tutti, non solo gli utenti della tecnologia assistiva.
2. Per un pulsante con la sola icona, aggiungi `aria-label` con l'azione ("Chiudi", "Apri il menu"), oppure includi un testo nascosto visivamente, e imposta `aria-hidden="true"` sull'icona decorativa.
3. Se il pulsante contiene un `<img>`, dai all'immagine un `alt` che descriva l'azione.
4. Per `<input type="button">` o `<input type="submit">`, imposta l'attributo `value`.
5. Indica l'azione, non l'icona: "Cerca", non "Lente d'ingrandimento".
6. Quando più pulsanti fanno cose simili, rendi distinto ogni nome, per esempio "Rimuovi Tazza blu" invece di cinque pulsanti "Rimuovi".

## Esempi

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Chiudi"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Cerca"></button>
```
