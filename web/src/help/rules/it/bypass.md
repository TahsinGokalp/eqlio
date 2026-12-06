---
title: Fornisci un modo per saltare i contenuti ripetuti
criteria: 2.4.1
---

## Cosa significa

La pagina non offre alcun modo per saltare i blocchi che si ripetono su ogni pagina, come l'intestazione del sito e la navigazione principale. La verifica cerca almeno uno di questi elementi: un landmark `<main>` (o `role="main"`), un link per saltare al contenuto che punta al contenuto principale, oppure intestazioni che segnano l'inizio delle sezioni. Non ne ha trovato nessuno.

Senza di essi, chi usa la tastiera deve scorrere con il tasto Tab tutte le voci di menu su ogni pagina prima di arrivare al contenuto, e chi usa uno screen reader non ha un modo rapido per raggiungere il punto in cui la pagina inizia davvero.

La verifica automatica può solo confermare che esiste uno di questi meccanismi. Non può dire se un link per saltare al contenuto funziona davvero, se l'elemento `<main>` racchiude il contenuto giusto o se le intestazioni sono collocate in modo sensato. Provali manualmente.

## Chi ne risente

- Gli utenti della tastiera, che possono dover premere decine di tasti per superare la navigazione su ogni pagina.
- Gli utenti di screen reader, che si basano su landmark e intestazioni per spostarsi nella pagina.
- Le persone con disabilità motorie che usano sensori (switch) o altri metodi di input lenti, per le quali ogni passaggio in più è faticoso.

## Come correggere

1. Racchiudi il contenuto principale di ogni pagina in un unico elemento `<main>`.
2. Usa `<header>`, `<nav>` e `<footer>` per le altre aree, così la tecnologia assistiva può elencarle come landmark.
3. Aggiungi un link "Vai al contenuto principale" come primo elemento che può ricevere il focus. Può restare nascosto finché non riceve il focus, ma a quel punto deve diventare visibile.
4. Fai puntare il link all'`id` del contenuto principale e controlla che, quando viene usato, il focus si sposti davvero lì.
5. Dai al contenuto principale un'intestazione, di solito un `<h1>`, così funziona anche la navigazione per intestazioni.

## Esempi

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Storico ordini</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Vai al contenuto principale</a>
  <header><nav aria-label="Principale">...</nav></header>
  <main id="main"><h1>Storico ordini</h1>...</main>
</body>
```
