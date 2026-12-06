---
title: Inserisci negli elenchi di descrizioni solo termini e descrizioni
criteria: 1.3.1
---

## Cosa significa

Un elemento `<dl>` contiene qualcosa che un elenco di descrizioni non può contenere. Un `<dl>` è un elenco di gruppi nome-valore: ogni gruppo ha uno o più termini `<dt>` seguiti da una o più descrizioni `<dd>`. Direttamente all'interno di un `<dl>` possono trovarsi solo elementi `<dt>` e `<dd>`, elementi `<div>` che racchiudono ciascuno un intero gruppo, e `<script>` o `<template>`.

Quando un `<p>`, uno `<span>`, un'intestazione o del testo libero si trova direttamente nell'elenco, o un `<dd>` compare prima di qualsiasi `<dt>`, la struttura è rotta. La tecnologia assistiva può indicare un numero di voci sbagliato, saltare contenuti o non riuscire ad associare i termini alle loro descrizioni.

La verifica automatica esamina la struttura del markup. Non può dire se un elenco di descrizioni sia la scelta giusta; una persona deve decidere se il contenuto è davvero un insieme di termini e valori.

## Chi ne risente

- Gli utenti di screen reader, che si basano sulla struttura dell'elenco per sapere quante voci ci sono e quale descrizione appartiene a quale termine.
- Gli utenti di display braille, che ricevono la stessa struttura in un'altra forma.
- Le persone che usano strumenti di lettura o di riformattazione che dipendono da un markup corretto.

## Come correggere

1. Assicurati che ogni figlio del `<dl>` sia un `<dt>`, un `<dd>`, un `<div>`, uno `<script>` o un `<template>`.
2. Disponi ogni gruppo nell'ordine giusto: prima il termine o i termini `<dt>`, poi la descrizione o le descrizioni `<dd>`.
3. Sposta intestazioni, paragrafi e altri contenuti fuori dal `<dl>`, oppure all'interno di un `<dd>`.
4. Se ti serve un contenitore per gli stili, usa un `<div>` attorno a un solo gruppo e inserisci al suo interno solo elementi `<dt>` e `<dd>`.
5. Se il contenuto non è un insieme di termini e valori, usa invece un semplice elenco o dei paragrafi.

## Esempi

```html incorrect
<dl>
  <h3>Spedizione</h3>
  <dd>Da 2 a 4 giorni lavorativi</dd>
  <dt>Tempi di consegna</dt>
  <span>Resi: 30 giorni</span>
</dl>
```

```html correct
<h3>Spedizione</h3>
<dl>
  <dt>Tempi di consegna</dt>
  <dd>Da 2 a 4 giorni lavorativi</dd>
  <div><dt>Resi</dt><dd>30 giorni</dd></div>
</dl>
```
