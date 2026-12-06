---
title: Distingui i link nel testo con qualcosa di più del colore
criteria: 1.4.1
---

## Che cosa significa

Un link si trova all'interno di un paragrafo o di un altro blocco di testo, e l'unica cosa che lo distingue dalle parole intorno è il colore. Non ha sottolineatura, grassetto, bordo o altro segnale visivo. Chi non riesce a distinguere i due colori vede una frase normale e non ha modo di sapere che una parte è cliccabile.

Il solo colore può funzionare solo se il contrasto tra il colore del link e quello del testo è di almeno 3:1, e se il link riceve poi un segnale diverso dal colore, come una sottolineatura, al passaggio del puntatore o quando riceve il focus. La maggior parte dei colori dei link scelti per essere discreti non raggiunge quel contrasto.

La verifica confronta i colori e cerca i segnali visivi più comuni. Non sempre riesce a vedere ogni tecnica di stile, come immagini di sfondo o pseudo-elementi, quindi una persona potrebbe dover confermare se un link segnalato sia davvero difficile da individuare.

## Chi ne è colpito

- Le persone con deficit della visione dei colori, che potrebbero non vedere la differenza di tonalità.
- Le persone ipovedenti, o chiunque legga su uno schermo poco luminoso o con riflessi.
- Gli utenti anziani, la cui percezione del contrasto è spesso ridotta.
- Le persone con disabilità cognitive, che traggono vantaggio da stili dei link chiari e familiari.

## Come correggere

1. Sottolinea i link che compaiono nel testo corrente. È il segnale più semplice e più compreso.
2. Se il design deve evitare le sottolineature, usa un'altra differenza visibile che non dipenda dal colore, come il grassetto insieme a un contrasto di 3:1 rispetto al testo, più una sottolineatura o un contorno al passaggio del puntatore e al focus.
3. Non rimuovere la sottolineatura con `text-decoration: none` senza mettere al suo posto un altro segnale.
4. Verifica anche i colori dei link visitati; richiedono lo stesso trattamento.
5. I link isolati, come i menu di navigazione o i pulsanti, non rientrano in questa regola, perché la loro posizione mostra già che sono interattivi.

## Esempi

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
