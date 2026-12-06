---
title: Non ricaricare né reindirizzare la pagina a tempo
criteria: 2.2.1
---

## Che cosa significa

La pagina ha un elemento `<meta http-equiv="refresh">` con un ritardo. Dopo quel numero di secondi il browser ricarica la pagina o porta l'utente a un altro indirizzo, e l'utente non ha modo di fermarlo, rallentarlo o chiedere più tempo.

Un cambiamento a tempo come questo può portare via la pagina mentre qualcuno sta ancora leggendo o compilando un modulo. Il punto in cui si trovava va perso, e ciò che aveva scritto può sparire. Un reindirizzamento con ritardo zero non viene segnalato, perché avviene prima che l'utente inizi a usare la pagina. Anche i ritardi di 20 ore o più vengono ignorati, perché il limite di tempo è abbastanza lungo da non intralciare nessuno.

## Chi ne è colpito

- Chi usa uno screen reader, che viene riportato all'inizio della pagina e deve ricominciare ad ascoltare.
- Chi legge lentamente o ha bisogno di più tempo, come le persone con disabilità cognitive o dell'apprendimento.
- Le persone con disabilità motorie, che possono aver bisogno di più tempo per completare un modulo o raggiungere un link.
- Chiunque venga interrotto a metà di un'attività e, tornando, trovi la pagina cambiata.

## Come correggere

1. Rimuovi l'elemento `<meta http-equiv="refresh">`.
2. Se la pagina è stata spostata, usa un reindirizzamento lato server (una risposta HTTP 301 o 302) invece di uno a tempo.
3. Se il contenuto deve essere aggiornato, aggiorna con uno script solo la parte cambiata e annuncia il cambiamento in modo non invasivo, invece di ricaricare l'intera pagina.
4. Se un ricaricamento è davvero necessario, offri all'utente un controllo visibile per ricaricare, oppure permettigli di disattivare l'aggiornamento automatico, prolungarlo o impostare un intervallo più lungo prima che inizi.
5. Se mostri un avviso "Verrai reindirizzato", offri anche un link che l'utente possa seguire quando è pronto.

La verifica guarda solo l'elemento `<meta>`. I timer avviati dagli script non vengono trovati, quindi esaminali a mano.

## Esempi

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Risultati in diretta</title>
</head>
```

```html correct
<head>
  <title>Risultati in diretta</title>
</head>
<body>
  <button type="button" id="refresh-scores">Aggiorna i risultati</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Questa pagina è stata spostata. <a href="/new-location">Vai alla nuova pagina</a>.</p>
```
