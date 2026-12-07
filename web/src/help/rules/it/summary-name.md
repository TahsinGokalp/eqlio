---
title: Dai un testo visibile al riepilogo di ogni sezione espandibile
criteria: 4.1.2
---

## Che cosa significa

Un elemento `<summary>`, l'intestazione cliccabile di una sezione `<details>`, non ha un testo che la tecnologia assistiva possa leggere. Può contenere solo un'icona, un'immagine senza alternativa testuale, o niente del tutto.

Il `<summary>` funziona come un pulsante che apre e chiude la sezione. Senza un nome, uno screen reader annuncia un controllo espandibile ma non può dire che cosa apre, quindi l'utente deve aprire ogni sezione per scoprire che cosa contiene.

## Chi ne è colpito

- Chi usa uno screen reader, che sente un controllo senza nome.
- Chi usa il controllo vocale, che non ha nulla da pronunciare per attivare il controllo.
- Chi vede, quando tutto ciò che vede è un'icona senza spiegazione.

## Come correggere

1. Metti dentro il `<summary>` un testo breve e visibile che dica che cosa contiene la sezione, come "Costi di spedizione".
2. Se il `<summary>` contiene un'immagine, dai all'immagine un'alternativa testuale, per esempio un `alt` su `<img>`.
3. Se un'icona accanto al testo è solo decorativa, nascondila con `aria-hidden="true"`.
4. Solo quando un testo visibile non è possibile, aggiungi `aria-label` al `<summary>`; un testo visibile è più chiaro per tutti.
5. Assicurati che ogni riepilogo della pagina sia diverso dagli altri, così si possono distinguere le sezioni.

La verifica può dire se il `<summary>` ha un nome. Se quel nome descriva il contenuto nascosto deve valutarlo una persona.

## Esempi

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>Gli ordini superiori a 50 euro vengono spediti gratuitamente.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Costi di spedizione</summary>
  <p>Gli ordini superiori a 50 euro vengono spediti gratuitamente.</p>
</details>
```
