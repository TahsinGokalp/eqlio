---
title: Usa solo nomi di attributi ARIA esistenti
criteria: 4.1.2
---

## Cosa significa

Un elemento ha un attributo che inizia con `aria-` ma non è definito nella specifica ARIA. I browser trasmettono solo gli attributi che conoscono, quindi un attributo scritto male o inventato viene ignorato senza alcun avviso. Lo stato o la relazione che doveva descrivere non arriva mai alla tecnologia assistiva.

Nella maggior parte dei casi si tratta di errori di battitura (`aria-lable`, `aria-labeledby` con una sola "l"), di nomi inventati copiati da un progetto all'altro o di attributi di una vecchia bozza della specifica. A volte una libreria di componenti usa il prefisso `aria-` per le proprie impostazioni, con lo stesso effetto.

La verifica automatica confronta il nome di ogni attributo `aria-` con l'elenco della specifica. Non può sapere cosa intendevi scrivere, quindi devi decidere quale attributo esistente, se ce n'è uno, debba sostituirlo.

## Chi ne risente

- Gli utenti di screen reader, che perdono il nome, lo stato o la descrizione che l'attributo doveva fornire.
- Gli utenti del controllo vocale, quando l'attributo errato doveva dare un nome a un controllo.
- Gli sviluppatori che mantengono la pagina, che possono credere che l'elemento sia accessibile perché è presente un attributo ARIA.

## Come correggere

1. Esamina ogni attributo segnalato e trova il nome corretto. Le correzioni frequenti sono `aria-label`, `aria-labelledby` (con due "l"), `aria-describedby` e `aria-expanded`.
2. Se l'attributo non è affatto destinato alla tecnologia assistiva, rinominalo come attributo `data-`, per esempio `data-tooltip-position`.
3. Se nessun attributo esistente fa al caso tuo, cerca un elemento HTML nativo o un ruolo ARIA diverso invece di inventarne uno.
4. Dopo averlo rinominato, controlla che il valore sia valido per l'attributo corretto e che l'attributo sia consentito per il ruolo dell'elemento.
5. Fai attenzione al problema nei modelli e nei componenti condivisi, dove un solo errore di battitura può ripetersi su molte pagine.

## Esempi

```html incorrect
<input type="search" aria-lable="Cerca prodotti">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Chiudi la finestra di dialogo</span>
```

```html correct
<input type="search" aria-label="Cerca prodotti">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Chiudi la finestra di dialogo</span>
```
