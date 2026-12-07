---
title: Dai un'etichetta testuale ai pulsanti input
criteria: 4.1.2
---

## Che cosa significa

Un `<input>` di tipo `button`, `submit` o `reset` non ha un nome accessibile. Per questi pulsanti, l'etichetta visibile viene dall'attributo `value`. Un input `type="button"` senza `value`, o con un valore vuoto, appare come un pulsante vuoto, e la tecnologia assistiva annuncia solo "pulsante", senza dire che cosa fa.

Gli input submit e reset ricevono dal browser un'etichetta predefinita ("Invia", "Reimposta") quando manca `value`, quindi di solito superano la verifica. La regola li segnala comunque quando è impostato esplicitamente `value=""`, che elimina quell'etichetta predefinita.

La verifica può dire se un nome esiste. Non può dire se "Vai" o "OK" sia abbastanza chiaro nel contesto; una persona dovrebbe leggere l'etichetta accanto al modulo a cui appartiene.

## Chi ne è colpito

- Chi usa uno screen reader, che sente "pulsante" senza alcuna indicazione di ciò che farà.
- Chi usa il controllo vocale, che ha bisogno di un nome da pronunciare per premere il pulsante.
- Chi vede, perché quando manca `value` vede un controllo vuoto o poco chiaro.
- Le persone con disabilità cognitive, che si affidano a etichette chiare e specifiche.

## Come correggere

1. Aggiungi un attributo `value` che dica che cosa fa il pulsante: `value="Cerca"`, `value="Aggiungi al carrello"`.
2. Preferisci un verbo specifico a uno generico; "Invia messaggio" è più chiaro di "Invia".
3. Se ti serve un'icona o un contenuto più complesso, usa invece un elemento `<button>`, che può contenere testo e immagini.
4. Usa `aria-label` solo quando non c'è modo di dare al pulsante un testo visibile, e mantienilo coerente con l'eventuale icona mostrata.
5. Rimuovi `value=""` dagli input submit e reset, a meno che non lo sostituisca con un testo vero.
6. Evita `type="reset"` dove possibile: è facile premerlo per errore e cancella i dati inseriti dall'utente.

## Esempi

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Applica i filtri" onclick="applyFilters()">
<input type="submit" value="Invia messaggio">
```
