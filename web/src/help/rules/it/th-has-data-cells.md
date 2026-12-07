---
title: Assicurati che ogni intestazione di tabella descriva dei dati
criteria: 1.3.1
---

## Che cosa significa

Una tabella di dati ha una cella di intestazione, marcata con `<th>` o con un ruolo di intestazione, che non descrive alcuna cella di dati. Spesso un'intestazione di colonna non ha celle sotto di sé, un'intestazione di riga non ha celle accanto, oppure `<th>` è stato usato solo per mettere il testo in grassetto.

Gli screen reader usano le celle di intestazione per dire agli utenti in quale riga e colonna si trovano. Un'intestazione senza nulla da descrivere rende confusa la struttura della tabella, e può indicare che la vera relazione tra intestazioni e dati non è marcata correttamente.

## Chi ne è colpito

- Chi usa uno screen reader, che naviga le tabelle cella per cella e si affida alle intestazioni.
- Chi usa un display braille, che legge una cella alla volta.
- Chi usa modalità di lettura o strumenti che convertono le tabelle in altri formati.

## Come correggere

1. Trova la cella di intestazione segnalata e guarda la riga e la colonna a cui appartiene.
2. Se mancano dei dati, aggiungi le celle che vanno sotto o accanto all'intestazione. Celle `<td>` vuote vanno bene dove non c'è un valore.
3. Se l'intestazione non appartiene alla tabella, rimuovila.
4. Se la cella non è un'intestazione ma solo un testo messo in evidenza, cambiala in `<td>` e formattala con il CSS.
5. Se la tabella serve solo per l'impaginazione, rimuovi tutti gli elementi `<th>` e dalle `role="presentation"` oppure, meglio, usa il CSS per l'impaginazione.
6. Per le intestazioni che coprono più colonne o righe, imposta `colspan`, `rowspan` e `scope`, così il browser può capire quali celle coprono.

La verifica può trovare le intestazioni senza celle di dati corrispondenti. Una persona deve comunque decidere se la struttura della tabella corrisponda al significato dei dati.

## Esempi

```html incorrect
<table>
  <tr><th>Nome</th><th>Ruolo</th><th>Telefono</th></tr>
  <tr><td>Ana Silva</td><td>Redattrice</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Nome</th><th>Ruolo</th></tr>
  <tr><td>Ana Silva</td><td>Redattrice</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```
