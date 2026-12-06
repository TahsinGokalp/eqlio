---
title: L'accessibilità per chi progetta
summary: Contrasto, dimensione dell'obiettivo, indicatore del focus, non affidarsi solo al colore e movimento.
---

Molte barriere si decidono prima che venga scritta una riga di codice: nei colori della palette, nella dimensione di un pulsante, nell'aspetto dello stato di focus o in un'animazione che non si può fermare. Correggerle nel design costa molto meno che correggerle dopo in ogni componente. Questa guida presenta ciò che va definito nel design e consegnato nelle specifiche. Ogni sezione rimanda alle regole che lo verificano e ai criteri di successo su cui si basano.

## Dai a testo e controlli un contrasto sufficiente

Il testo ha bisogno di un rapporto di contrasto di almeno 4,5:1 rispetto allo sfondo; il testo grande (24 px, oppure circa 18,7 px in grassetto) ha bisogno di 3:1. I bordi di campi e pulsanti, le icone che portano un significato e l'indicatore del focus hanno bisogno di 3:1 rispetto a ciò che hanno accanto. Il testo segnaposto grigio chiaro e il testo bianco su un colore di marca acceso sono gli errori più frequenti.

- Verifica ogni coppia di colori di testo e sfondo della palette, in ogni tema, prima che la palette sia definitiva. Lo strumento di contrasto dei colori di Eqlio verifica un'intera palette in una volta.
- Verifica il testo su immagini e sfumature nel punto più chiaro dietro di esso, oppure mettilo su uno sfondo pieno.
- I controlli disattivati sono esclusi, ma devono comunque essere riconoscibili come controlli.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Rendi gli obiettivi abbastanza grandi da colpire

Controlli piccoli e ravvicinati sono difficili da colpire per chi ha tremori, una destrezza limitata o usa un telefono. Ogni obiettivo ha bisogno di almeno 24 per 24 pixel CSS, oppure di abbastanza spazio intorno perché un cerchio di 24 pixel centrato su di esso non tocchi un altro obiettivo. Sugli schermi touch punta a 44 per 44 dove possibile.

- Rendi cliccabile l'intera riga, scheda o etichetta, non solo la piccola icona o il testo al suo interno.
- Lascia spazio tra i pulsanti a icona nelle barre degli strumenti e tra i link negli elenchi fitti.
- I link all'interno del testo corrente sono esclusi, ma evita di mettere più link brevi uno accanto all'altro sulla stessa riga.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Progetta un indicatore del focus ben visibile

Chi usa la tastiera segue il focus come chi usa il mouse segue il puntatore. Se lo stato di focus viene rimosso o cambia appena, si perde. Progetta lo stato di focus insieme allo stato hover, per ogni componente interattivo, e assicurati che intestazioni fisse e banner non lo coprano mai.

- Usa un contorno pieno spesso almeno 2 px con un contrasto di 3:1 rispetto allo sfondo, con un piccolo scostamento perché non tocchi l'elemento.
- Non affidarti solo a un cambio di colore o a un'ombra appena visibile.
- Mostralo almeno per il focus della tastiera; `:focus-visible` permette di ometterlo per i clic del mouse.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Non affidarti solo al colore

Circa un uomo su dodici non vede alcuni colori come la maggior parte delle persone, e il colore si perde del tutto nelle modalità a colori forzati e su alcuni schermi. Qualunque cosa dica il colore, deve dirla anche qualcos'altro: un testo, un'icona, un motivo o una forma.

- Sottolinea i link nel testo corrente, oppure distinguili dal testo circostante con qualcosa di più del colore.
- Segnala errori, campi obbligatori e stati con un testo o un'icona oltre che con un colore.
- Nei grafici, etichetta direttamente linee e segmenti oppure usa motivi, non solo una legenda di colori.

```html incorrect
<p>Leggi prima i nostri <a href="/terms" style="color: #2563eb; text-decoration: none">termini</a>.</p>
<span style="color: #dc2626">Non riuscito</span>
```

```html correct
<p>Leggi prima i nostri <a href="/terms" style="color: #2563eb; text-decoration: underline">termini</a>.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Non riuscito</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Lascia che il layout si adatti e il testo cresca

Per leggere, le persone ingrandiscono al 200 % e oltre, aumentano la dimensione del testo o ne allargano la spaziatura. Un design che funziona solo a una dimensione nasconde o sovrappone il contenuto. Progetta per una visualizzazione larga 320 px e lascia che i contenitori crescano con il loro testo invece di fissarne l'altezza.

- A 320 px il contenuto scorre in una sola direzione; tabelle di dati, mappe e diagrammi possono scorrere in orizzontale nel proprio riquadro.
- Lascia spazio per il testo tradotto, che può essere un terzo più lungo dell'inglese.
- Non disattivare lo zoom sui dispositivi mobili.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Mantieni il movimento calmo e sotto il controllo dell'utente

Un contenuto che si muove, lampeggia o scorre distoglie lo sguardo dal compito, rende difficile la lettura a chi ha difficoltà di attenzione o di lettura, e i movimenti ampi possono dare malessere a chi ha disturbi vestibolari. Tutto ciò che si muove da solo per più di cinque secondi deve poter essere messo in pausa, fermato o nascosto, e nulla deve lampeggiare più di tre volte al secondo.

- Dai a caroselli e video a riproduzione automatica un pulsante di pausa visibile, e non avviarli con l'audio.
- Rispetta l'impostazione di riduzione del movimento con un'alternativa più calma, non solo con un'animazione più breve.
- Usa il movimento per spiegare un cambiamento, non per decorare.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
