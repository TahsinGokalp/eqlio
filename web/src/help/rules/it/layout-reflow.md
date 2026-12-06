---
title: Fai in modo che il contenuto stia in uno schermo stretto senza scorrere in orizzontale
criteria: 1.4.10
---

## Che cosa significa

Chi ingrandisce un browser desktop al 400 % vede la pagina in un viewport largo solo 320 pixel CSS, la larghezza di un telefono piccolo. Il contenuto deve allora ridisporsi in una sola colonna che scorre solo in verticale. Se per leggere ogni riga bisogna scorrere in orizzontale, o se una parte del contenuto viene tagliata al bordo, la pagina è difficile o impossibile da usare.

Durante la scansione un browser vero restringe la pagina a 320 pixel CSS. La verifica segnala un errore per ogni elemento che va oltre il lato dello schermo, indicando il più esterno. Tabelle di dati, codice, mappe, video, frame e altri contenuti che richiedono due dimensioni possono scorrere in orizzontale, come consente il criterio di successo, e non vengono segnalati. Segnala anche il testo che, a quella larghezza, viene tagliato da un riquadro con overflow nascosto e che prima non lo era.

Alcuni risultati vengono lasciati da esaminare: un'immagine o un disegno più largo dello schermo, una parte della pagina che scorre in orizzontale in un proprio riquadro, un riquadro che taglia un contenuto disposto in orizzontale come un carosello, il testo abbreviato con i puntini di sospensione e il testo che ora si sovrappone ad altro testo. Possono essere voluti o richiedere due dimensioni; decide una persona. La verifica guarda la pagina così come si carica; menu, finestre di dialogo e altri stati vanno verificati a mano.

## Chi ne è colpito

- Le persone ipovedenti che ingrandiscono la pagina per leggerla.
- Chi usa un telefono o una finestra del browser stretta.
- Chi ha difficoltà di lettura o di attenzione, che perde il punto quando deve scorrere avanti e indietro per ogni riga.

## Come correggere

1. Usa layout flessibili (flexbox, grid) e larghezze relative invece di larghezze fisse in pixel.
2. Lascia che immagini e contenuti multimediali si riducano con `max-width: 100%` e `height: auto`.
3. Usa le media query CSS per impilare colonne, barre degli strumenti e navigazione alle larghezze ridotte.
4. Lascia andare a capo parole e indirizzi lunghi con `overflow-wrap: anywhere`.
5. Metti le tabelle di dati larghe e il codice in un contenitore che scorre in orizzontale per conto proprio, così il resto della pagina non scorre.
6. Ingrandisci la pagina al 400 % in un browser desktop largo 1280 pixel e verifica che nulla richieda lo scorrimento orizzontale.

## Esempi

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
