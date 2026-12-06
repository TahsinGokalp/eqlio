---
title: Rendi raggiungibili da tastiera gli elementi cliccabili
criteria: 2.1.1
---

## Che cosa significa

Tutto ciò che si può fare con il mouse deve essere possibile anche con la tastiera. Un `<div>` o uno `<span>` che reagisce ai clic sembra un pulsante, ma il browser non permette al focus della tastiera di raggiungerlo, quindi chi usa la tastiera non può usarlo.

La verifica segnala da esaminare gli elementi che sembrano cliccabili, perché hanno un cursore a puntatore o un attributo `onclick`, ma non possono ricevere il focus della tastiera e non contengono nulla che possa riceverlo. Non segnala mai un errore: un cursore a puntatore da solo non dimostra che l'elemento faccia qualcosa, e la stessa azione può essere disponibile in un altro modo.

I gestori del clic aggiunti con uno script non si vedono dalla pagina, quindi la verifica può non trovare alcuni elementi. Prova la pagina con la tastiera per trovarli.

## Chi ne è colpito

- Chi usa la tastiera, che non riesce a raggiungere o attivare il controllo.
- Chi usa un sensore (switch) o altri input simili alla tastiera.
- Chi usa uno screen reader, a cui non viene detto che l'elemento è un controllo.
- Chi usa il controllo vocale, che potrebbe non riuscire a nominare l'elemento.

## Come correggere

1. Usa un `<button>` per le azioni e un `<a href>` per i link. Possono ricevere il focus e funzionano con Invio e Spazio senza codice aggiuntivo.
2. Se devi costruire un controllo personalizzato, dagli `tabindex="0"`, un `role` adatto (come `role="button"`) e la gestione dei tasti Invio e Spazio.
3. Dai al controllo un indicatore del focus visibile e un nome accessibile.
4. Rimuovi il cursore a puntatore dagli elementi che non fanno nulla quando vengono cliccati.

## Esempi

```html incorrect
<div class="add-to-cart" onclick="addToCart()">Aggiungi al carrello</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">Aggiungi al carrello</button>
```
