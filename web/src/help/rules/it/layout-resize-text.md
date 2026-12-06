---
title: Mantieni il testo integro quando la pagina è ingrandita al 200 %
criteria: 1.4.4
---

## Che cosa significa

Le persone ipovedenti ingrandiscono le pagine per rendere il testo più grande. Con lo zoom al 200 % tutto il testo deve esserci ancora: nessuna parte può essere tagliata, nascosta dietro altro contenuto o sovrapposta ad altro testo.

Durante la scansione un browser vero dispone la pagina come con lo zoom al 200 %, con un viewport largo e alto la metà in pixel CSS, come fa un browser. La verifica confronta il testo prima e dopo. Segnala un errore per ogni riquadro con overflow nascosto che ora taglia un testo che prima mostrava per intero, di solito un riquadro con altezza o larghezza fissa che non contiene più il suo testo.

Il testo abbreviato con i puntini di sospensione o con un limite di righe, e il testo che ora si sovrappone ad altro testo, vengono lasciati da esaminare. Quando la prima dimensione dello schermo della scansione è più stretta di 640 pixel, la verifica non viene eseguita: la sua metà sarebbe più stretta dei 320 pixel che la verifica del ricalcolo del flusso copre già. La verifica non prova l'ingrandimento del solo testo, che alcuni browser offrono; provalo a mano.

## Chi ne è colpito

- Le persone ipovedenti che ingrandiscono la pagina per leggerla.
- Le persone anziane che preferiscono un testo più grande.
- Chi legge su schermi piccoli o lontani.

## Come correggere

1. Usa unità relative (`rem`, `em`, `%`) per le dimensioni dei caratteri e per i riquadri che contengono testo.
2. Non dare ai riquadri che contengono testo un `height` o un `width` fisso con `overflow: hidden`.
3. Lascia che navigazione e barre degli strumenti vadano a capo o si riducano a un menu alle larghezze ridotte.
4. Non impedire lo zoom con `maximum-scale` o `user-scalable=no` nell'elemento meta viewport.
5. Ingrandisci la pagina al 200 % in un browser e verifica che tutto il testo sia mostrato per intero.

## Esempi

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
