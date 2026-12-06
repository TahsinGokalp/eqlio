---
title: Metti gli elementi dell'elenco dentro un elenco
criteria: 1.3.1
---

## Che cosa significa

Un elemento `<li>` non si trova dentro un elemento `<ul>`, `<ol>` o `<menu>` (o un elemento con `role="list"`). Un elemento dell'elenco ha significato solo come parte di un elenco. Da solo, il browser può comunque disegnare un punto elenco, ma la tecnologia assistiva non sa a quale elenco appartenga, quanti elementi ci siano, né dove l'elenco inizi e finisca.

Succede spesso quando gli elementi dell'elenco sono divisi tra più componenti, quando un `<div>` contenitore sostituisce l'elemento dell'elenco, o quando il ruolo dell'elenco padre viene cambiato con ARIA, per esempio `<ul role="navigation">`.

La verifica controlla l'elemento padre. Non può dire se un insieme di elementi sia raggruppato come suggerisce il design visivo, quindi una persona dovrebbe guardare come vengono presentati gli elementi.

## Chi ne è colpito

- Chi usa uno screen reader, che altrimenti sentirebbe "elenco, 4 elementi" e potrebbe spostarsi da un elemento all'altro.
- Chi usa un display braille, il cui output si basa sulla struttura dell'elenco.
- Chi usa modalità di lettura o propri fogli di stile, che si basano su un markup corretto per disporre il contenuto.

## Come correggere

1. Racchiudi gli elementi `<li>` in un `<ul>` (per elementi non ordinati) o in un `<ol>` (quando l'ordine conta).
2. Se un componente genera singoli elementi `<li>`, assicurati che il componente padre generi l'elemento dell'elenco intorno a essi.
3. Non sovrascrivere il ruolo dell'elenco padre. Se ti serve un landmark di navigazione, racchiudi l'elenco in un elemento `<nav>` invece di dare all'elenco `role="navigation"`.
4. Se l'elemento non fa affatto parte di un elenco, sostituisci il `<li>` con un elemento più adatto, come un `<p>` o un `<div>`.
5. Se rimuovi i punti elenco con il CSS, mantieni il markup dell'elenco; alcuni browser perdono la semantica dell'elenco quando è impostato `list-style: none`, quindi aggiungere `role="list"` all'`<ul>` può aiutare.

## Esempi

```html incorrect
<div class="menu">
  <li><a href="/">Home</a></li>
  <li><a href="/contact">Contatti</a></li>
</div>
```

```html correct
<nav aria-label="Principale">
  <ul class="menu">
    <li><a href="/">Home</a></li>
    <li><a href="/contact">Contatti</a></li>
  </ul>
</nav>
```
