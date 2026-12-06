---
title: Mantieni il testo leggibile con una spaziatura più ampia
criteria: 1.4.12
---

## Che cosa significa

Alcune persone leggono più facilmente con più spazio tra righe, paragrafi, lettere e parole, e lo impostano con un'estensione del browser o con un proprio foglio di stile. Quando lo fanno, la pagina non deve perdere contenuto: nessun testo può essere tagliato e nessun testo può sovrapporsi ad altro testo.

Durante la scansione un browser vero applica a ogni elemento la spaziatura indicata dal criterio di successo: altezza della riga pari a 1,5 volte la dimensione del carattere, spazio dopo i paragrafi pari a 2 volte la dimensione del carattere, spaziatura tra le lettere di 0,12 volte e spaziatura tra le parole di 0,16 volte. La verifica confronta il testo prima e dopo. Segnala un errore per ogni riquadro con overflow nascosto che ora taglia un testo che prima mostrava per intero, di solito un riquadro con altezza o larghezza fissa.

Il testo abbreviato con i puntini di sospensione o con un limite di righe, e il testo che ora si sovrappone ad altro testo, vengono lasciati da esaminare: il testo completo potrebbe essere disponibile altrove, o la sovrapposizione potrebbe essere voluta. La verifica guarda la pagina così come si carica; verifica a mano menu, finestre di dialogo e tooltip.

## Chi ne è colpito

- Le persone con dislessia o ipovedenti che hanno bisogno di più spazio per leggere.
- Chi usa propri fogli di stile o strumenti di lettura.

## Come correggere

1. Non dare un `height` fisso ai riquadri che contengono testo; usa `min-height` o lasciali crescere.
2. Evita `overflow: hidden` sui riquadri con testo, a meno che il testo non sia mostrato per intero in un altro modo.
3. Dimensiona pulsanti, schede ed etichette con il padding invece che con larghezze e altezze fisse.
4. Lascia spazio per righe più lunghe nella navigazione e nelle schede, per esempio lasciando andare a capo le voci.
5. Fai una prova con un bookmarklet o un'estensione per la spaziatura del testo e verifica che tutto il testo resti visibile.

## Esempi

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
