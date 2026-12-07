---
title: Dai un nome ai campi di inserimento personalizzati
criteria: 4.1.2
---

## Cosa significa

Un elemento con un ruolo di campo di inserimento non ha un nome accessibile. I ruoli interessati sono `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` e `textbox`. Si tratta di campi personalizzati, di solito costruiti con elementi `<div>` e script, quindi non possono usare un `<label for>` come fanno i controlli nativi dei moduli. Il loro nome deve venire da `aria-label`, `aria-labelledby` o `title`.

Un campo senza nome viene annunciato solo con il suo ruolo, per esempio "testo modificabile" o "dispositivo di scorrimento". L'utente non può sapere cosa scrivere o scegliere. Il testo segnaposto o un'intestazione vicina non contano, a meno che non siano collegati al campo nel codice.

La verifica trova i campi senza alcun nome. Non può dire se un nome è corretto o corrisponde all'etichetta visibile; questo deve essere controllato da una persona.

## Chi ne risente

- Gli utenti di screen reader, che arrivano su un campo senza sapere a cosa serve.
- Gli utenti del controllo vocale, che di solito attivano un campo pronunciando la sua etichetta visibile; funziona solo se l'etichetta è anche il nome del campo.
- Le persone con disabilità cognitive che usano strumenti che leggono ad alta voce le etichette o semplificano i moduli.

## Come correggere

1. Valuta di usare invece un elemento nativo: `<input>`, `<select>` o `<textarea>` con un `<label>` coprono la maggior parte delle esigenze e includono il supporto della tastiera.
2. Se mantieni il campo personalizzato, dagli un'etichetta visibile e collegala con `aria-labelledby`, che punta all'`id` dell'etichetta.
3. Se non c'è spazio per un'etichetta visibile, usa `aria-label`, ma assicurati che lo scopo resti chiaro anche agli utenti vedenti, per esempio grazie a un'icona e al suo tooltip.
4. Fai corrispondere il nome al testo dell'etichetta visibile, o almeno fallo iniziare con esso, così i comandi vocali funzionano.
5. Non affidarti solo ad `aria-placeholder` o al testo segnaposto; è un suggerimento, non un nome.

## Esempi

```html incorrect
<p>Note per la consegna</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Note per la consegna</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Volume"></div>
```
