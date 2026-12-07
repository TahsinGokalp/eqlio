---
title: Usa solo attributi ARIA adatti al ruolo dell'elemento
criteria: 4.1.2
---

## Cosa significa

Un elemento ha un attributo `aria-*` che il suo ruolo non supporta. Ogni ruolo, che derivi dall'elemento HTML stesso o da un attributo `role`, ha un insieme di stati e proprietà che hanno senso per esso. Un pulsante può essere premuto, una casella di controllo può essere selezionata, una scheda può essere attiva, ma un pulsante non può essere "selezionato" e un'intestazione non può essere "espansa".

Quando un attributo non appartiene al ruolo, i browser e la tecnologia assistiva di solito lo ignorano. L'autore voleva comunicare qualcosa, per esempio uno stato attivo/disattivo, ma l'utente non lo sente mai. In alcune combinazioni il risultato è peggiore: uno screen reader può annunciare un insieme confuso di stati che non corrisponde a ciò che appare sullo schermo.

La verifica confronta ogni attributo con l'elenco di quelli consentiti per il ruolo. Non può sapere quale fosse la tua intenzione, quindi devi decidere se a essere sbagliato è l'attributo o il ruolo.

## Chi ne risente

- Gli utenti di screen reader, che perdono informazioni sullo stato o sentono stati che non hanno senso per il controllo.
- Gli utenti di display braille, che ricevono le stesse informazioni mancanti o contraddittorie.
- Gli utenti del controllo vocale e dei sensori (switch), i cui strumenti si basano su ruoli e stati per descrivere e azionare i controlli.

## Come correggere

1. Verifica quale ruolo ha l'elemento. Senza un attributo `role` è il ruolo predefinito dell'elemento, per esempio `button` per `<button>`.
2. Decidi cosa vuoi esprimere. Se un pulsante di attivazione deve indicare "attivo" o "disattivo", l'attributo supportato è `aria-pressed`, non `aria-checked`.
3. Sostituisci l'attributo con quello supportato dal ruolo, oppure rimuovilo se non c'è nulla da comunicare.
4. Se il widget si comporta davvero come un controllo diverso, cambia il ruolo (o meglio l'elemento) di conseguenza, per esempio una vera casella di controllo invece di un pulsante con uno stato selezionato.
5. Gli attributi globali come `aria-label`, `aria-describedby` e `aria-hidden` sono consentiti sulla maggior parte dei ruoli; questa regola riguarda di solito gli attributi di stato.
6. Prova il risultato con uno screen reader per confermare che lo stato venga annunciato e si aggiorni quando cambia.

## Esempi

```html incorrect
<button type="button" aria-checked="true">Grassetto</button>
<h2 aria-expanded="false">Dettagli di spedizione</h2>
```

```html correct
<button type="button" aria-pressed="true">Grassetto</button>
<h2><button type="button" aria-expanded="false">Dettagli di spedizione</button></h2>
```
