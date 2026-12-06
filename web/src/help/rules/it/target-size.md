---
title: Rendi gli obiettivi di clic e di tocco abbastanza grandi o ben distanziati
criteria: 2.5.8
---

## Che cosa significa

Un link, un pulsante o un altro controllo è più piccolo di 24 per 24 pixel CSS, e si trova così vicino a un altro controllo che non c'è abbastanza spazio intorno. Gli obiettivi piccoli e ravvicinati sono facili da mancare, e un movimento impreciso del dito o del puntatore attiva quello sbagliato.

Un obiettivo piccolo è accettabile se ha abbastanza spazio: immagina un cerchio di 24 pixel di diametro centrato su di esso; quel cerchio non deve toccare un altro obiettivo né il cerchio di un altro obiettivo piccolo. Ci sono anche delle eccezioni, per esempio i link all'interno di una frase, i controlli la cui dimensione è stabilita dal browser e non dalla pagina, e i casi in cui un altro controllo della pagina fa la stessa cosa con una dimensione sufficiente.

## Chi ne è colpito

- Le persone con tremori, destrezza limitata o altre disabilità motorie.
- Chi usa uno schermo touch, soprattutto con dita più grandi o in movimento.
- Le persone ipovedenti che ingrandiscono la pagina e usano un puntatore con meno precisione.
- Le persone anziane e chiunque usi un dispositivo con un puntatore meno preciso.

## Come correggere

1. Dai al controllo una dimensione di almeno 24 per 24 pixel CSS, con `min-width`, `min-height` o un padding; per le azioni principali, punta a dimensioni maggiori.
2. Se serve un'icona piccola, mantieni piccola l'icona ma allarga con il padding l'area cliccabile intorno a essa.
3. Altrimenti lascia abbastanza spazio tra gli obiettivi vicini, così i loro cerchi di 24 pixel non si sovrappongono.
4. Verifica se si applica un'eccezione, come un link all'interno del testo corrente; in quel caso l'obiettivo può restare com'è.

La verifica misura la dimensione e la spaziatura degli obiettivi così come vengono disegnati. Non sempre può valutare le eccezioni, e gli obiettivi che si sovrappongono ad altro contenuto possono richiedere un controllo manuale.

## Esempi

```html incorrect
<button type="button" aria-label="Precedente" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Successivo" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Precedente" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Successivo" style="min-width: 24px; min-height: 24px">›</button>
```
