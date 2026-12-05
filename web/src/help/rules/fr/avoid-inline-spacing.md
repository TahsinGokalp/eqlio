---
title: Permettre aux utilisateurs de modifier l'espacement du texte défini dans les styles en ligne
criteria: 1.4.12
---

## Ce que cela signifie

Un élément définit `line-height`, `letter-spacing` ou `word-spacing` dans son attribut `style` et le marque `!important`. Les styles en ligne marqués importants l'emportent sur presque toutes les feuilles de style utilisateur, extensions de navigateur ou outils de lecture : les personnes qui ont besoin d'un espacement plus large pour lire confortablement ne peuvent donc pas le modifier sur ce texte.

Les WCAG attendent que l'on puisse augmenter l'interlignage à 1,5 fois la taille de police, l'espacement entre paragraphes à 2 fois, l'espacement des lettres à 0,12 fois et l'espacement des mots à 0,16 fois sans perte de contenu ni de fonctionnalité. Ce n'est possible que si la page ne fige pas ces valeurs.

La vérification automatique n'examine que les attributs `style` en ligne. Elle ne voit pas les règles `!important` de vos feuilles de style et ne teste pas si le texte se chevauche ou est coupé lorsque l'espacement augmente. Essayez un bookmarklet d'espacement du texte ou une feuille de style utilisateur pour vérifier toute la page.

## Qui est concerné

- Les personnes dyslexiques, qui lisent souvent plus facilement avec davantage d'espace entre les lettres, les mots et les lignes.
- Les personnes malvoyantes, qui peuvent combiner un espacement plus large et le zoom.
- Les personnes ayant un handicap cognitif, à qui un texte moins dense profite.

## Comment corriger

1. Retirez `!important` des déclarations en ligne `line-height`, `letter-spacing` et `word-spacing`.
2. Mieux encore, déplacez l'espacement dans votre feuille de style, où il est plus facile à gérer et à remplacer.
3. Évitez les hauteurs fixes sur les conteneurs de texte, pour que les lignes puissent passer à la ligne et que la boîte puisse s'agrandir quand l'espacement augmente.
4. Évitez `overflow: hidden` sur les blocs de texte, sauf si vous êtes sûr que le contenu tient encore avec un espacement plus large.
5. Testez avec les valeurs d'espacement ci-dessus appliquées et vérifiez qu'aucun texte n'est coupé, chevauché ou masqué.

## Exemples

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  La livraison prend de trois à cinq jours ouvrés.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  La livraison prend de trois à cinq jours ouvrés.
</p>
```
