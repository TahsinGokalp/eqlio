---
title: Dai un'etichetta a ogni elenco a discesa
criteria: 4.1.2
---

## Che cosa significa

Un elemento `<select>` non ha un nome accessibile. Non gli è collegato alcun `<label>` e non ha `aria-label` né `aria-labelledby`. Uno screen reader annuncia una casella combinata e l'opzione selezionata, ma non a che cosa serve la scelta.

Chi vede può intuire lo scopo dal testo vicino o dalla prima opzione, come "Scegli…". La tecnologia assistiva non fa questo collegamento, e la prima opzione scompare dalla vista non appena se ne seleziona un'altra.

## Chi ne è colpito

- Chi usa uno screen reader, che sente un elenco senza alcuna spiegazione del suo scopo.
- Chi usa il controllo vocale, che ha bisogno di un'etichetta visibile da pronunciare per selezionare il campo.
- Le persone con disabilità cognitive, che traggono vantaggio da un'etichetta chiara e sempre presente.
- Chi usa il mouse o lo schermo touch, che può cliccare un vero `<label>` per dare il focus al campo.

## Come correggere

1. Aggiungi un `<label>` visibile con un attributo `for` che corrisponda all'`id` del `<select>`, oppure racchiudi il `<select>` all'interno del `<label>`.
2. Se il design ha un testo visibile che fa da etichetta, come l'intestazione di una colonna di una tabella, punta `aria-labelledby` su di esso.
3. Usa `aria-label` solo quando non c'è davvero spazio per un testo visibile, e fai in modo che lo scopo sia chiaro dal contesto.
4. Non affidarti a un'opzione segnaposto come "Seleziona…" o a `title` come unica etichetta.
5. Mantieni breve il testo dell'etichetta e fallo corrispondere a ciò che si vede, così chi usa il controllo vocale può pronunciarlo.

La verifica può dire se esiste un nome. Non può dire se il nome sia chiaro; deve giudicarlo una persona.

## Esempi

```html incorrect
<p>Paese</p>
<select id="country">
  <option value="">Scegli…</option>
  <option value="de">Germania</option>
</select>
```

```html correct
<label for="country">Paese</label>
<select id="country">
  <option value="">Scegli…</option>
  <option value="de">Germania</option>
</select>
```
