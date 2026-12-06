---
title: Non nascondere l'intera pagina alla tecnologia assistiva
criteria: 1.3.1, 4.1.2
---

## Cosa significa

L'elemento `<body>` ha `aria-hidden="true"`. Questo attributo rimuove un elemento e tutto il suo contenuto dall'albero dell'accessibilità, quindi sul body nasconde l'intera pagina. Gli utenti vedenti continuano a vedere e usare tutto, ma uno screen reader non trova nulla da leggere, oppure si comporta in modo imprevedibile quando l'utente raggiunge con il tasto Tab controlli che gli è stato detto non esistono.

Spesso succede per errore. Gli script di finestre di dialogo e menu a volte impostano `aria-hidden` sullo sfondo per tenere gli utenti di screen reader all'interno di una finestra di dialogo aperta, e un bug o una finestra di dialogo posta tra i figli diretti del body possono finire per nascondere il body stesso. A volte l'attributo rimane dopo la chiusura della finestra di dialogo.

La verifica trova l'attributo sul body nel momento in cui la pagina è stata analizzata. Se compare solo in certi stati, verifica anche quegli stati.

## Chi ne risente

- Gli utenti di screen reader, che possono trovare una pagina vuota o nessun contenuto.
- Gli utenti di display braille, per lo stesso motivo.
- Gli utenti del controllo vocale, i cui strumenti possono non trovare alcun link o pulsante da attivare.

## Come correggere

1. Rimuovi `aria-hidden` da `<body>`. Lì non ha alcun uso corretto.
2. Se lo aggiunge uno script, trova il codice (spesso una libreria per finestre modali, pannelli laterali o menu) e modificalo perché agisca sul contenuto dietro la finestra di dialogo, non sul body.
3. Per mantenere il focus e la lettura all'interno di una finestra modale aperta, valuta l'attributo `inert` sul contenuto della pagina esterno alla finestra di dialogo, oppure un `<dialog>` nativo aperto con `showModal()`, che se ne occupa da solo.
4. Posiziona le finestre di dialogo fuori dal contenitore del contenuto principale, così quel contenitore può essere nascosto o reso inerte senza influire sulla finestra di dialogo.
5. Assicurati che tutto ciò che aggiungi all'apertura di una finestra di dialogo venga rimosso alla sua chiusura.

## Esempi

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Accedi">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Accedi">…</div>
</body>
```
