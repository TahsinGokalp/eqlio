---
title: Dai a ogni tooltip un testo leggibile
criteria: 4.1.2
---

## Cosa significa

Un elemento con `role="tooltip"` non ha un nome accessibile. Un tooltip esiste solo per contenere un breve testo, quindi quando è vuoto, o il suo contenuto è nascosto alla tecnologia assistiva, l'informazione aggiuntiva che doveva fornire non arriva mai agli utenti di screen reader.

I tooltip vengono spesso riempiti da uno script appena prima di comparire, oppure contengono solo un'icona. Se la verifica viene eseguita mentre il tooltip è vuoto, o il testo si trova in un punto che la tecnologia assistiva non può raggiungere, viene segnalato questo problema.

La verifica può accorgersi che il tooltip non ha un nome. Non può dire se il controllo che apre il tooltip vi fa davvero riferimento, né se il testo è utile; controlla questi aspetti manualmente.

## Chi ne risente

- Gli utenti di screen reader, che perdono suggerimenti, scorciatoie da tastiera o istruzioni sui campi che gli utenti vedenti vedono al passaggio del mouse.
- Gli utenti della tastiera che si affidano alla tecnologia assistiva per leggere il tooltip quando un controllo riceve il focus.
- Le persone con disabilità cognitive, che traggono vantaggio dalla spiegazione aggiuntiva quando è sia visibile sia annunciata.

## Come correggere

1. Inserisci il testo del tooltip all'interno dell'elemento con `role="tooltip"`. Un semplice contenuto testuale è la fonte più affidabile di un nome.
2. Se il tooltip deve restare visivamente compatto, puoi usare invece `aria-label` o `aria-labelledby`, ma di solito un semplice contenuto testuale è preferibile.
3. Non mettere `aria-hidden="true"` sul tooltip né sul suo testo.
4. Collega il tooltip al controllo che descrive con `aria-describedby` su quel controllo, che punta all'`id` del tooltip. Altrimenti il testo ha un nome ma non viene mai annunciato al momento giusto.
5. Se lo script riempie il tooltip in un secondo momento, assicurati che non resti mai vuoto nella pagina; rimuovilo oppure mantieni il testo al suo posto.
6. Usa i tooltip solo per suggerimenti brevi e non essenziali. Le informazioni necessarie per completare un'attività vanno nella pagina stessa.

## Esempi

```html incorrect
<button aria-describedby="tip-save">Salva</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Salva</button>
<div role="tooltip" id="tip-save">Salva una bozza. Premi Ctrl+S per salvare in qualsiasi momento.</div>
```
