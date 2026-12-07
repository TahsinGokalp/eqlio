---
title: Inserisci termini e descrizioni all'interno di un elenco di descrizioni
criteria: 1.3.1
---

## Cosa significa

Un elemento `<dt>` o `<dd>` non si trova all'interno di un `<dl>`. Questi elementi hanno significato solo come parti di un elenco di descrizioni: `<dt>` indica un termine e `<dd>` ne fornisce la descrizione o il valore. Fuori da un `<dl>` non sono validi e i browser non li espongono come voci di un elenco, quindi il legame tra ogni termine e la sua descrizione va perso.

Un `<div>` che racchiude un termine e la sua descrizione è consentito, ma solo se quel `<div>` è a sua volta un figlio diretto di un `<dl>`. Il problema compare spesso quando un componente genera coppie `<dt>` e `<dd>` e il `<dl>` che dovrebbe contenerle manca o è sostituito da un altro elemento.

La verifica automatica trova gli elementi fuori posto. Non può decidere se intendevi un elenco di descrizioni o qualcos'altro; è una valutazione che riguarda il contenuto.

## Chi ne risente

- Gli utenti di screen reader, che non sentono più che il contenuto è un elenco, quante voci contiene o quale valore va con quale termine.
- Gli utenti di display braille, che perdono la stessa struttura.
- Le persone che usano strumenti che riformattano o semplificano le pagine, i quali dipendono da un markup valido.

## Come correggere

1. Racchiudi gli elementi `<dt>` e `<dd>` in un `<dl>`.
2. Se usi un `<div>` per raggruppare una coppia ai fini degli stili, assicurati che quel `<div>` si trovi direttamente all'interno del `<dl>` e contenga solo elementi `<dt>` e `<dd>`.
3. Controlla i modelli e i componenti che generano le coppie separatamente, e aggiungi il `<dl>` nel componente genitore che li visualizza.
4. Se il contenuto non è davvero un insieme di termini e descrizioni, sostituisci `<dt>` e `<dd>` con intestazioni e paragrafi, oppure con un semplice elenco.

## Esempi

```html incorrect
<div class="specs">
  <dt>Peso</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Peso</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Colore</dt><dd>Verde bosco</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Colore</dt><dd>Verde bosco</dd></div>
</dl>
```
