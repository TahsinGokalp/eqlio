---
title: Aggiungi gli stati e le proprietà richiesti dal ruolo
criteria: 4.1.2
---

## Cosa significa

Un elemento ha un `role` che per funzionare richiede determinati stati o proprietà ARIA, e almeno uno di questi manca. Per esempio, `role="checkbox"` e `role="switch"` richiedono `aria-checked`, `role="slider"` richiede `aria-valuenow` e `role="combobox"` richiede `aria-expanded`. Gli elementi nativi come `<input type="checkbox">` forniscono queste informazioni da soli; i widget personalizzati costruiti con `<div>` o `<span>` devono fornirle nel codice.

Senza l'attributo richiesto, la tecnologia assistiva non può comunicare la condizione attuale del widget. Uno screen reader può dire "casella di controllo" senza dire se è selezionata, o "dispositivo di scorrimento" senza un valore, così l'utente non sa in che stato si trova il controllo né se la sua azione ha cambiato qualcosa.

La verifica trova gli attributi mancanti. Non può dire se i valori impostati vengono mantenuti aggiornati mentre l'utente interagisce, quindi questo va comunque provato.

## Chi ne risente

- Gli utenti di screen reader, che non sentono se un controllo è attivo o disattivo, aperto o chiuso, né quale valore contiene.
- Gli utenti di display braille, che perdono le stesse informazioni sullo stato.
- Gli utenti del controllo vocale e dei sensori (switch), i cui strumenti possono descrivere il controllo in modo errato.

## Come correggere

1. Se possibile, usa invece l'elemento nativo: `<input type="checkbox">`, `<input type="range">` o `<select>`. Lo stato viene allora gestito dal browser.
2. Se mantieni il widget personalizzato, aggiungi ogni attributo richiesto con un valore iniziale valido, come `aria-checked="false"`.
3. Aggiorna l'attributo da script ogni volta che lo stato cambia, che sia con il mouse, la tastiera o il tocco.
4. Controlla che il `role` sia quello che intendevi. Se un attributo richiesto non ha senso per il tuo widget, forse il widget ha bisogno di un ruolo diverso.
5. Prova il widget con uno screen reader per confermare che lo stato venga annunciato e cambi quando lo azioni.

## Esempi

```html incorrect
<div role="checkbox" tabindex="0">Avvisami via email delle nuove versioni</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Seleziona una città</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Avvisami via email delle nuove versioni</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Seleziona una città</div>
```
