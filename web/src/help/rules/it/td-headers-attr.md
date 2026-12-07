---
title: Fai puntare l'attributo headers delle tabelle a celle di intestazione della stessa tabella
criteria: 1.3.1
---

## Che cosa significa

Una cella di tabella ha un attributo `headers`, ma uno o più dei valori `id` che contiene non corrispondono a una cella della stessa tabella. L'`id` può essere scritto male, appartenere a una cella di un'altra tabella, mancare del tutto o rimandare alla cella stessa.

L'attributo `headers` elenca le celle di intestazione che descrivono una cella di dati, così uno screen reader può annunciarle mentre l'utente si sposta nella tabella. Quando il collegamento è rotto, l'utente sente le intestazioni sbagliate o nessuna, e perde il filo di che cosa significhi un valore.

## Chi ne è colpito

- Chi usa uno screen reader, che si affida alle intestazioni annunciate per capire ogni valore.
- Chi usa un display braille, che legge una cella alla volta.
- Chi usa strumenti che trasformano le tabelle in altri formati, come le modalità di lettura.

## Come correggere

1. Per ogni `id` nell'attributo `headers`, verifica che nella stessa tabella esista una cella di intestazione con esattamente quell'`id`. I valori distinguono tra maiuscole e minuscole e sono separati da spazi.
2. Correggi i valori scritti male e rimuovi quelli che non esistono più.
3. Assicurati che una cella non elenchi il proprio `id`.
4. Dai a ogni cella di intestazione un `id` univoco, e usa `<th>` per quelle celle.
5. Per una tabella semplice con una riga di intestazioni di colonna ed eventualmente una colonna di intestazioni di riga, di solito puoi rimuovere `headers` e affidarti invece a `<th>` con `scope`.

La verifica conferma che i riferimenti vengono risolti. Non può dire se le intestazioni scelte siano quelle giuste per ogni cella, quindi leggi la tabella con uno screen reader o verifica a mano la corrispondenza.

## Esempi

```html incorrect
<table>
  <tr><th id="item">Articolo</th><th id="price">Prezzo</th></tr>
  <tr><td headers="itme">Tè</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Articolo</th><th id="price">Prezzo</th></tr>
  <tr><td headers="item">Tè</td><td headers="price">3,50</td></tr>
</table>
```
