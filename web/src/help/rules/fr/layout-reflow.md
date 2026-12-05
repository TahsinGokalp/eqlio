---
title: Permettre au contenu de tenir sur un écran étroit sans défilement horizontal
criteria: 1.4.10
---

## Ce que cela signifie

Les personnes qui zooment à 400 % dans un navigateur de bureau voient la page dans une fenêtre d'affichage large de seulement 320 pixels CSS, la largeur d'un petit téléphone. Le contenu doit alors se redistribuer sur une seule colonne qui ne défile que verticalement. Si elles doivent faire défiler horizontalement pour lire chaque ligne, ou si une partie du contenu est coupée au bord, la page devient difficile, voire impossible à utiliser.

Pendant l'analyse, un vrai navigateur réduit la page à 320 pixels CSS. La vérification signale un échec pour chaque élément qui dépasse le bord de l'écran, en signalant le plus extérieur. Les tableaux de données, le code, les cartes, les vidéos, les cadres et les autres contenus qui ont besoin de deux dimensions peuvent défiler horizontalement, comme le permet le critère de succès, et ne sont pas signalés. Elle signale aussi le texte qu'une boîte au débordement masqué se met à couper à cette largeur.

Certains résultats sont laissés à examiner : une image ou un dessin plus large que l'écran, une partie de la page qui défile horizontalement dans sa propre boîte, une boîte qui coupe un contenu horizontal comme un carrousel, un texte raccourci par des points de suspension, et un texte qui se met à chevaucher un autre texte. Ils peuvent être voulus ou avoir besoin de deux dimensions ; une personne décide. La vérification examine la page telle qu'elle se charge ; les menus, les boîtes de dialogue et les autres états doivent être vérifiés manuellement.

## Qui est concerné

- Les personnes malvoyantes qui zooment sur la page pour la lire.
- Les personnes qui utilisent un téléphone ou une fenêtre de navigateur étroite.
- Les personnes ayant des difficultés de lecture ou d'attention, qui perdent le fil lorsqu'elles font défiler la page d'un côté à l'autre à chaque ligne.

## Comment corriger

1. Utilisez des mises en page souples (flexbox, grid) et des largeurs relatives plutôt que des largeurs fixes en pixels.
2. Laissez les images et les médias se réduire avec `max-width: 100%` et `height: auto`.
3. Utilisez des requêtes média pour empiler les colonnes, les barres d'outils et la navigation aux petites largeurs.
4. Permettez aux mots longs et aux adresses de se couper avec `overflow-wrap: anywhere`.
5. Placez les grands tableaux de données et le code dans un conteneur qui défile horizontalement de lui-même, pour que le reste de la page ne défile pas.
6. Zoomez la page à 400 % dans un navigateur de bureau large de 1280 pixels et vérifiez que rien ne demande de défilement horizontal.

## Exemples

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
