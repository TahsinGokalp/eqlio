---
title: Rendi i controlli abbastanza grandi, o lascia spazio intorno a essi
criteria: 2.5.8
---

## Che cosa significa

I controlli piccoli e vicini tra loro sono facili da mancare e facili da colpire per errore. Un controllo deve misurare almeno 24 per 24 pixel CSS, oppure avere abbastanza spazio intorno: un cerchio di 24 pixel CSS centrato su di esso non deve toccare un altro controllo, né il cerchio di un altro controllo piccolo.

La regola `target-size` del motore di regole misura i controlli che possono ricevere il focus, come link e pulsanti. Questa verifica misura gli elementi cliccabili che quella regola non giudica, come gli elementi con un gestore del clic o un cursore a puntatore che non possono ricevere il focus, e lascia al motore ogni elemento che ha già giudicato, così nessun controllo viene contato due volte. Non segnala i link all'interno di una frase, la cui dimensione è data dalla riga di testo, né i controlli con abbastanza spazio intorno.

Segnala un errore per un controllo piccolo che ha un ruolo, un gestore del clic o un indice di tabulazione. Lascia da esaminare un campo del modulo disegnato dal browser stesso (l'eccezione del criterio di successo per il programma utente), un campo con un'etichetta che si può cliccare al suo posto e un elemento riconosciuto come cliccabile solo dal cursore a puntatore. Le altre eccezioni, cioè un altro controllo sulla stessa pagina che fa la stessa cosa ed è abbastanza grande, e una dimensione essenziale, deve valutarle una persona.

## Chi ne è colpito

- Le persone con tremori o destrezza limitata.
- Chi usa uno schermo touch, un puntatore a testa o altri dispositivi di puntamento.
- Chiunque usi un dispositivo in movimento.

## Come correggere

1. Rendi i pulsanti a icona e gli altri controlli piccoli di almeno 24 per 24 pixel CSS, per esempio con `min-width`, `min-height` o un padding.
2. Lascia spazio tra i controlli piccoli, così i loro cerchi di 24 pixel non si toccano.
3. Usa veri elementi `button` e `a` invece di elementi `div` o `span` cliccabili; funzionano anche con la tastiera.
4. Rendi l'etichetta di una casella di controllo o di un pulsante di opzione parte dell'area cliccabile con un elemento `label`.

## Esempi

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
