---
title: Permetti agli utenti di modificare la spaziatura del testo impostata negli stili in linea
criteria: 1.4.12
---

## Cosa significa

Un elemento imposta `line-height`, `letter-spacing` o `word-spacing` nel suo attributo `style` e lo contrassegna con `!important`. Gli stili in linea contrassegnati come importanti prevalgono su quasi tutti i fogli di stile dell'utente, le estensioni del browser e gli strumenti di lettura, quindi le persone che hanno bisogno di una spaziatura più ampia per leggere comodamente non possono modificarla su questo testo.

Le WCAG prevedono che si possa aumentare l'altezza della riga a 1,5 volte la dimensione del carattere, la spaziatura tra i paragrafi a 2 volte, la spaziatura tra le lettere a 0,12 volte e quella tra le parole a 0,16 volte senza perdita di contenuto o di funzionalità. Questo è possibile solo se la pagina non blocca questi valori.

La verifica automatica esamina solo gli attributi `style` in linea. Non vede le regole `!important` nei fogli di stile e non verifica se il testo si sovrappone o viene tagliato quando la spaziatura aumenta. Usa un bookmarklet per la spaziatura del testo o un foglio di stile utente per controllare l'intera pagina.

## Chi ne risente

- Le persone con dislessia, che spesso leggono più facilmente con più spazio tra lettere, parole e righe.
- Le persone ipovedenti, che possono combinare una spaziatura maggiore con lo zoom.
- Le persone con disabilità cognitive, che traggono vantaggio da un testo meno affollato.

## Come correggere

1. Rimuovi `!important` dalle dichiarazioni in linea di `line-height`, `letter-spacing` e `word-spacing`.
2. Meglio ancora, sposta la spaziatura nel foglio di stile, dove è più facile da gestire e da sovrascrivere.
3. Evita altezze fisse sui contenitori di testo, così le righe possono andare a capo e il riquadro può crescere quando la spaziatura aumenta.
4. Evita `overflow: hidden` sui riquadri di testo, a meno che tu non sia sicuro che il contenuto ci stia anche con una spaziatura maggiore.
5. Prova la pagina con i valori di spaziatura indicati sopra e controlla che nessun testo venga tagliato, sovrapposto o nascosto.

## Esempi

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  La consegna richiede da tre a cinque giorni lavorativi.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  La consegna richiede da tre a cinque giorni lavorativi.
</p>
```
