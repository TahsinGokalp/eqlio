---
title: Non lasciare l'elemento con il focus nascosto dietro un contenuto fisso
criteria: 2.4.11
---

## Che cosa significa

Quando un elemento riceve il focus della tastiera, almeno una parte deve restare visibile. Intestazioni fisse, banner dei cookie, pulsanti della chat e altri elementi fissi o sticky spesso restano sullo schermo mentre la pagina scorre, e possono coprire l'elemento che ha appena ricevuto il focus.

Durante la scansione un browser vero preme Tab attraverso la pagina. La verifica segnala un errore quando l'elemento con il focus è completamente coperto da un elemento fisso o sticky che ha un proprio sfondo. Segnala un elemento da esaminare quando l'elemento che lo copre non ha sfondo, perché l'elemento con il focus potrebbe comunque vedersi attraverso. Gli elementi coperti solo in parte non vengono segnalati.

La verifica guarda la pagina così come è stata caricata. Banner che compaiono più tardi, o menu che si aprono sopra il contenuto, possono coprire il focus in altre situazioni, quindi percorri anche tu la pagina con Tab.

## Chi ne è colpito

- Chi usa la tastiera, che perde il punto in cui si trova quando l'elemento con il focus scompare dietro un banner.
- Le persone ipovedenti che usano lo zoom, per le quali gli elementi fissi occupano una parte più grande dello schermo.
- Chi ha difficoltà di attenzione o di memoria, che ha bisogno di vedere ciò che sta per attivare.

## Come correggere

1. Aggiungi `scroll-padding-top` al contenitore che scorre (spesso `html`) con l'altezza di un'intestazione sticky, così gli elementi con il focus vengono portati in vista sotto di essa.
2. Usa `scroll-margin` sugli elementi che hanno bisogno di spazio in più, per esempio prima di un piè di pagina sticky.
3. Posiziona i banner dei cookie e gli altri banner in modo che non coprano il contenuto, per esempio in cima alla pagina nel flusso normale.
4. Permetti di chiudere banner e finestre di chat, e non riaprirli su ogni pagina.
5. Percorri la pagina con Tab, anche con uno zoom elevato, e verifica che l'elemento con il focus sia sempre visibile.

## Esempi

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
