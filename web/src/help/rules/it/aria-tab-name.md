---
title: Dai un nome accessibile a ogni scheda
criteria: 4.1.2
---

## Cosa significa

Un elemento con `role="tab"` non ha un nome accessibile. Una scheda è il controllo che si usa per passare da un pannello all'altro in un insieme di schede, quindi quando non ha un nome uno screen reader annuncia solo "scheda, 2 di 4" e l'utente deve indovinare cosa apre ciascuna.

Di solito succede quando una scheda mostra solo un'icona, quando il suo testo è nascosto alla tecnologia assistiva, o quando `aria-labelledby` punta a un `id` che non esiste nella pagina.

La verifica automatica può accorgersi che manca un nome. Non può dire se un nome trovato è chiaro, quindi controlla che il nome di ogni scheda corrisponda all'intestazione o al contenuto del pannello che controlla.

## Chi ne risente

- Gli utenti di screen reader, che sentono annunciare ogni scheda senza alcuna etichetta e non riescono a distinguere i pannelli.
- Gli utenti del controllo vocale, che hanno bisogno di un nome visibile da pronunciare per cambiare scheda.
- Le persone che usano display braille, che ricevono lo stesso annuncio vuoto in forma di testo.

## Come correggere

1. Inserisci un testo visibile in ogni elemento con `role="tab"`. È la correzione più semplice e robusta, e aiuta anche gli utenti vedenti.
2. Se una scheda mostra solo un'icona, aggiungi `aria-label` con un nome breve, oppure includi un testo nascosto visivamente all'interno della scheda. Contrassegna l'icona stessa con `aria-hidden="true"`, così non viene letta due volte.
3. Se usi `aria-labelledby`, assicurati che ogni `id` elencato esista e contenga del testo.
4. Mantieni i nomi delle schede brevi e distinti. Due schede chiamate "Dettagli" nello stesso insieme confondono quanto l'assenza di nomi.
5. Assicurati che il testo visibile e il nome accessibile corrispondano, o almeno che il nome inizi con le parole visibili, così gli utenti del controllo vocale possono dire ciò che vedono.
6. Già che ci sei, controlla il resto dello schema delle schede: le schede si trovano all'interno di un elemento con `role="tablist"`, e ogni scheda punta al suo pannello con `aria-controls`.

## Esempi

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Panoramica"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Impostazioni</button>
</div>
```
