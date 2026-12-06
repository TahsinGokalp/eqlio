---
title: Usa gli attributi ARIA solo dove il ruolo dell'elemento li consente
criteria: 4.1.2
---

## Cosa significa

Alcuni attributi ARIA sono consentiti su un elemento solo a determinate condizioni. Questa regola esamina due casi frequenti:

- Una casella di controllo nativa, `<input type="checkbox">`, ha un valore `aria-checked` che non corrisponde al suo stato reale. Il browser comunica già se la casella è selezionata, quindi `aria-checked` non aggiunge nulla e, quando non è aggiornato, fornisce alla tecnologia assistiva informazioni contraddittorie.
- Una riga di tabella (`<tr>`) usa, all'interno di una tabella normale, attributi che appartengono solo alle righe di una griglia ad albero, come `aria-expanded`, `aria-level`, `aria-posinset` o `aria-setsize`. Le righe di una tabella semplice non possono essere espanse né annidate, quindi questi attributi lì non sono supportati.

In entrambi i casi uno screen reader può annunciare lo stato sbagliato, oppure ignorare l'attributo, così l'informazione che l'autore voleva comunicare non arriva mai.

## Chi ne risente

- Gli utenti di screen reader, che possono sentire "non selezionata" per una casella selezionata, o non sapere che una riga può essere espansa.
- Gli utenti di display braille, che ricevono lo stesso stato sbagliato o mancante.
- Gli utenti del controllo vocale, i cui strumenti descrivono i controlli a partire dalle stesse informazioni.

## Come correggere

1. Sulle caselle di controllo native, rimuovi `aria-checked` e lascia che lo stato sia indicato dall'attributo e dalla proprietà `checked`. Per uno stato "parzialmente selezionato", imposta invece da script la proprietà `indeterminate` dell'elemento.
2. Se per qualche motivo devi mantenere `aria-checked`, assicurati che lo script lo aggiorni ogni volta che la casella cambia, così i due valori non sono mai in contrasto. Rimuoverlo è più semplice e più sicuro.
3. Per le righe di tabella che si espandono, si comprimono o si annidano, decidi se la tabella è davvero una griglia ad albero. Se lo è, imposta `role="treegrid"` sulla `<table>` e fornisci il comportamento da tastiera richiesto da una griglia ad albero.
4. Se la tabella è una semplice tabella di dati, rimuovi dalle righe gli attributi riservati agli alberi ed esponi il controllo mostra/nascondi come un pulsante all'interno di una cella, con `aria-expanded` su quel pulsante.
5. La verifica segnala l'incongruenza; una persona deve comunque confermare che lo stato rimanente corrisponda a ciò che appare sullo schermo.

## Esempi

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Inviami la newsletter</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Inviami la newsletter</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Fatture 2025</td><td>12 file</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Fatture 2025</button></td>
    <td>12 file</td>
  </tr>
</table>
```
