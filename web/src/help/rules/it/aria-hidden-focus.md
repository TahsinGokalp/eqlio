---
title: Tieni il contenuto nascosto fuori dall'ordine del focus
criteria: 4.1.2
---

## Cosa significa

Un elemento contrassegnato con `aria-hidden="true"` può ancora ricevere il focus della tastiera, perché può ricevere il focus esso stesso o perché contiene link, pulsanti, campi del modulo o elementi con un `tabindex` uguale o maggiore di zero. `aria-hidden` rimuove il contenuto da ciò che la tecnologia assistiva comunica, ma non impedisce al browser di spostarvi il focus.

Il risultato è una tappa "fantasma" nell'ordine di tabulazione. Un utente di screen reader preme Tab e arriva su qualcosa che viene annunciato senza nome né ruolo, o non viene annunciato affatto. Non può sapere cosa ha il focus né cosa succederà se preme Invio.

Di solito deriva da menu fuori schermo, caroselli che nascondono le diapositive non attive, o contenuti duplicati nascosti agli screen reader senza essere resi anche non focalizzabili.

## Chi ne risente

- Gli utenti di screen reader, che raggiungono tappe del focus mute o prive di significato.
- Gli utenti ipovedenti che usano la tastiera, che possono perdere di vista dove è finito il focus quando arriva su contenuti nascosti o fuori schermo.
- Gli utenti del controllo vocale, che possono non riuscire a indicare l'elemento che ha il focus.

## Come correggere

1. Decidi se il contenuto deve essere nascosto a tutti. Se in questo momento non deve essere visibile, nascondilo del tutto con l'attributo `hidden` o con `display: none`; così `aria-hidden` non serve affatto.
2. Se il contenuto resta visibile ma deve essere saltato, fai in modo che nulla al suo interno possa ricevere il focus: aggiungi `tabindex="-1"` a link e controlli personalizzati e `disabled` ai campi del modulo, oppure usa l'attributo `inert` sul contenitore.
3. Se il contenuto è pensato per essere usato, rimuovi invece `aria-hidden`.
4. Ricorda di annullare queste modifiche quando il contenuto torna attivo, per esempio quando si apre un menu o una diapositiva diventa quella corrente.
5. La verifica trova contenuti che possono ricevere il focus all'interno di aree nascoste; prova a percorrere la pagina con il tasto Tab per confermare che il focus non sparisca mai.

## Esempi

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Home</a>
  <a href="/contact">Contatti</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Home</a>
  <a href="/contact">Contatti</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Diapositiva precedente</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Diapositiva precedente</button>
</div>
```
