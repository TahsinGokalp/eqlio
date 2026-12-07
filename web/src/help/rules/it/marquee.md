---
title: Sostituisci il testo scorrevole di marquee con un contenuto statico
criteria: 2.2.2
---

## Che cosa significa

La pagina usa un elemento `<marquee>`. Fa scorrere da soli testo o immagini sullo schermo e non offre alcun modo integrato per mettere in pausa, fermare o nascondere il movimento. L'elemento è obsoleto in HTML e i browser lo gestiscono in modo incoerente.

Il contenuto in movimento è difficile da leggere e difficile da ignorare. Chi legge lentamente può perdere del tutto un testo che continua a scorrere, e il movimento distoglie l'attenzione dal resto della pagina. Un contenuto che si muove per più di cinque secondi accanto ad altro contenuto deve poter essere messo in pausa, fermato o nascosto dall'utente, e `<marquee>` non lo permette.

La verifica trova l'elemento stesso. Non rileva altri tipi di contenuto in movimento, come animazioni CSS o testi scorrevoli generati da script, che una persona deve esaminare rispetto allo stesso requisito.

## Chi ne è colpito

- Le persone con disabilità cognitive o legate all'attenzione, che faticano a concentrarsi sul resto della pagina mentre qualcosa continua a muoversi.
- Le persone ipovedenti o con difficoltà di lettura, compresa la dislessia, che non riescono a leggere abbastanza in fretta un testo in movimento.
- Chi usa un ingranditore di schermo, che vede solo una parte dello schermo e perde il testo in movimento quando esce dalla vista.
- Le persone con disturbi vestibolari, per cui il movimento può causare malessere.

## Come correggere

1. Rimuovi l'elemento `<marquee>` e mostra il suo contenuto come normale testo statico.
2. Se il contenuto è un elenco di notizie o di avvisi, mostralo come un breve elenco, oppure mostra un elemento alla volta e permetti di passare da uno all'altro con dei pulsanti.
3. Se devi mantenere il movimento, realizzalo con CSS o script e offri un controllo visibile di pausa o di arresto che funzioni con la tastiera.
4. Rispetta la media query `prefers-reduced-motion` disattivando l'animazione per chi chiede meno movimento.
5. Assicurati che il messaggio completo sia disponibile senza dover aspettare che scorra.

## Esempi

```html incorrect
<marquee>I nostri uffici sono chiusi lunedì per manutenzione.</marquee>
```

```html correct
<p class="notice">I nostri uffici sono chiusi lunedì per manutenzione.</p>
```
