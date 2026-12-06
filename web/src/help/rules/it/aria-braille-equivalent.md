---
title: Affianca le etichette solo braille a un equivalente testuale normale
criteria: 4.1.2
---

## Cosa significa

Un elemento usa `aria-braillelabel` o `aria-brailleroledescription` senza l'attributo ordinario che dovrebbe accompagnare. Questi attributi braille permettono di fornire una versione più breve o con una formattazione particolare di un nome o di una descrizione del ruolo per i display braille. Sono pensati come un'aggiunta, mai come l'unica fonte di quell'informazione.

Le coppie sono:

- `aria-braillelabel` ha senso solo su un elemento che ha già un nome accessibile, dal suo contenuto, da un `<label>`, da `aria-label` o da `aria-labelledby`.
- `aria-brailleroledescription` ha senso solo insieme a un `aria-roledescription`.

Quando manca la versione normale, la sintesi vocale e la maggior parte degli altri strumenti non hanno nulla da annunciare, e lo stesso vale per i display braille che non supportano i nuovi attributi. Solo un piccolo gruppo di utenti riceverebbe il testo, e per tutti gli altri il controllo resta senza nome.

## Chi ne risente

- Gli utenti di screen reader che ascoltano la sintesi vocale, che non ricevono alcun nome né alcuna descrizione personalizzata del ruolo.
- Gli utenti braille il cui display o screen reader non supporta ancora gli attributi braille.
- Gli utenti del controllo vocale, che hanno bisogno di un nome da pronunciare.

## Come correggere

1. Per ogni `aria-braillelabel`, assicurati prima che l'elemento abbia un nome accessibile adeguato. Aggiungi un testo visibile, un `<label>`, `aria-label` o `aria-labelledby`.
2. Per ogni `aria-brailleroledescription`, aggiungi un `aria-roledescription` con la formulazione completa.
3. Chiediti se l'attributo braille serve davvero. Nella maggior parte dei casi il nome normale funziona bene anche in braille, e la versione specifica per il braille va riservata a vere abbreviazioni o simboli che gli utenti braille si aspettano.
4. Mantieni la versione braille coerente nel significato con quella normale; deve essere una forma più breve, non un'informazione diversa.
5. La verifica conferma che esiste un equivalente normale. Non può giudicare se il testo braille è un'abbreviazione sensata, quindi, se possibile, fallo controllare da qualcuno che legge il braille.

## Esempi

```html incorrect
<button type="button" aria-braillelabel="inv">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="dia">Risultati trimestrali</article>
```

```html correct
<button type="button" aria-label="Invia" aria-braillelabel="inv">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="diapositiva" aria-brailleroledescription="dia">Risultati trimestrali</article>
```
