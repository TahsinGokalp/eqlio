---
title: Permettre de zoomer sur la page
criteria: 1.4.4
---

## Ce que cela signifie

L'élément `<meta name="viewport">` de la page empêche de zoomer. Il définit soit `user-scalable=no` (ou `0`), soit une valeur de `maximum-scale` si basse que la page ne peut pas être agrandie au double de sa taille.

Sur les téléphones et les tablettes, le zoom par pincement est souvent le seul moyen de rendre lisible un petit texte. Lorsqu'une page le désactive, les personnes qui ont besoin d'un texte plus grand n'ont aucun moyen de l'obtenir. Certains navigateurs mobiles ignorent désormais ces réglages, mais de nombreuses applications et navigateurs intégrés les respectent encore ; la page ne doit donc pas compter là-dessus.

## Qui est concerné

- Les personnes malvoyantes qui agrandissent le texte pour le lire.
- Les personnes âgées, et toute personne qui lit sur un petit écran dans un mauvais éclairage.
- Les personnes ayant des troubles de la lecture ou un handicap cognitif, qui suivent plus facilement un texte plus grand.
- Les personnes qui zooment pour voir les petits détails d'images, de cartes ou de graphiques.

## Comment corriger

1. Supprimez `user-scalable=no` ou `user-scalable=0` de l'attribut `content`.
2. Supprimez `maximum-scale`, ou donnez-lui au moins la valeur `2` (une valeur de `5` ou plus est préférable, pour que l'on puisse zoomer bien au-delà du double).
3. Gardez `width=device-width, initial-scale=1`, ce dont la plupart des pages adaptatives ont besoin.
4. Vérifiez que la mise en page fonctionne encore avec le zoom : le texte doit se redistribuer, sans être coupé ni se chevaucher.
5. Si le zoom a été désactivé pour éviter qu'une mise en page saute, par exemple lorsqu'un champ de formulaire reçoit le focus, corrigez plutôt la cause, par exemple en donnant aux champs de formulaire une taille de police d'au moins 16px.

La vérification ne lit que les réglages du viewport. Elle ne peut pas dire si la page fonctionne encore bien avec un zoom de 200 % ; testez-le vous-même.

## Exemples

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
