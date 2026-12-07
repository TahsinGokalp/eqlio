---
title: Fai risaltare chiaramente il testo rispetto allo sfondo
criteria: 1.4.3
---

## Cosa significa

Il colore di questo testo e quello dello sfondo sono troppo simili. Le WCAG misurano la differenza come rapporto di contrasto, da 1:1 (nessuna differenza) a 21:1 (nero su bianco). Il testo normale richiede almeno 4,5:1. Il testo grande richiede almeno 3:1; per grande si intende 24 pixel CSS o più, oppure circa 18,7 pixel o più se in grassetto.

Un testo al di sotto di questi rapporti è difficile o impossibile da leggere per molte persone, soprattutto su un telefono alla luce del sole o su uno schermo di scarsa qualità.

La verifica automatica calcola il rapporto dai colori calcolati. Non sempre riesce a determinare lo sfondo: il testo su immagini, sfumature, livelli semitrasparenti o pseudo-elementi può essere segnalato come da rivedere invece che come chiaramente superato o non superato. Controlla questi casi a occhio con un selettore di colore. I controlli disattivati, i loghi e il testo puramente decorativo sono esclusi.

## Chi ne risente

- Le persone ipovedenti, che hanno bisogno di un contrasto forte per distinguere le lettere.
- Le persone con alterazioni della visione dei colori, per le quali alcune coppie di colori appaiono molto più simili che ad altri.
- Le persone anziane, la cui sensibilità al contrasto spesso diminuisce con l'età.
- Chiunque legga in piena luce o su uno schermo poco luminoso o di bassa qualità.

## Come correggere

1. Individua il colore del testo e il colore reale dello sfondo dietro di esso, compresa ogni sovrapposizione.
2. Scurisci il testo o schiarisci lo sfondo (o il contrario nei temi scuri) finché il rapporto non raggiunge 4,5:1, o 3:1 per il testo grande.
3. Controlla ogni stato: il passaggio del mouse, il focus, i link visitati, i testi segnaposto e i messaggi di errore contano tutti quando contengono testo.
4. Per il testo su immagini, aggiungi uno sfondo pieno o semiopaco dietro il testo, invece di contare su una parte della foto che per caso è scura.
5. Aggiorna i token di colore del tuo design system, così la correzione si applica ovunque in una volta sola.
6. Punta a un valore un po' superiore al minimo; l'arrotondamento e l'anti-aliasing possono far sembrare i caratteri sottili più chiari di quanto indichino i numeri.

## Esempi

```html incorrect
<p style="color: #999999; background: #ffffff;">Reso gratuito entro 30 giorni.</p>
<button style="color: #ffffff; background: #7fb2f0;">Continua</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Reso gratuito entro 30 giorni.</p>
<button style="color: #ffffff; background: #1f5fae;">Continua</button>
```
