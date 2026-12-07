---
title: Fai in modo che i link con lo stesso nome portino allo stesso posto
criteria: 2.4.9
---

## Che cosa significa

La pagina ha più link con lo stesso nome accessibile che portano a posti diversi, oppure link con lo stesso nome il cui scopo è diverso. Il livello AAA chiede che lo scopo di ogni link si possa capire dal solo testo del link, senza la frase, il paragrafo o l'elemento dell'elenco che lo circonda.

Molti utenti di screen reader si muovono in una pagina facendosi elencare tutti i suoi link. In quell'elenco "Leggi di più", "Dettagli" o "Clicca qui" compaiono più volte senza contesto, e non si capisce quale serve.

La verifica automatica confronta i link che hanno lo stesso nome e chiede a una persona di esaminare quelli che portano a indirizzi diversi. Se due indirizzi siano davvero la stessa risorsa, e se un nome descriva abbastanza bene il suo link, deve giudicarlo una persona.

Questo è un criterio di livello AAA. Le WCAG non raccomandano di richiedere il livello AAA come regola generale per interi siti, e i risultati di questa regola non cambiano il punteggio.

## Chi ne è colpito

- Chi usa uno screen reader e naviga con un elenco dei link o saltando da un link all'altro.
- Chi usa il controllo vocale e pronuncia il testo del link per seguirlo.
- Le persone con disabilità cognitive, che traggono vantaggio da un testo del link chiaro di per sé.

## Come correggere

1. Scrivi un testo del link che dica dove porta il link o che cosa fa, per esempio "Leggi di più sulla nostra politica di reso".
2. Se il testo visibile deve restare breve, aggiungi le parole mancanti al link stesso, per esempio con un testo nascosto visivamente all'interno del link.
3. Dai lo stesso nome ai link che portano allo stesso posto, e nomi diversi ai link che portano a posti diversi.
4. Evita nomi generici come "Clicca qui", "Altro" e "Dettagli" da soli.

## Esempi

```html incorrect
<h2>Resi</h2>
<p>Puoi restituire gli articoli entro 30 giorni. <a href="/returns">Leggi di più</a></p>
<h2>Consegna</h2>
<p>Consegniamo in due giorni lavorativi. <a href="/delivery">Leggi di più</a></p>
```

```html correct
<h2>Resi</h2>
<p>Puoi restituire gli articoli entro 30 giorni. <a href="/returns">Leggi di più sui resi</a></p>
<h2>Consegna</h2>
<p>Consegniamo in due giorni lavorativi. <a href="/delivery">Leggi di più sulla consegna</a></p>
```
