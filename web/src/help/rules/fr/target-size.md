---
title: Rendre les cibles de clic et de toucher assez grandes ou bien espacées
criteria: 2.5.8
---

## Ce que cela signifie

Un lien, un bouton ou un autre composant d'interface mesure moins de 24 pixels CSS sur 24, et il est si proche d'un autre composant qu'il n'y a pas assez de place autour de lui. De petites cibles serrées les unes contre les autres sont faciles à manquer, et un geste imprécis du doigt ou du pointeur active la mauvaise.

Une petite cible est acceptable si elle dispose d'assez d'espace : imaginez un cercle de 24 pixels de diamètre centré sur elle ; ce cercle ne doit toucher ni une autre cible, ni le cercle d'une autre petite cible. Il existe aussi des exceptions, par exemple les liens dans une phrase de texte, les composants dont la taille est fixée par le navigateur et non par la page, et les cas où un autre composant de la page fait la même chose avec une taille suffisante.

## Qui est concerné

- Les personnes ayant des tremblements, une dextérité limitée ou un autre handicap moteur.
- Les personnes qui utilisent un écran tactile, surtout avec de gros doigts ou en se déplaçant.
- Les personnes malvoyantes qui zooment et utilisent un pointeur avec moins de précision.
- Les personnes âgées, et toute personne qui utilise un appareil au pointeur moins précis.

## Comment corriger

1. Donnez au composant une taille d'au moins 24 pixels CSS sur 24, avec `min-width`, `min-height` ou une marge intérieure ; pour les actions principales, visez plus grand.
2. Si une petite icône est nécessaire, gardez l'icône petite mais agrandissez la zone cliquable qui l'entoure avec une marge intérieure.
3. Sinon, laissez assez d'espace entre les cibles voisines pour que leurs cercles de 24 pixels ne se chevauchent pas.
4. Vérifiez si une exception s'applique, comme un lien dans le texte courant ; dans ce cas, la cible peut rester telle quelle.

La vérification mesure la taille et l'espacement des cibles telles qu'elles sont dessinées. Elle ne peut pas toujours juger les exceptions, et les cibles qui chevauchent d'autres contenus peuvent demander un examen manuel.

## Exemples

```html incorrect
<button type="button" aria-label="Précédent" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Suivant" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Précédent" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Suivant" style="min-width: 24px; min-height: 24px">›</button>
```
