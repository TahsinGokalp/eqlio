---
title: Metti direttamente negli elenchi solo elementi dell'elenco
criteria: 1.3.1
---

## Che cosa significa

Un elemento `<ul>` o `<ol>` ha un figlio diretto che non è un `<li>`. Gli elenchi possono contenere solo elementi `<li>`, oltre agli elementi non visualizzati `<script>` e `<template>`. Qualsiasi altra cosa, come un `<div>`, un `<p>`, del testo semplice o un `<li>` il cui ruolo è stato cambiato con ARIA, rompe la struttura.

Gli screen reader annunciano un elenco con il numero dei suoi elementi ("elenco, 5 elementi") e permettono di spostarsi da un elemento all'altro. Quando la struttura è rotta, il conteggio può essere sbagliato, parte del contenuto può essere saltata o letta fuori dall'elenco, e lo spostamento tra gli elementi non funziona più come previsto.

La verifica guarda solo il markup. Non può dire se il contenuto debba essere un elenco, quindi una persona dovrebbe confermare che la struttura dell'elenco corrisponda a ciò che viene mostrato.

## Chi ne è colpito

- Chi usa uno screen reader, che si affida all'annuncio degli elenchi e al conteggio degli elementi per capire gruppi di contenuti correlati.
- Chi usa un display braille, per cui la struttura dell'elenco determina come viene presentato il contenuto.
- Chi usa modalità di lettura o fogli di stile personalizzati, che dipendono da un markup corretto.

## Come correggere

1. Assicurati che ogni figlio diretto di `<ul>` e `<ol>` sia un `<li>`.
2. Sposta gli elementi contenitori come `<div>` dentro il `<li>` invece che intorno.
3. Se un'intestazione o una nota appartiene all'intero elenco, mettila prima dell'elenco, non al suo interno.
4. Non cambiare il ruolo di un `<li>` o dell'elenco stesso con `role="presentation"` o un altro ruolo, a meno che tu non voglia togliere di proposito il significato di elenco.
5. Se un framework inserisce elementi contenitori intorno a ogni elemento, configuralo perché generi direttamente il `<li>` o metta il contenitore all'interno dell'elemento.
6. Se il contenuto non è davvero un elenco, usa altri elementi invece di forzarlo in un elenco.

## Esempi

```html incorrect
<ul>
  <h3>Orari di apertura</h3>
  <div><li>Dal lunedì al venerdì: dalle 9:00 alle 18:00</li></div>
  <li>Sabato: dalle 10:00 alle 14:00</li>
</ul>
```

```html correct
<h3>Orari di apertura</h3>
<ul>
  <li>Dal lunedì al venerdì: dalle 9:00 alle 18:00</li>
  <li>Sabato: dalle 10:00 alle 14:00</li>
</ul>
```
