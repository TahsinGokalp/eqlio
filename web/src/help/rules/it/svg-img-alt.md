---
title: Dai alle immagini SVG un'alternativa testuale
criteria: 1.1.1
---

## Che cosa significa

Un elemento `<svg>` ha `role="img"` (o un ruolo di immagine simile) ma nessuna alternativa testuale. Non ha un figlio `<title>`, né `aria-label` né `aria-labelledby`. Il ruolo dice alla tecnologia assistiva di trattare il disegno come un'unica immagine, quindi uno screen reader annuncia "immagine" senza dire che cosa mostra.

L'SVG in linea si usa per loghi, icone, grafici e illustrazioni. Se il disegno porta un significato, quel significato deve essere disponibile come testo.

## Chi ne è colpito

- Le persone cieche e ipovedenti che usano uno screen reader o un display braille.
- Chi usa il controllo vocale, quando l'SVG è l'unico contenuto di un link o di un pulsante.
- Chi usa strumenti che leggono ad alta voce il contenuto della pagina.

## Come correggere

1. Aggiungi un `<title>` come primo figlio dell'`<svg>` con una breve descrizione, oppure aggiungi `aria-label` all'`<svg>`.
2. Se una didascalia visibile lo descrive già, punta `aria-labelledby` sull'`id` della didascalia.
3. Per un grafico o un diagramma, mantieni breve il nome e dai i dettagli completi in un testo vicino o in una tabella.
4. Se l'SVG è decorativo o ripete un testo visibile accanto, rimuovi `role="img"` e aggiungi invece `aria-hidden="true"`.
5. Dentro un link o un pulsante, il nome deve descrivere l'azione, come "Cerca", non la forma, come "Lente d'ingrandimento".

La verifica può dire che un nome è presente. Non può dire se il nome corrisponda all'immagine; deve giudicarlo una persona.

## Esempi

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Attenzione</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
