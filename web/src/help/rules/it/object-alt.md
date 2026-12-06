---
title: Dai agli oggetti incorporati un'alternativa testuale
criteria: 1.1.1
---

## Che cosa significa

Un elemento `<object>` non ha un'alternativa testuale. Non ha `aria-label`, `aria-labelledby` né `title`, e non ha un contenuto alternativo leggibile tra i suoi tag. Uno screen reader può solo dire che c'è qualcosa di incorporato, non che cosa sia.

`<object>` si usa per incorporare cose come PDF, immagini, file SVG o vecchi contenuti basati su plug-in. Qualunque cosa mostri, chi non può vederla, o il cui browser non può visualizzarla, deve sapere che cosa contiene e in quale altro modo raggiungerla.

## Chi ne è colpito

- Le persone cieche e ipovedenti che usano uno screen reader o un display braille.
- Chi ha un browser o un dispositivo che non può visualizzare il contenuto incorporato.
- Chi usa il controllo vocale, che ha bisogno di un nome per riferirsi al contenuto.

## Come correggere

1. Dai all'`<object>` un nome breve con `aria-label`, oppure punta `aria-labelledby` su un'intestazione o una didascalia visibile.
2. Metti un contenuto alternativo tra il tag di apertura e quello di chiusura, come una frase che descriva il contenuto e un link per scaricarlo. I browser lo mostrano quando non possono visualizzare l'oggetto.
3. Per un documento incorporato, offri anche un link diretto, così si può aprire con uno strumento adatto.
4. Se l'oggetto è puramente decorativo, dagli `role="presentation"` o `role="none"` perché venga ignorato; è un caso raro.
5. Dove possibile, usa invece un elemento più adatto: `<img>` con `alt` per le immagini, `<video>` per i video.

La verifica può dire che esiste un nome o un testo alternativo. Se descriva davvero il contenuto deve giudicarlo una persona.

## Esempi

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Relazione annuale 2025">
  <p>Il browser non può mostrare questo PDF.
    <a href="/reports/annual-2025.pdf">Scarica la relazione annuale 2025 (PDF, 2 MB)</a>.</p>
</object>
```
