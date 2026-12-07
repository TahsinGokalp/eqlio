---
title: Permetti a chi usa la tastiera di raggiungere il contenuto dei frame
criteria: 2.1.1
---

## Cosa significa

Un `<iframe>` o un `<frame>` ha `tabindex="-1"`, ma il documento al suo interno contiene link, pulsanti, campi del modulo o altri elementi che possono ricevere il focus. Un `tabindex` negativo su un frame lo toglie dall'ordine di tabulazione, e in diversi browser questo significa anche che il tasto Tab non entra mai nel documento incorporato. Tutto ciò che è interattivo al suo interno può allora essere usato solo con il mouse o con il tocco.

Gli autori aggiungono spesso `tabindex="-1"` per evitare che un contenuto incorporato "rubi" il focus, o perché ritengono che il frame sia decorativo. Se il frame contiene qualcosa che una persona potrebbe azionare, come un lettore video, una mappa, un modulo di pagamento o un widget di chat, questa ipotesi esclude chi usa la tastiera.

La verifica può esaminare solo i frame il cui contenuto ha il permesso di leggere. Un frame caricato da un'altra origine può essere saltato, quindi una persona deve comunque percorrere con il tasto Tab i contenuti incorporati di terze parti.

## Chi ne risente

- Le persone che usano solo la tastiera, tra cui molte con disabilità motorie o tremori.
- Gli utenti di screen reader, che si spostano nella pagina con la tastiera e potrebbero non sentire mai i controlli del frame.
- Le persone che usano sensori (switch) o altri dispositivi di input che funzionano come una tastiera.
- Gli utenti esperti che semplicemente preferiscono la tastiera e perdono l'accesso a una parte della pagina.

## Come correggere

1. Rimuovi `tabindex="-1"` dal frame se il suo contenuto ha qualcosa che può ricevere il focus. I frame fanno parte dell'ordine di tabulazione da soli; raramente hanno bisogno di un `tabindex`.
2. Se il frame deve davvero essere nascosto a tutti, nascondilo del tutto con l'attributo `hidden` o con `display: none`, invece di toglierlo soltanto dall'ordine di tabulazione.
3. Se il contenuto incorporato è puramente decorativo e non ha controlli, assicurati che anche il documento all'interno del frame non abbia elementi che possono ricevere il focus, così il frame non deve essere saltato.
4. Dopo la modifica, percorri la pagina con il tasto Tab e conferma che il focus entri nel frame, si sposti tra i suoi controlli in un ordine sensato e ne esca di nuovo.
5. Per i contenuti incorporati di terze parti, controlla le impostazioni del fornitore; alcuni offrono un'opzione che mantiene i loro controlli raggiungibili da tastiera.

## Esempi

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Prenota un tavolo"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Prenota un tavolo"></iframe>
```
