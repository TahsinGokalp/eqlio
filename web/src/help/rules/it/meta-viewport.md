---
title: Permetti di ingrandire la pagina
criteria: 1.4.4
---

## Che cosa significa

L'elemento `<meta name="viewport">` della pagina impedisce di ingrandirla. Imposta `user-scalable=no` (o `0`), oppure imposta `maximum-scale` così basso che la pagina non può essere ingrandita al doppio della sua dimensione.

Su telefoni e tablet, lo zoom con due dita è spesso l'unico modo per rendere leggibile un testo piccolo. Quando una pagina lo disattiva, chi ha bisogno di un testo più grande non ha modo di ottenerlo. Alcuni browser per dispositivi mobili ora ignorano queste impostazioni, ma molte app e molti browser incorporati le rispettano ancora, quindi la pagina non dovrebbe contarci.

## Chi ne è colpito

- Le persone ipovedenti che ingrandiscono il testo per leggerlo.
- Le persone anziane e chiunque legga su uno schermo piccolo con poca luce.
- Le persone con disabilità cognitive o di lettura, che seguono più facilmente un testo più grande.
- Chi ingrandisce per vedere piccoli dettagli in immagini, mappe o grafici.

## Come correggere

1. Rimuovi `user-scalable=no` o `user-scalable=0` dall'attributo `content`.
2. Rimuovi `maximum-scale`, oppure impostalo almeno a `2` (un valore di `5` o più è meglio, così si può ingrandire ben oltre il doppio).
3. Mantieni `width=device-width, initial-scale=1`, che è ciò di cui ha bisogno la maggior parte delle pagine responsive.
4. Verifica che il layout funzioni ancora con lo zoom: il testo deve ridisporsi e non essere tagliato né sovrapporsi.
5. Se lo zoom era stato disattivato per evitare che il layout saltasse, per esempio quando un campo del modulo riceve il focus, correggi invece la causa, per esempio dando ai campi dei moduli una dimensione del carattere di almeno 16px.

La verifica legge solo le impostazioni del viewport. Non può dire se la pagina funzioni ancora bene con lo zoom al 200%, quindi provalo tu stesso.

## Esempi

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
