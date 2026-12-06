---
title: Dai un'etichetta a ogni campo del modulo
criteria: 4.1.2
---

## Che cosa significa

Un campo del modulo come un `<input>`, un `<select>` o una `<textarea>` non ha un nome accessibile. Nulla dice alla tecnologia assistiva a che cosa serve il campo: non è collegato a un elemento `<label>`, non ha `aria-label` né `aria-labelledby` e non ha un `title`. Lo screen reader dice allora solo "modifica testo" o "casella combinata", e l'utente deve indovinare che cosa scrivere.

Il testo segnaposto non è un sostituto affidabile. Scompare non appena l'utente inizia a scrivere, ha spesso un contrasto basso e non viene trattato come etichetta in modo coerente da browser e tecnologie assistive.

La verifica può dire se un campo ha un nome. Non può dire se il nome sia chiaro o corrisponda a ciò che il campo chiede davvero; una persona dovrebbe leggere le etichette nel loro contesto.

## Chi ne è colpito

- Chi usa uno screen reader, che non vede il testo vicino e dipende dal nome del campo.
- Chi usa il controllo vocale, che pronuncia l'etichetta di un campo per spostarsi su di esso.
- Le persone con disabilità cognitive o di memoria, che hanno bisogno che l'etichetta resti visibile mentre scrivono.
- Le persone con disabilità motorie, che traggono vantaggio da un `<label>` cliccabile che rende l'obiettivo più grande.

## Come correggere

1. Aggiungi un `<label>` visibile per ogni campo e collegalo con `for` e un `id` corrispondente, oppure racchiudi il campo all'interno del `<label>`.
2. Fai in modo che il testo dell'etichetta descriva che cosa inserire: "Indirizzo e-mail", "Data di nascita".
3. Se un'etichetta visibile davvero non trova posto nel design, come un unico campo di ricerca accanto a un pulsante "Cerca", usa `aria-label` oppure punta `aria-labelledby` su un testo esistente.
4. Non affidarti al solo `placeholder`. Puoi mantenerlo per un valore di esempio, ma aggiungi anche una vera etichetta.
5. Per un gruppo di pulsanti di opzione o di caselle di controllo, etichetta ogni opzione e racchiudi il gruppo in un `<fieldset>` con una `<legend>`.
6. Gli input nascosti (`type="hidden"`) non hanno bisogno di etichette.

## Esempi

```html incorrect
<p>E-mail</p>
<input type="email" name="email" placeholder="nome@example.com">
```

```html correct
<label for="email">E-mail</label>
<input type="email" id="email" name="email" placeholder="nome@example.com">
```
