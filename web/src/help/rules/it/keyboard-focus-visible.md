---
title: Mostra dove si trova il focus della tastiera
criteria: 2.4.7
---

## Che cosa significa

Quando si preme Tab, l'elemento che riceve il focus deve cambiare in modo visibile, così si vede dove ci si trova nella pagina. Durante la scansione un browser vero preme Tab attraverso la pagina. Per ogni fermata confronta l'elemento e l'area intorno (8 pixel per lato) con e senza focus.

La verifica segnala un errore quando sullo schermo non cambia nulla, di solito perché la pagina rimuove il contorno del browser con `outline: none` e non mette nulla al suo posto. Segnala un elemento da esaminare quando il cambiamento è molto piccolo, oppure quando il focus finisce su un elemento che è fuori dallo schermo o non ha dimensioni, come i link di un menu chiuso che è solo spostato fuori dalla vista.

La verifica può dire che qualcosa è cambiato, non se il cambiamento si nota facilmente. Una linea sottile e chiara può superare la verifica ed essere comunque difficile da vedere. Guarda tu stesso gli elementi segnalati e percorri la pagina con Tab per vedere dove va il focus.

## Chi ne è colpito

- Chi usa la tastiera, che non capisce quale link o pulsante sta per attivare.
- Le persone ipovedenti o con difficoltà di attenzione, che hanno bisogno di un indicatore del focus chiaro e marcato per non perdere il punto.
- Chi usa un sensore (switch) o il controllo vocale insieme alla tastiera.

## Come correggere

1. Dai a ogni elemento che può ricevere il focus uno stile di focus visibile, per esempio con `:focus-visible`.
2. Usa un contorno un po' distanziato dall'elemento, in un colore con un contrasto sufficiente sia rispetto all'elemento sia rispetto allo sfondo.
3. Non impostare mai `outline: none` o `outline: 0` senza una sostituzione almeno altrettanto visibile.
4. Nascondi i link di menu e pannelli chiusi con `display: none`, `visibility: hidden` o l'attributo `inert`, così il focus non finisce su qualcosa che non si vede.
5. Percorri la pagina con Tab e verifica di vedere sempre dove si trova il focus.

## Esempi

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Prodotti</a>
  <a href="/contact">Contatti</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Prodotti</a>
  <a href="/contact">Contatti</a>
</nav>
```
