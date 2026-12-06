---
title: Inizia la pagina con un link per saltare al contenuto che funzioni
criteria: 2.4.1
---

## Che cosa significa

Un link per saltare al contenuto permette a chi usa la tastiera di oltrepassare l'intestazione e la navigazione che si ripetono su ogni pagina e di andare direttamente al contenuto principale. Di solito è il primo link della pagina, nascosto finché non riceve il focus.

Durante la scansione un browser vero preme Tab attraverso la pagina. La verifica segnala un errore quando una delle prime tre fermate di Tab è un link a un punto della stessa pagina, ma la sua destinazione non esiste oppure seguirlo non vi sposta il focus. Segnala la pagina da esaminare quando tra le prime fermate non c'è un link del genere e prima del contenuto principale ci sono almeno cinque fermate, o dieci in una pagina senza un landmark `<main>`.

Una pagina senza un link per saltare al contenuto può comunque permettere di oltrepassare i blocchi ripetuti grazie a landmark e intestazioni, tra cui chi usa uno screen reader può saltare. La verifica non può giudicare se basti, quindi per le pagine segnalate da esaminare decide una persona.

## Chi ne è colpito

- Chi usa la tastiera, che altrimenti dovrebbe premere Tab attraverso tutta la navigazione su ogni pagina.
- Chi usa un sensore (switch) o altri metodi di input lenti, per cui ogni passaggio in più costa fatica.
- Chi usa un ingranditore di schermo, che potrebbe non vedere dove inizia il contenuto principale.

## Come correggere

1. Fai di un link "Vai al contenuto principale" il primo elemento della pagina che può ricevere il focus.
2. Puntalo sull'`id` del contenuto principale, per esempio `href="#main"` e `<main id="main">`.
3. Se seguire il link non sposta il focus in tutti i browser, aggiungi `tabindex="-1"` alla destinazione.
4. Il link può restare nascosto finché non riceve il focus, ma a quel punto deve diventare visibile.
5. Segui il link con la tastiera e verifica che la successiva pressione di Tab porti al primo elemento del contenuto principale.

## Esempi

```html incorrect
<a href="#content" class="skip-link">Vai al contenuto principale</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Vai al contenuto principale</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
