---
title: Sostituisci le mappe immagine lato server con link veri
criteria: 2.1.1
---

## Che cosa significa

Un'immagine con l'attributo `ismap` si trova dentro un link. Si tratta di una mappa immagine lato server: quando si clicca l'immagine, il browser invia le coordinate del clic al server, che decide poi dove andare.

Poiché la destinazione dipende dal punto in cui finisce il puntatore del mouse, le zone dell'immagine non si possono raggiungere né scegliere con la tastiera. Anche la tecnologia assistiva non può elencare le zone, perché la pagina non dice quali siano né dove portino.

## Chi ne è colpito

- Chi usa la tastiera, che può seguire il link solo nel suo insieme, senza scegliere una zona.
- Chi usa uno screen reader, che non sa che le zone esistono.
- Chi usa il controllo vocale o un sensore (switch), che non può indicare una posizione esatta.
- Le persone con tremori o con un controllo motorio fine limitato, che faticano a colpire aree di clic piccole.

## Come correggere

1. Rimuovi l'attributo `ismap` e il link che si basa su di esso.
2. Sostituiscilo con una mappa immagine lato client: un elemento `<map>` con un `<area>` per ogni zona, ciascuna con un `href` e un `alt` che indichi la destinazione. Collegala all'immagine con `usemap`.
3. Meglio ancora, offri le scelte come un normale elenco di link accanto all'immagine, oppure costruisci l'immagine con elementi separati collegati. Funziona su ogni dispositivo.
4. Dai all'immagine stessa un'alternativa testuale che descriva ciò che mostra.

La verifica trova l'attributo `ismap`. Non controlla se i link sostitutivi coprano tutte le destinazioni offerte dalla vecchia mappa, quindi confrontali a mano.

## Esempi

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Aree di vendita" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Aree di vendita" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Area nord">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Area sud">
</map>
```
