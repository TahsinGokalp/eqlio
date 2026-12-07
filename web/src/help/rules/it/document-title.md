---
title: Dai un titolo a ogni pagina
criteria: 2.4.2
---

## Cosa significa

La pagina non ha un elemento `<title>` nel suo `<head>`, oppure il titolo è vuoto. Il titolo della pagina è la prima cosa che uno screen reader annuncia quando la pagina si carica, ed è il testo mostrato nelle schede del browser, nella cronologia, nei segnalibri e nei risultati di ricerca.

Senza di esso, le persone non possono capire su quale pagina sono arrivate né distinguere le schede aperte. I browser mostrano invece l'indirizzo, che raramente è utile.

La verifica automatica conferma che esiste un titolo non vuoto. Non può dire se il titolo descrive la pagina. Un titolo come "Senza titolo", "Home" su ogni pagina o lo stesso nome del sito ovunque supera la verifica ma lascia comunque gli utenti nel dubbio. Nelle applicazioni a pagina singola, controlla anche che il titolo cambi quando cambia la vista.

## Chi ne risente

- Gli utenti di screen reader, che sentono per primo il titolo e lo usano per confermare dove si trovano.
- Le persone con disabilità cognitive o della memoria, che si basano su titoli chiari per orientarsi tra schede e pagine.
- Le persone con molte schede aperte, compresi gli utenti della tastiera e degli ingranditori di schermo, che passano da una all'altra in base al titolo.

## Come correggere

1. Aggiungi un elemento `<title>` all'interno di `<head>` in ogni pagina.
2. Descrivi prima il contenuto della pagina, poi il nome del sito: "Storico ordini – Panificio Northwind".
3. Rendi ogni titolo unico all'interno del sito, così le pagine si distinguono nella cronologia e nei segnalibri.
4. Includi uno stato importante quando è utile, come "Errore: Pagamento" dopo un invio non riuscito, o il numero del passaggio in un modulo in più passaggi.
5. In un'applicazione a pagina singola, aggiorna `document.title` ogni volta che cambia la vista.
6. Mantieni i titoli concisi; le schede e i risultati di ricerca troncano i titoli lunghi.

## Esempi

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Storico ordini – Panificio Northwind</title>
</head>
```
