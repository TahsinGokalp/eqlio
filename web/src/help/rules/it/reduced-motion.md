---
title: Ferma le animazioni quando viene chiesta la riduzione del movimento
criteria: 2.2.2, 2.3.3
---

## Che cosa significa

Molte persone attivano un'impostazione di riduzione del movimento nel sistema operativo o nel browser, perché il contenuto in movimento le distrae o le fa sentire male. Le pagine possono leggere questa impostazione con la media feature `prefers-reduced-motion`. Un contenuto che si muove da solo per più di cinque secondi deve poter essere messo in pausa, fermato o nascosto, e il movimento avviato da un'interazione dovrebbe poter essere disattivato.

Questa verifica viene eseguita solo quando il progetto attiva la modalità di riduzione del movimento. Durante la scansione un browser vero carica la pagina, poi attiva `prefers-reduced-motion: reduce` senza ricaricarla. Segnala le animazioni CSS e le Web Animations che continuano all'infinito o per più di altri cinque secondi. Osserva inoltre la pagina per circa 1,5 secondi e segnala gli elementi che si muovono ancora dentro un contenitore che resta fermo, o che compaiono e scompaiono in dissolvenza, come un testo scorrevole o un carosello mosso da uno script.

Ogni risultato viene lasciato da esaminare, mai segnalato come errore. Anche un pulsante di pausa o di arresto soddisfa il criterio di successo 2.2.2 quando la pagina ignora l'impostazione, e il 2.3.3 è un criterio di livello AAA. Poiché l'impostazione viene attivata dopo il caricamento della pagina, uno script che la legge solo al caricamento viene considerato come se la ignorasse. I video sono verificati dalle verifiche sui contenuti multimediali, non da questa regola.

## Chi ne è colpito

- Le persone con disturbi vestibolari, che possono avere vertigini o nausea quando il contenuto si muove, si ingrandisce o scorre.
- Chi ha difficoltà di attenzione o di lettura, che non riesce a concentrarsi sul testo mentre accanto qualcosa si muove.
- Chi soffre di emicrania, per cui il movimento può scatenare un attacco.

## Come correggere

1. Metti le animazioni non essenziali dentro `@media (prefers-reduced-motion: no-preference)`, oppure disattivale dentro `@media (prefers-reduced-motion: reduce)`.
2. Negli script, controlla `matchMedia('(prefers-reduced-motion: reduce)')` prima di avviare il movimento, e ascolta il suo evento `change`, così il movimento si ferma anche quando l'impostazione cambia in seguito.
3. Dai a caroselli, testi scorrevoli e altri contenuti che si muovono per più di cinque secondi un pulsante visibile per metterli in pausa o fermarli.
4. Attiva tu stesso l'impostazione di riduzione del movimento e verifica che nulla nella pagina continui a muoversi.

## Esempi

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
