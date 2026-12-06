---
title: Rendi raggiungibili da tastiera le aree scorrevoli
criteria: 2.1.1, 2.1.3
---

## Che cosa significa

Un elemento della pagina ha una propria barra di scorrimento, perché il suo contenuto è più grande del riquadro e il suo `overflow` è impostato su `auto` o `scroll`. Però né l'elemento né nulla al suo interno può ricevere il focus della tastiera.

Chi usa il mouse o lo schermo touch può scorrere l'area, ma chi usa la tastiera non può spostarvi il focus, quindi i tasti freccia e Pag giù fanno scorrere invece l'intera pagina. Il contenuto tagliato non si può mai leggere. Alcuni browser ora rendono da soli queste aree capaci di ricevere il focus, ma non tutti, quindi la pagina non dovrebbe contarci.

## Chi ne è colpito

- Chi usa la tastiera, che non può scorrere l'area per vedere il contenuto nascosto.
- Le persone con disabilità motorie che usano un sensore (switch) o altri input simili alla tastiera.
- Chi usa uno screen reader, che potrebbe non sapere che l'area scorre o che cosa contiene.

## Come correggere

1. Aggiungi `tabindex="0"` all'elemento che scorre, così chi usa la tastiera può dargli il focus e scorrere con i tasti freccia.
2. Dagli un nome e un ruolo, così gli screen reader annunciano che cos'è, per esempio `role="region"` con `aria-label` o con `aria-labelledby` che punta alla sua intestazione.
3. Assicurati che il contorno del focus sia ben visibile sull'elemento.
4. Se l'area contiene link o campi dei moduli, verifica che dare loro il focus porti in vista anche la parte nascosta; se tutto il contenuto si può raggiungere così, non serve una fermata di tabulazione in più.
5. Chiediti se lo scorrimento interno serva davvero. Lasciare che il contenuto cresca con la pagina è spesso più semplice per tutti.

La verifica trova le aree scorrevoli senza un elemento che possa ricevere il focus. Non può dire se ogni parte del contenuto sia raggiungibile, quindi prova con la tastiera.

## Esempi

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Termini e condizioni …</p>
  <p>Altro testo che non entra …</p>
</div>
```

```html correct
<h2 id="terms-heading">Termini e condizioni</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Termini e condizioni …</p>
  <p>Altro testo che non entra …</p>
</div>
```
