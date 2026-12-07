---
title: Non ricaricare né reindirizzare mai la pagina a tempo
criteria: 2.2.4, 3.2.5
---

## Che cosa significa

La pagina ha un elemento `<meta http-equiv="refresh">` con un ritardo. Dopo quel numero di secondi il browser ricarica la pagina o porta l'utente a un altro indirizzo, senza che l'utente lo abbia chiesto.

Il livello A segnala già un timer del genere quando è più breve di 20 ore. Il livello AAA non ammette eccezioni: le interruzioni devono dipendere dall'utente (2.2.4 Interruzioni), e la pagina deve cambiare solo quando l'utente lo chiede (3.2.5 Cambiamenti su richiesta). Per questo qui viene segnalato qualsiasi aggiornamento con un ritardo, per quanto lungo. Un reindirizzamento con ritardo zero no, perché avviene prima che l'utente inizi a usare la pagina.

Questa è una regola di livello AAA. Le WCAG non raccomandano di richiedere il livello AAA come regola generale per interi siti, e i risultati di questa regola non cambiano il punteggio.

## Chi ne è colpito

- Chi usa uno screen reader, che viene riportato all'inizio della pagina e deve ricominciare ad ascoltare.
- Chi legge lentamente o ha bisogno di più tempo, come le persone con disabilità cognitive o dell'apprendimento.
- Le persone con disabilità motorie, che possono aver bisogno di più tempo per completare un modulo o raggiungere un link.
- Chiunque venga interrotto a metà di un'attività e, tornando, trovi la pagina cambiata.

## Come correggere

1. Rimuovi l'elemento `<meta http-equiv="refresh">`.
2. Se la pagina è stata spostata, usa un reindirizzamento lato server (una risposta HTTP 301 o 302) invece di uno a tempo.
3. Se il contenuto deve essere aggiornato, offri all'utente un controllo visibile per aggiornarlo, oppure aggiorna solo la parte cambiata quando l'utente attiva gli aggiornamenti automatici.

La verifica guarda solo l'elemento `<meta>`. I timer avviati dagli script non vengono trovati, quindi esaminali a mano.

## Esempi

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Menu del giorno</title>
</head>
```

```html correct
<head>
  <title>Menu del giorno</title>
</head>
<body>
  <button type="button" id="refresh-menu">Mostra il menu più recente</button>
</body>
```
