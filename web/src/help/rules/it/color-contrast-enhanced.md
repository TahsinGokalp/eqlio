---
title: Dai al testo un contrasto più forte con lo sfondo
criteria: 1.4.6
---

## Cosa significa

Il colore di questo testo e quello dello sfondo non sono abbastanza diversi per il livello AAA. Il livello AA richiede un rapporto di contrasto di almeno 4,5:1 per il testo normale e di 3:1 per il testo grande; il livello AAA richiede almeno 7:1 per il testo normale e 4,5:1 per il testo grande. Il testo grande misura 24 pixel CSS o più, oppure circa 18,7 pixel o più se in grassetto.

Un testo che soddisfa il livello AA ma non il livello AAA è leggibile per molte persone, ma è più difficile da leggere per chi ha una sensibilità al contrasto ridotta, come molte persone ipovedenti.

La verifica automatica calcola il rapporto dai colori calcolati. Non sempre riesce a determinare lo sfondo: il testo su immagini, sfumature, livelli semitrasparenti o pseudo-elementi può essere segnalato come da rivedere invece che come superato o non superato. Controlla questi casi a occhio con un selettore di colore. I controlli disattivati, i loghi e il testo puramente decorativo sono esclusi.

Questo è un criterio di successo di livello AAA. Le WCAG non raccomandano di richiedere il livello AAA come regola generale per interi siti, e i risultati di questa regola non modificano il punteggio.

## Chi ne risente

- Le persone ipovedenti, che hanno bisogno di un contrasto forte per distinguere le lettere.
- Le persone con alterazioni della visione dei colori, che percepiscono alcune coppie di colori come più simili di quanto appaiano ad altri.
- Le persone anziane, la cui sensibilità al contrasto spesso diminuisce con l'età.
- Chiunque legga in piena luce o su uno schermo poco luminoso o di bassa qualità.

## Come correggere

1. Individua il colore del testo e il colore reale dello sfondo dietro di esso, compreso ogni livello sovrapposto.
2. Scurisci il testo o schiarisci lo sfondo (o il contrario nei temi scuri) finché il rapporto non raggiunge 7:1, o 4,5:1 per il testo grande.
3. Controlla ogni stato: anche il passaggio del mouse, il focus, i link visitati, i testi segnaposto e i messaggi di errore contano quando contengono testo.
4. Per il testo su immagini, aggiungi uno sfondo pieno o semitrasparente dietro il testo.
5. Aggiorna le variabili di colore del tuo design system, così la correzione si applica ovunque in una volta sola.

## Esempi

```html incorrect
<p style="color: #767676; background: #ffffff;">Reso gratuito entro 30 giorni.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Reso gratuito entro 30 giorni.</p>
```
