---
title: Dai un nome a ogni barra di avanzamento
criteria: 1.1.1
---

## Cosa significa

Un elemento con `role="progressbar"` non ha un nome accessibile. Una barra di avanzamento mostra a che punto è un'attività, come un caricamento, un'installazione o un modulo in più passaggi. Gli utenti vedenti la capiscono dalla sua posizione e dal testo vicino. La tecnologia assistiva può comunicare il valore, ma senza un nome uno screen reader dice solo "barra di avanzamento, 45 percento", e l'utente non sa a quale attività si riferisce.

Questo conta soprattutto quando più cose si caricano contemporaneamente, o quando la barra di avanzamento compare dopo un'azione e l'utente deve sapere che è collegata a ciò che ha appena fatto.

La verifica trova le barre di avanzamento senza nome. Non può dire se il nome descrive chiaramente l'attività, né se il valore viene aggiornato man mano che l'attività procede.

## Chi ne risente

- Gli utenti di screen reader, che sentono una percentuale senza contesto.
- Gli utenti di display braille, che leggono lo stesso valore senza etichetta.
- Le persone con disabilità cognitive che si basano su etichette chiare per capire cosa succede nella pagina.

## Come correggere

1. Se c'è un testo visibile che descrive l'attività, dagli un `id` e collegalo con `aria-labelledby` sulla barra di avanzamento.
2. Se non c'è un testo visibile, aggiungi un `aria-label` come "Caricamento di report.pdf".
3. Valuta l'elemento nativo `<progress>`, con un'etichetta collegata tramite `<label for>`.
4. Mantieni aggiornato `aria-valuenow` man mano che l'attività avanza. Se l'avanzamento non può essere misurato, ometti `aria-valuenow`, così la barra viene comunicata come indeterminata.
5. Usa `aria-valuetext` quando un semplice numero non è chiaro, per esempio "Passaggio 2 di 4".
6. Quando l'attività termina, comunicalo all'utente, per esempio con un messaggio di stato, invece di lasciare che la barra scompaia in silenzio.

## Esempi

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="Caricamento di report.pdf">
  <div class="bar" style="width: 45%"></div>
</div>
```
