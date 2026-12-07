---
title: Fai in modo che l'ordine di tabulazione segua l'ordine visivo
criteria: 2.4.3
---

## Che cosa significa

Quando si preme Tab, il focus deve spostarsi nella pagina in un ordine che ne rispetti il significato, di solito l'ordine in cui si legge il contenuto. Se il focus salta qua e là, si perde il punto in cui ci si trova e si possono tralasciare parti della pagina.

Durante la scansione un browser vero preme Tab attraverso la pagina. La verifica non segnala mai un errore, solo elementi da esaminare: quando il focus torna indietro verso l'alto di più di mezza altezza dello schermo, e quando un elemento ha un `tabindex` positivo. Per i salti vengono ignorate le fermate negli elementi fissi o sticky, come un'intestazione sticky.

Non ogni salto è un problema: il focus può giustamente risalire a una barra laterale o passare alla colonna successiva di un layout. Una persona deve decidere se l'ordine ha ancora senso, quindi percorri tu stesso con Tab i punti segnalati.

## Chi ne è colpito

- Chi usa la tastiera, che si aspetta che il focus si sposti nell'ordine di lettura.
- Chi usa un ingranditore di schermo, che vede solo una parte dello schermo e perde il punto quando il focus salta.
- Chi usa uno screen reader, per cui l'ordine del codice decide l'ordine in cui la pagina viene letta.
- Chi ha difficoltà di attenzione o di memoria.

## Come correggere

1. Metti gli elementi nel codice nello stesso ordine in cui appaiono sullo schermo.
2. Non usare un `tabindex` positivo (come `tabindex="1"`). Usa `tabindex="0"` o nessun `tabindex`, e cambia invece l'ordine del codice.
3. Evita CSS che cambia l'ordine visivo in un modo che ne cambia il significato, come `order`, `flex-direction: row-reverse` o il posizionamento assoluto.
4. Percorri la pagina con Tab e verifica che l'ordine abbia senso.

## Esempi

```html incorrect
<form>
  <label for="name">Nome</label>
  <input id="name" tabindex="2">
  <label for="email">E-mail</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Invia</button>
</form>
```

```html correct
<form>
  <label for="name">Nome</label>
  <input id="name">
  <label for="email">E-mail</label>
  <input id="email">
  <button>Invia</button>
</form>
```
