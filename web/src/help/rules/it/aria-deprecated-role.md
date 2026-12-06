---
title: Sostituisci i ruoli ARIA obsoleti con quelli attuali
criteria: 4.1.2
---

## Cosa significa

Un elemento usa un valore di `role` che le specifiche ARIA hanno dichiarato obsoleto. I ruoli obsoleti sono ancora elencati per compatibilità con il passato, ma gli autori sono invitati a non usarli, e i browser e la tecnologia assistiva possono smettere di supportarli o potrebbero non averli mai supportati bene. Tra gli esempi ci sono `directory` e i ruoli per l'editoria digitale `doc-biblioentry` e `doc-endnote`.

Un ruolo obsoleto può essere annunciato in modo vago, oppure ignorato, così l'elemento viene trattato come se non avesse alcun ruolo. In entrambi i casi la struttura voluta dall'autore, per esempio un elenco di voci, non viene comunicata in modo affidabile.

La verifica riconosce i ruoli obsoleti nelle specifiche che conosce. Un ruolo può diventare obsoleto in una versione successiva, quindi conviene consultare la specifica attuale quando si costruiscono nuovi componenti.

## Chi ne risente

- Gli utenti di screen reader, che possono non sentire che un insieme di voci è un elenco o quante voci contiene.
- Gli utenti di display braille, che perdono gli stessi indizi sulla struttura.
- Le persone che navigano per tipo di elemento, per esempio saltando da un elenco all'altro.

## Come correggere

1. Per `role="directory"`, usa invece un semplice elenco: un `<ul>` o un `<ol>` con voci `<li>`, oppure `role="list"` e `role="listitem"` se non puoi usare elementi nativi.
2. Per le voci `doc-endnote`, rimuovi il ruolo da ogni nota e inserisci le note come voci di un elenco all'interno del contenitore contrassegnato con `role="doc-endnotes"`.
3. Per le voci `doc-biblioentry`, fai lo stesso all'interno di un contenitore contrassegnato con `role="doc-bibliography"`: voci di elenco dentro un elenco.
4. Se un ruolo è stato aggiunto solo come aggancio per stili o script, usa invece una classe o un attributo data.
5. Controlla il risultato con uno screen reader per confermare che l'elenco e il numero delle sue voci vengano annunciati.

## Esempi

```html incorrect
<ul role="directory">
  <li><a href="#intro">Introduzione</a></li>
  <li><a href="#setup">Configurazione</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Introduzione</a></li>
  <li><a href="#setup">Configurazione</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Dati del sondaggio del 2024.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Dati del sondaggio del 2024.</li>
  </ol>
</section>
```
