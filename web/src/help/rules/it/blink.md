---
title: Rimuovi il testo lampeggiante creato con l'elemento blink
criteria: 2.2.2
---

## Cosa significa

La pagina usa un elemento `<blink>`. Era un modo non standard per far lampeggiare il testo e non fa parte di HTML. I browser moderni non lo animano più, ma qualsiasi browser o strumento che lo fa ancora non offre agli utenti alcun modo per fermare il lampeggiamento.

Le WCAG chiedono che tutto ciò che lampeggia, scorre o si muove automaticamente per più di cinque secondi, insieme ad altri contenuti, possa essere messo in pausa, fermato o nascosto. `<blink>` non offre alcun controllo di questo tipo. Anche dove non lampeggia, è un markup non valido che non aggiunge significato e può confondere gli strumenti che elaborano la pagina.

La verifica automatica trova semplicemente l'elemento. Non può dire se un'animazione CSS o uno script in un altro punto fa lampeggiare il testo allo stesso modo; cercali manualmente.

## Chi ne risente

- Le persone con disturbi dell'attenzione o disabilità cognitive, che trovano distraenti i contenuti in movimento e possono non riuscire a concentrarsi sul resto della pagina.
- Le persone ipovedenti o con difficoltà di lettura, che non riescono a leggere un testo che continua a scomparire.
- Gli utenti di ingranditori di schermo, che possono perdere il punto in cui si trovano quando il contenuto cambia.
- Le persone fotosensibili, per le quali i contenuti lampeggianti possono essere fastidiosi.

## Come correggere

1. Elimina l'elemento `<blink>` e mantieni il suo testo in un elemento adatto come `<strong>` o `<span>`.
2. Se devi attirare l'attenzione su qualcosa, usa un'enfasi statica: il grassetto, un colore con contrasto sufficiente, un'icona o un'intestazione.
3. Non ricreare l'effetto con un'animazione CSS o uno script. Se il movimento è davvero necessario, fermalo entro cinque secondi o fornisci un pulsante di pausa visibile.
4. Rispetta l'impostazione `prefers-reduced-motion` per ogni animazione che mantieni.
5. Assicurati che il significato non dipenda solo dall'enfasi visiva; parole come "Importante:" aiutano tutti.

## Esempi

```html incorrect
<p><blink>I saldi finiscono stasera!</blink></p>
```

```html correct
<p><strong>I saldi finiscono stasera!</strong></p>
```
