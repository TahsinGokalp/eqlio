---
title: Dai a ogni frame un nome che ne descriva il contenuto
criteria: 4.1.2
---

## Cosa significa

Un `<iframe>` o un `<frame>` non ha un nome accessibile. Non ha l'attributo `title`, oppure il `title` è vuoto, e non c'è nemmeno un `aria-label` o un `aria-labelledby`. Quando uno screen reader raggiunge il frame, può solo annunciare "frame" o leggere l'indirizzo della pagina incorporata, il che raramente è utile.

I frame contengono spesso contenuti importanti: video, mappe, moduli di pagamento, finestre di chat, pubblicità. Un nome permette alle persone di decidere se entrare nel frame o saltarlo, e di ritrovarlo in un elenco dei frame della pagina.

La verifica può dire se un nome esiste. Non può dire se il nome è significativo; un `title` come "iframe" o "frame1" supera la verifica ma non aiuta nessuno, quindi una persona dovrebbe leggere i nomi.

## Chi ne risente

- Gli utenti di screen reader, che sentono il nome del frame quando lo raggiungono o quando elencano i frame di una pagina.
- Gli utenti del controllo vocale, che hanno bisogno di un nome da pronunciare quando vogliono spostarsi sul frame.
- Le persone che usano display braille, su cui un frame senza nome appare come un semplice ruolo.

## Come correggere

1. Aggiungi un attributo `title` a ogni `<iframe>` e `<frame>`.
2. Descrivi in poche parole cosa contiene o cosa fa il frame: "Mappa del punto vendita", "Modulo di pagamento con carta", "Video dimostrativo del prodotto".
3. Evita parole generiche come "iframe", "incorporato" o "contenuto" da sole.
4. Se il frame è decorativo o puramente tecnico (per esempio un frame di tracciamento nascosto), nascondilo a tutti con `hidden` o `display: none` e non inserirvi contenuti che possono ricevere il focus, invece di lasciarlo senza nome.
5. Se un'intestazione visibile descrive già il contenuto incorporato, puoi collegarla con `aria-labelledby` invece di ripetere il testo in `title`.
6. Rendi il nome univoco se nella pagina ci sono più frame.

## Esempi

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Mappa con il nostro negozio in Harbor Street"></iframe>
```
