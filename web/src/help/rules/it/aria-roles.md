---
title: Usa solo valori validi per i ruoli ARIA
criteria: 4.1.2
---

## Cosa significa

Un elemento ha un attributo `role` il cui valore non è un ruolo ARIA reale e utilizzabile. Può trattarsi di un errore di battitura (`navgation`), di un valore inventato (`nav`, `card`, `tooltip-trigger`) o di un ruolo astratto. I ruoli astratti come `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` e `composite` esistono solo per organizzare la specifica; gli autori non devono applicarli agli elementi.

I browser ignorano i valori di ruolo che non riconoscono. Se nessuno dei valori dell'attributo è valido, l'elemento torna al suo ruolo nativo, o a nessun ruolo significativo nel caso di un `<div>` o di uno `<span>`. Probabilmente l'autore voleva un landmark, un widget o una struttura diversa, e gli utenti della tecnologia assistiva non la ricevono mai.

La verifica conferma che ogni valore di ruolo sia un ruolo valido e non astratto. Non può dire se il ruolo scelto è quello giusto per l'elemento, quindi serve comunque una valutazione.

## Chi ne risente

- Gli utenti di screen reader, che perdono i landmark per la navigazione o sentono controlli senza il ruolo previsto.
- Gli utenti di display braille, che ricevono le stesse informazioni mancanti.
- Gli utenti del controllo vocale, i cui comandi dipendono dal sapere che tipo di controllo è un elemento.

## Come correggere

1. Controlla l'ortografia confrontandola con l'elenco dei ruoli della specifica ARIA. I valori di ruolo sono in minuscolo.
2. Sostituisci i valori inventati o astratti con il ruolo concreto che ti serve, come `navigation`, `button` o `tabpanel`.
3. Meglio ancora, usa l'elemento nativo che ha già quel ruolo: `<nav>`, `<button>`, `<main>`, `<header>` e così via.
4. Se il valore era solo un aggancio per stili o script, spostalo in una classe o in un attributo data.
5. Se indichi più ruoli come alternative, assicurati che almeno il primo sia valido e ampiamente supportato.

## Esempi

```html incorrect
<div role="nav">
  <a href="/">Home</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Commento"></div>
```

```html correct
<nav>
  <a href="/">Home</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Commento"></div>
```
