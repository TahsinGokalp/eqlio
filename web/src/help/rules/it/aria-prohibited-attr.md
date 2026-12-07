---
title: Non usare attributi ARIA vietati per l'elemento
criteria: 4.1.2
---

## Cosa significa

Un elemento usa un attributo ARIA esplicitamente vietato per il suo ruolo. Il caso più comune è un nome, `aria-label` o `aria-labelledby`, su un elemento che non può averne uno. Rientrano qui i semplici elementi `<div>` e `<span>` senza ruolo (il loro ruolo è `generic`), gli elementi con `role="presentation"` o `role="none"` e i ruoli a livello di testo come `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` e `caption`.

I browser e gli screen reader gestiscono questi attributi in modo incoerente. Alcuni ignorano l'etichetta, così il testo non arriva mai all'utente; altri la leggono al posto del contenuto, così il testo visibile va perso. In entrambi i casi l'autore non può fare affidamento su ciò che viene ascoltato.

La verifica trova l'attributo vietato. Non può sapere cosa intendesse l'autore, quindi devi decidere come esprimere correttamente quell'informazione.

## Chi ne risente

- Gli utenti di screen reader, che possono perdere l'etichetta o il contenuto che ha sostituito, a seconda del software.
- Gli utenti di display braille, che incontrano la stessa incoerenza.
- Gli utenti del controllo vocale, che non possono contare sull'etichetta per indicare l'elemento.

## Come correggere

1. Chiediti a cosa doveva servire l'etichetta. Se aggiunge un'informazione che gli utenti vedenti ricavano da un'icona o da un simbolo, inserisci quell'informazione come testo visibile o come testo nascosto visivamente all'interno dell'elemento.
2. Se l'elemento è in realtà un'immagine fatta di testo o simboli, come una valutazione a stelle, dagli `role="img"` e mantieni l'`aria-label`.
3. Se l'elemento è in realtà interattivo, usa un controllo vero e proprio come `<button>`, che può avere un nome.
4. Se l'etichetta ripete un testo visibile, rimuovila semplicemente.
5. Per `role="none"` o `role="presentation"`, rimuovi il ruolo o l'attributo; un elemento non può essere allo stesso tempo privo di semantica e avere un nome.

## Esempi

```html incorrect
<span aria-label="Valutazione: 4 su 5">★★★★☆</span>
<p aria-label="Importante">Il pagamento è dovuto il primo giorno del mese.</p>
```

```html correct
<span role="img" aria-label="Valutazione: 4 su 5">★★★★☆</span>
<p><strong>Importante:</strong> il pagamento è dovuto il primo giorno del mese.</p>
```
