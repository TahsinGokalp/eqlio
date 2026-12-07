---
title: Mantieni visibili i bordi dei controlli e le icone con i colori forzati
criteria: 1.4.11
---

## Cosa significa

Con i colori forzati, come un tema a contrasto elevato di Windows, il browser sostituisce i colori della pagina con un piccolo insieme scelto dalla persona. I colori di sfondo assumono il colore di sfondo del tema, e le sfumature di sfondo e le ombre dei riquadri vengono rimosse. Un pulsante o un campo la cui forma era indicata solo da uno di questi elementi perde il suo bordo, e le persone non riescono più a vedere dove si trova. Un'icona disegnata come forma colorata può trasformarsi in un blocco piatto di un solo colore, oppure scomparire.

Questa verifica viene eseguita solo quando il progetto attiva la modalità dei colori forzati. Durante la scansione un vero browser attiva `forced-colors: active`. La verifica segnala i controlli, come pulsanti, campi del modulo ed elementi con `role="button"`, che non hanno un bordo e la cui forma era indicata solo da un colore di sfondo, da una sfumatura o da un'ombra. Segnala anche le piccole immagini senza testo, come icone SVG, maschere CSS e icone di sfondo fino a 96 pixel, che diventano un unico colore piatto. Un caso tipico è un'icona disegnata con `mask-image` e `background-color`.

Ogni risultato resta da rivedere: la verifica vede che il bordo o l'immagine sono cambiati, non se le persone possono ancora usare il controllo. Nella stessa modalità, lo scanner confronta anche ogni elemento che può ricevere il focus con e senza focus, e segnala, sempre da rivedere, il focus che non si vede più con la regola della tastiera `keyboard-focus-visible`.

## Chi ne risente

- Le persone ipovedenti che usano un tema a contrasto elevato per leggere lo schermo.
- Le persone con sensibilità alla luce o emicrania che usano colori forzati scuri.
- Le persone con difficoltà di lettura che scelgono i propri colori per ridurre l'affaticamento.

## Come correggere

1. Dai a pulsanti e campi un bordo trasparente, come `border: 1px solid transparent`. I colori forzati lo rendono visibile.
2. Disegna le icone SVG con `currentColor`, così assumono il colore del testo scelto dalla persona.
3. Per le icone disegnate con una maschera CSS, imposta `background-color: CanvasText` o `ButtonText` all'interno di `@media (forced-colors: active)`, oppure usa `forced-color-adjust` con cautela.
4. Non affidarti a `box-shadow` per il focus o per il bordo di un controllo; usa `outline`, che i colori forzati mantengono.
5. Attiva tu stesso un tema a contrasto elevato e controlla che ogni controllo e ogni icona si vedano ancora.

## Esempi

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
