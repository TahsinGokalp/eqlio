---
title: Fai in modo che lang e xml:lang indichino la stessa lingua
criteria: 3.1.1
---

## Che cosa significa

L'elemento `<html>` ha sia un attributo `lang` sia un attributo `xml:lang`, e i due indicano lingue di base diverse, per esempio `lang="en"` e `xml:lang="fr"`. L'attributo `xml:lang` è un residuo di XHTML. Alcuni strumenti leggono un attributo e altri leggono l'altro, quindi una discrepanza fa sì che software diversi possano trattare la pagina come scritta in lingue diverse.

Per uno screen reader, questo può significare che la pagina viene letta con la voce e la pronuncia sbagliate. Per uno strumento di traduzione o un motore di ricerca, può significare che viene presunta la lingua di partenza sbagliata. Il problema è la contraddizione stessa: non c'è un modo affidabile per sapere quale valore prevarrà.

La verifica confronta solo i sottotag della lingua principale. `lang="en-US"` con `xml:lang="en-GB"` non viene segnalato, perché entrambi indicano l'inglese. Una persona deve comunque confermare che la lingua concordata sia quella in cui la pagina è scritta.

## Chi ne è colpito

- Chi usa uno screen reader, che può sentire il testo con le regole di una lingua sbagliata.
- Chi usa la sintesi vocale o strumenti di lettura ad alta voce.
- Chi usa un display braille, perché l'output braille dipende dalla lingua.
- Chi si affida alla traduzione automatica.

## Come correggere

1. Stabilisci in quale lingua è davvero scritta la pagina.
2. Imposta entrambi gli attributi su quella lingua, oppure rimuovi semplicemente `xml:lang`. Le pagine servite come normale HTML non ne hanno bisogno.
3. Se la pagina è servita come XHTML (`application/xhtml+xml`), mantieni entrambi gli attributi e assegna loro lo stesso valore.
4. Individua da dove provengono i due valori. Spesso uno è scritto a mano in un modello, mentre l'altro segue l'impostazione della lingua del sito; fai in modo che entrambi seguano la stessa impostazione.
5. Controlla gli altri elementi della pagina che hanno entrambi gli attributi, perché la stessa discrepanza può comparire anche lì.

## Esempi

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
