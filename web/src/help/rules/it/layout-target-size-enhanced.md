---
title: Fai in modo che i controlli misurino almeno 44 per 44 pixel CSS
criteria: 2.5.5
---

## Che cosa significa

Il livello AAA chiede obiettivi di clic e di tocco di almeno 44 per 44 pixel CSS. A differenza del criterio di livello AA (24 per 24 pixel), non prevede un'eccezione per la spaziatura: un controllo piccolo viene segnalato anche se ha spazio intorno.

La verifica misura ogni elemento cliccabile della pagina così come è stata caricata: link, pulsanti, campi dei moduli, elementi con un ruolo di controllo, un gestore del clic o un indice di tabulazione, ed elementi che impostano un cursore a puntatore. Non segnala i link all'interno di una frase, la cui dimensione è data dalla riga di testo. Lascia da esaminare un campo del modulo disegnato dal browser stesso, un campo con un'etichetta che si può cliccare al suo posto e un elemento riconosciuto come cliccabile solo dal cursore a puntatore. Se un altro controllo della pagina faccia la stessa cosa con una dimensione sufficiente, o se una dimensione sia essenziale, deve deciderlo una persona.

Questo è un criterio di livello AAA. Le WCAG non raccomandano di richiedere il livello AAA come regola generale per interi siti, e i risultati di questa regola non cambiano il punteggio.

## Chi ne è colpito

- Le persone con tremori, destrezza limitata o altre disabilità motorie.
- Chi usa uno schermo touch, un puntatore a testa o altri dispositivi di puntamento.
- Le persone ipovedenti che ingrandiscono la pagina e usano un puntatore con meno precisione.
- Chiunque usi un dispositivo in movimento.

## Come correggere

1. Dai al controllo una dimensione di almeno 44 per 44 pixel CSS, con `min-width`, `min-height` o un padding.
2. Se serve un'icona piccola, mantieni piccola l'icona ma allarga con il padding l'area cliccabile intorno a essa.
3. Se un controllo piccolo non può crescere, offri sulla stessa pagina un altro controllo che faccia la stessa cosa e sia abbastanza grande.

## Esempi

```html incorrect
<button type="button" aria-label="Chiudi" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Chiudi" style="min-width: 44px; min-height: 44px">×</button>
```
