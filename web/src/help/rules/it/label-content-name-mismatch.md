---
title: Includi l'etichetta visibile nel nome accessibile del controllo
criteria: 2.5.3
---

## Che cosa significa

Un link, un pulsante o un altro controllo mostra un testo sullo schermo, ma il suo nome accessibile non contiene quel testo. Di solito succede quando un `aria-label` o un `aria-labelledby` sostituisce le parole visibili con qualcosa di diverso. Per esempio, un pulsante mostra "Invia" sullo schermo ma ha `aria-label="Conferma modulo"`.

Chi usa il riconoscimento vocale attiva i controlli dicendo ciò che vede: "clic su Invia". Se "Invia" non fa parte del nome, il comando non funziona oppure il software deve ripiegare su metodi più lenti, come le sovrapposizioni numerate. Anche chi usa uno screen reader e vede lo schermo si confonde quando sente qualcosa di diverso da ciò che è mostrato.

La verifica confronta il testo visibile con il nome accessibile e segnala i casi in cui il testo visibile manca dal nome. Non sempre riesce a gestire icone, abbreviazioni o simboli che si pronunciano in modo diverso, quindi i casi limite richiedono il giudizio di una persona.

## Chi ne è colpito

- Chi controlla il computer con la voce, spesso a causa di disabilità motorie o di lesioni da sforzo ripetuto.
- Chi usa uno screen reader e ha un residuo visivo, che sente un'etichetta e ne vede un'altra.
- Le persone con disabilità cognitive, per cui etichette discordanti aggiungono confusione.

## Come correggere

1. Fai iniziare il nome accessibile con il testo visibile, parola per parola. "Invia" può diventare "Invia messaggio", ma non "Conferma".
2. Se serve un contesto in più, aggiungilo dopo le parole visibili, oppure mettilo in un testo nascosto visivamente accanto a esse invece di sostituire l'intero nome.
3. Rimuovi `aria-label` quando il testo visibile da solo è già un buon nome; l'elemento prende allora il nome dal suo contenuto.
4. Mantieni lo stesso ordine delle parole e la stessa grafia. Punteggiatura e maiuscole contano poco, ma cambiare le parole conta.
5. Tratta a parte il testo che è solo un'icona o un simbolo; la regola si applica soprattutto a parole vere mostrate sullo schermo.

## Esempi

```html incorrect
<button aria-label="Conferma modulo">Invia</button>
<a href="/news" aria-label="Ultimi aggiornamenti">Leggi altre notizie</a>
```

```html correct
<button>Invia</button>
<a href="/news" aria-label="Leggi altre notizie sui nuovi prodotti">Leggi altre notizie</a>
```
