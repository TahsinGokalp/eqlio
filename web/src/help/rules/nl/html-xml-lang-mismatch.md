---
title: Laat lang en xml:lang dezelfde taal noemen
criteria: 3.1.1
---

## Wat het betekent

Het `<html>`-element heeft zowel een `lang`- als een `xml:lang`-attribuut, en die noemen verschillende basistalen, bijvoorbeeld `lang="en"` en `xml:lang="fr"`. Het `xml:lang`-attribuut is een overblijfsel uit XHTML. Sommige tools lezen het ene attribuut en andere het andere, dus bij een verschil kan verschillende software de pagina als een andere taal behandelen.

Voor een schermlezer kan dat betekenen dat de pagina met de verkeerde stem en uitspraak wordt voorgelezen. Voor een vertaaltool of een zoekmachine kan het betekenen dat de verkeerde brontaal wordt aangenomen. De tegenstrijdigheid zelf is het probleem: er is geen betrouwbare manier om te weten welke waarde wint.

De controle vergelijkt alleen de primaire taalcodes. `lang="en-US"` met `xml:lang="en-GB"` wordt niet gemeld, want beide zijn Engels. Iemand moet nog wel nagaan of de afgesproken taal ook de taal is waarin de pagina is geschreven.

## Wie het treft

- Gebruikers van een schermlezer, die de tekst met de regels van de verkeerde taal kunnen horen.
- Mensen die tekst-naar-spraak of voorleestools gebruiken.
- Gebruikers van een brailleleesregel, omdat de braille-uitvoer van de taal afhangt.
- Mensen die op automatische vertaling vertrouwen.

## Hoe je het oplost

1. Bepaal in welke taal de pagina echt is geschreven.
2. Zet beide attributen op die taal, of verwijder `xml:lang` gewoon. Pagina's die als gewone HTML worden aangeboden, hebben het niet nodig.
3. Wordt de pagina als XHTML aangeboden (`application/xhtml+xml`), houd dan beide attributen en geef ze dezelfde waarde.
4. Zoek uit waar de twee waarden vandaan komen. Vaak staat de ene vast in een template terwijl de andere de taalinstelling van de site volgt; laat beide dezelfde instelling volgen.
5. Controleer andere elementen op de pagina die beide attributen hebben, want daar kan hetzelfde verschil voorkomen.

## Voorbeelden

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
