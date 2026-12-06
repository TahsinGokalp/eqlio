---
title: Dai un nome a ogni misuratore
criteria: 1.1.1
---

## Cosa significa

Un elemento con `role="meter"` non ha un nome accessibile. Un misuratore mostra una misura all'interno di un intervallo noto, come lo spazio occupato sul disco, il livello della batteria o la sicurezza di una password. Visivamente la barra e il suo colore raccontano tutto, ma la tecnologia assistiva può comunicare solo il numero, quindi senza un nome uno screen reader dice qualcosa come "misuratore, 70 percento" senza indicare cosa viene misurato.

Quando una pagina ha più di un misuratore, il problema cresce: l'utente sente diversi numeri e non riesce a distinguerli.

La verifica trova i misuratori senza alcun nome. Non può giudicare se il nome aggiunto spiega bene la misura, né se il valore stesso viene comunicato in modo utile.

## Chi ne risente

- Gli utenti di screen reader, che sentono un valore senza sapere a cosa si riferisce.
- Gli utenti di display braille, che ricevono lo stesso numero senza contesto.
- Le persone con disabilità cognitive che usano strumenti di lettura per capire la grafica sullo schermo.

## Come correggere

1. Se il misuratore ha un'etichetta visibile, dai all'etichetta un `id` e collegala con `aria-labelledby` sul misuratore.
2. Se non c'è un'etichetta visibile, aggiungi un `aria-label` che indichi la misura, per esempio "Spazio di archiviazione usato".
3. Valuta di usare invece l'elemento nativo `<meter>`, con un'etichetta collegata tramite `<label for>`.
4. Se il numero da solo non è significativo, aggiungi `aria-valuetext` con una versione leggibile, per esempio "7 GB su 10".
5. Non usare un misuratore per l'avanzamento di un'attività; a questo serve `progressbar`.

## Esempi

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Spazio di archiviazione usato</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 GB su 10">
  <div class="fill" style="width: 70%"></div>
</div>
```
