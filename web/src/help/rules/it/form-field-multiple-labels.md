---
title: Usa un solo elemento label per ogni campo del modulo
criteria: 3.3.2
---

## Cosa significa

Un campo del modulo è collegato a più di un elemento `<label>`, tramite diversi elementi `<label for>` con la stessa destinazione oppure tramite un `<label>` che racchiude il campo insieme a un `<label for>`. I browser e le tecnologie assistive gestiscono questa situazione in modo incoerente: alcuni leggono tutte le etichette, altri solo la prima, altri solo l'ultima. Gli utenti possono sentire un nome del campo incompleto o confuso.

Succede spesso quando un suggerimento o un messaggio di errore viene marcato come un secondo `<label>`, o quando un design ripete l'etichetta per gli schermi piccoli.

La verifica automatica conta le etichette che puntano a un campo. Non può dire quale contenga il vero nome, né se il testo in più è un suggerimento che andrebbe altrove; decidilo in base al contenuto.

## Chi ne risente

- Gli utenti di screen reader, che possono sentire solo una parte dell'etichetta, o un suggerimento dove si aspettano il nome del campo.
- Gli utenti del controllo vocale, che possono non sapere quale testo dell'etichetta pronunciare per raggiungere il campo.
- Le persone con disabilità cognitive, che traggono vantaggio da un'unica etichetta chiara e coerente per ogni campo.

## Come correggere

1. Mantieni per ogni campo un solo `<label>`, che contenga il nome del campo.
2. Trasforma i suggerimenti, gli esempi di formato e i messaggi di errore in elementi normali, come uno `<span>` o un `<p>`, e collegali con `aria-describedby` sul campo.
3. Se un'etichetta deve davvero combinare più parti di testo visibile, usa `aria-labelledby` con un elenco di valori `id` invece di elementi `<label>` aggiuntivi.
4. Non combinare un `<label>` che racchiude il campo con un `<label for>` separato per lo stesso campo.
5. Se esiste un'etichetta duplicata per un'altra dimensione dello schermo, mostra o nascondi un unico elemento con il CSS invece di averne due.

## Esempi

```html incorrect
<label for="dob">Data di nascita</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Usa il formato GG/MM/AAAA</label>
```

```html correct
<label for="dob">Data di nascita</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Usa il formato GG/MM/AAAA</p>
```
