---
title: Dai a ogni frame un titolo che lo distingua dagli altri
criteria: 4.1.2
---

## Cosa significa

Due o più elementi `<iframe>` o `<frame>` della pagina hanno lo stesso nome accessibile, di solito lo stesso attributo `title`. Gli screen reader possono elencare tutti i frame di una pagina e permettono di passare direttamente a uno di essi. Quando più voci di quell'elenco hanno lo stesso testo, per esempio "Contenuto incorporato" tre volte, una persona deve entrare in ciascuno per scoprire cosa contiene.

Il nome di un frame funziona come il cartello su una porta. È utile solo se i cartelli su porte diverse sono diversi. La verifica confronta i nomi e segnala i duplicati esatti. Non può dire se due nomi diversi sono comunque troppo vaghi per essere distinti, come "Video" e "Lettore video"; serve la valutazione di una persona.

Se due frame caricano davvero lo stesso contenuto, dare loro lo stesso nome può essere corretto. In quel caso, chiediti se entrambi i frame devono davvero trovarsi nella pagina.

## Chi ne risente

- Gli utenti di screen reader che consultano un elenco di frame o si spostano da un frame all'altro.
- Gli utenti del controllo vocale, che possono pronunciare il nome di un frame per spostarvi il focus.
- Le persone con disabilità cognitive, che traggono vantaggio da etichette chiare e distinte per ogni area della pagina.

## Come correggere

1. Trova i frame che hanno lo stesso nome e capisci cosa contiene davvero ciascuno.
2. Riscrivi ogni `title` in modo che descriva quel frame in particolare: "Mappa della sede di Berlino" e "Mappa della sede di Monaco" invece di "Mappa" due volte.
3. Mantieni i titoli brevi e metti per prima la parola che li distingue, così le persone sentono subito la differenza.
4. Se i frame sono generati da un modello, passa al modello l'argomento specifico invece di una stringa fissa.
5. Se è presente anche un `aria-label` o un `aria-labelledby`, ricorda che prevale su `title`; rendi univoco anche quel nome.

## Esempi

```html incorrect
<iframe src="https://video.example/v/123" title="Video"></iframe>
<iframe src="https://video.example/v/456" title="Video"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Video: configurare l'account"></iframe>
<iframe src="https://video.example/v/456" title="Video: invitare il team"></iframe>
```
