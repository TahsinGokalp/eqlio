---
title: Donner aux composants au moins 44 pixels CSS sur 44
criteria: 2.5.5
---

## Ce que cela signifie

Le niveau AAA demande des cibles de clic et de toucher d'au moins 44 pixels CSS sur 44. Contrairement au critère de niveau AA (24 pixels sur 24), il ne prévoit aucune exception d'espacement : un petit composant est signalé même s'il a de l'espace autour de lui.

La vérification mesure chaque élément cliquable de la page telle qu'elle a été chargée : les liens, les boutons, les champs de formulaire, les éléments dotés d'un rôle de composant, d'un gestionnaire de clic ou d'un tabindex, et les éléments qui définissent un curseur en forme de main. Elle ne signale pas les liens dans une phrase, dont la taille dépend de la ligne de texte. Elle laisse à examiner un champ de formulaire dessiné par le navigateur lui-même, un champ doté d'une étiquette sur laquelle on peut cliquer à la place, et un élément reconnu comme cliquable uniquement par son curseur en forme de main. Savoir si un autre composant de la page fait la même chose avec une taille suffisante, ou si une taille est essentielle, doit être décidé par une personne.

Il s'agit d'un critère de niveau AAA. Les WCAG ne recommandent pas d'exiger le niveau AAA comme politique générale pour des sites entiers, et les résultats de cette règle ne modifient pas le score.

## Qui est concerné

- Les personnes ayant des tremblements, une dextérité limitée ou un autre handicap moteur.
- Les personnes qui utilisent un écran tactile, un pointeur frontal ou d'autres dispositifs de pointage.
- Les personnes malvoyantes qui zooment et utilisent un pointeur avec moins de précision.
- Toute personne qui utilise un appareil en se déplaçant.

## Comment corriger

1. Donnez au composant au moins 44 pixels CSS sur 44, avec `min-width`, `min-height` ou une marge intérieure.
2. Si une petite icône est nécessaire, gardez l'icône petite mais agrandissez la zone cliquable autour d'elle avec une marge intérieure.
3. Si un petit composant ne peut pas grandir, proposez sur la même page un autre composant qui fait la même chose et qui est assez grand.

## Exemples

```html incorrect
<button type="button" aria-label="Fermer" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Fermer" style="min-width: 44px; min-height: 44px">×</button>
```
