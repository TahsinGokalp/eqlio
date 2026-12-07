---
title: Usa ID univoci per gli elementi a cui fanno riferimento etichette e ARIA
criteria: 4.1.2
---

## Cosa significa

Due o più elementi della pagina hanno lo stesso `id`, e quell'`id` è usato da un `<label for>` o da un attributo ARIA come `aria-labelledby`, `aria-describedby` o `aria-controls`. Un `id` deve identificare un solo elemento. Quando non è così, il browser ne sceglie solo uno, di solito il primo, e il riferimento può finire sull'elemento sbagliato.

Il risultato è un campo del modulo con l'etichetta sbagliata, un pulsante descritto da un messaggio che non lo riguarda, o un controllo che punta al pannello sbagliato. Sullo schermo non sembra esserci nulla di strano, ma la tecnologia assistiva comunica agli utenti qualcosa di diverso da ciò che vedono.

La verifica automatica trova i valori `id` ripetuti a cui si fa riferimento. Non può dire quale elemento doveva essere la destinazione; devi deciderlo in base al contenuto.

## Chi ne risente

- Gli utenti di screen reader, che possono sentire un'etichetta o una descrizione che appartiene a un altro campo.
- Gli utenti del controllo vocale, che possono pronunciare l'etichetta visibile e scoprire che il nome che il browser associa al campo è diverso.
- Le persone che fanno clic su un'etichetta per portare il focus su un campo o selezionarlo, quando il clic finisce su un altro campo.

## Come correggere

1. Cerca nella pagina ogni `id` segnalato e trova tutti gli elementi che lo usano.
2. Dai a ogni elemento un `id` proprio e aggiorna i valori `for`, `aria-labelledby`, `aria-describedby` o `aria-controls` che vi fanno riferimento.
3. Quando lo stesso componente compare più volte, genera i valori `id` nel codice (per esempio con un contatore o una funzione del framework) invece di scriverli in modo fisso.
4. Controlla che le copie nascoste, come una versione mobile e una desktop dello stesso modulo, non riutilizzino gli stessi valori `id`.
5. Prova i campi corretti con uno screen reader per confermare che ognuno annunci l'etichetta giusta.

## Esempi

```html incorrect
<label for="qty">Quantità di tazze</label>
<input id="qty" type="number">
<label for="qty">Quantità di piatti</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Quantità di tazze</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Quantità di piatti</label>
<input id="qty-plates" type="number">
```
