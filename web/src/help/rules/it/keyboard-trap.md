---
title: Permetti al focus della tastiera di uscire da ogni parte della pagina
criteria: 2.1.2
---

## Che cosa significa

Chi usa la tastiera deve poter spostare il focus dentro una parte della pagina e farlo uscire di nuovo con la sola tastiera. Una trappola da tastiera è un punto in cui il focus resta bloccato: Tab continua a tornare sullo stesso elemento, o gira all'interno dello stesso gruppo di elementi, e nessun tasto lo fa uscire. Player incorporati, editor e finestre di dialogo costruite male ne sono cause frequenti.

Durante la scansione un browser vero preme Tab attraverso la pagina e, quando il focus smette di avanzare, prova Esc. La verifica segnala un errore quando Tab tiene il focus su un solo elemento, o lo fa girare all'interno di una parte della pagina che non ha pulsanti o link, ed Esc non lo libera. Segnala la parte da esaminare quando il focus gira all'interno di una parte che ha pulsanti o link ed Esc non lo libera, perché uno di questi potrebbe chiuderla, come il pulsante di chiusura di una finestra di dialogo.

La verifica usa solo Tab ed Esc. Un widget può prevedere un altro modo documentato per uscirne, e una persona deve decidere se quel modo è chiaro per gli utenti. Verifica con la tastiera le parti segnalate.

## Chi ne è colpito

- Chi usa la tastiera, che non riesce a raggiungere il resto della pagina e può dover ricaricarla o rinunciare.
- Chi usa uno screen reader, che si muove nella pagina con la tastiera.
- Chi usa un sensore (switch) o altri input simili alla tastiera.

## Come correggere

1. Fai in modo che Tab e Maiusc+Tab spostino il focus fuori da ogni widget, compresi i player incorporati e gli editor di testo.
2. Se un widget ha bisogno di Tab per sé, spiega agli utenti come uscirne prima che vi entrino, e fai in modo che quel modo funzioni.
3. Le finestre di dialogo che trattengono il focus al loro interno mentre sono aperte devono chiudersi con Esc e con un pulsante di chiusura visibile.
4. Quando una finestra di dialogo si chiude, riporta il focus sull'elemento che l'ha aperta.
5. Percorri l'intera pagina con Tab e Maiusc+Tab e verifica di poter sempre andare avanti.

## Esempi

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Modifica indirizzo</h2>
  …
  <button type="button" onclick="closeDialog()">Chiudi</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
