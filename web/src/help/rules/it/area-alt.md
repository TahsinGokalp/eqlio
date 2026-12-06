---
title: Dai un'alternativa testuale a ogni area cliccabile di una mappa immagine
criteria: 2.4.4, 4.1.2
---

## Cosa significa

Una mappa immagine divide un'unica immagine in più aree cliccabili, ciascuna definita da un elemento `<area>` con un `href`. Almeno una di queste aree non ha un testo che la tecnologia assistiva possa usare come nome: non ha l'attributo `alt`, oppure l'`alt` è vuoto, e non c'è nessun `aria-label` o `aria-labelledby` a colmare la mancanza.

Ogni `<area>` si comporta come un link. Quando non ha un nome, uno screen reader può leggere il nome del file o l'URL, oppure annunciare solo "link", e l'utente non può capire dove porta. L'`alt` dell'`<img>` genitore non dà un nome alle aree; ognuna ha bisogno del proprio.

La verifica può trovare un'area senza alcun nome. Non può dire se il testo scritto corrisponde davvero all'area che descrive, quindi rileggi le alternative confrontandole con l'immagine.

## Chi ne risente

- Gli utenti di screen reader e di display braille, che sentono ogni area come un link e si basano sul suo nome per sceglierne una.
- Gli utenti del controllo vocale, che hanno bisogno di un nome visibile o pronunciabile per attivare l'area giusta.
- Le persone che navigano con le immagini disattivate, che al posto dell'immagine possono vedere solo il testo del link.

## Come correggere

1. Trova ogni `<area>` con un `href` all'interno della `<map>`.
2. Dai a ciascuna un `alt` che dica dove porta il link o cosa fa, per esempio il nome dell'area o della pagina che apre.
3. Rendi ogni nome abbastanza distinto da poter riconoscere le aree quando sono elencate fuori contesto.
4. Mantieni anche l'`alt` dell'`<img>`; deve descrivere l'immagine nel suo insieme, per esempio "Pianta dei reparti del negozio".
5. Se le aree hanno forme semplici, valuta di sostituire la mappa immagine con normali link posizionati sopra l'immagine, oppure con un semplice elenco di link accanto a essa. Spesso è più facile da formattare e da far funzionare sugli schermi piccoli.
6. Un elemento `<area>` senza `href` non è un link e non viene verificato da questa regola.

## Esempi

```html incorrect
<img src="/images/floor-plan.png" alt="Pianta del negozio" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Pianta del negozio" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Reparto giardino">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Reparto cucina">
</map>
```
