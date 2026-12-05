---
title: N'utiliser que les attributs ARIA adaptés au rôle de l'élément
criteria: 4.1.2
---

## Ce que cela signifie

Un élément porte un attribut `aria-*` que son rôle ne prend pas en charge. Chaque rôle, qu'il vienne de l'élément HTML lui-même ou d'un attribut `role`, possède un ensemble d'états et de propriétés qui ont un sens pour lui. Un bouton peut être enfoncé, une case à cocher peut être cochée, un onglet peut être sélectionné, mais un bouton ne peut pas être « coché » et un titre ne peut pas être « déplié ».

Quand un attribut n'appartient pas au rôle, les navigateurs et les technologies d'assistance l'ignorent généralement. L'auteur voulait transmettre quelque chose, comme un état activé/désactivé, mais l'utilisateur ne l'entend jamais. Dans certaines combinaisons, c'est pire : un lecteur d'écran peut annoncer un mélange confus d'états qui ne correspond pas à ce qui est affiché.

La vérification compare chaque attribut à la liste autorisée pour le rôle. Elle ne peut pas deviner votre intention : c'est à vous de décider si c'est l'attribut ou le rôle qui est erroné.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui manquent des informations d'état ou entendent des états qui n'ont pas de sens pour le composant d'interface.
- Les utilisateurs d'afficheur braille, qui reçoivent les mêmes informations manquantes ou contradictoires.
- Les utilisateurs de commande vocale et de contacteur, dont les outils s'appuient sur les rôles et les états pour décrire et faire fonctionner les composants d'interface.

## Comment corriger

1. Déterminez le rôle de l'élément. Sans attribut `role`, c'est le rôle natif de l'élément, par exemple `button` pour `<button>`.
2. Décidez de ce que vous cherchez à exprimer. Si un bouton bascule doit indiquer « activé » ou « désactivé », l'attribut pris en charge est `aria-pressed`, et non `aria-checked`.
3. Remplacez l'attribut par celui que le rôle prend en charge, ou supprimez-le s'il n'y a rien à transmettre.
4. Si le composant se comporte vraiment comme un autre type de composant d'interface, changez le rôle (ou mieux, l'élément) en conséquence, par exemple une vraie case à cocher plutôt qu'un bouton avec un état coché.
5. Les attributs globaux comme `aria-label`, `aria-describedby` et `aria-hidden` sont autorisés sur la plupart des rôles ; cette règle concerne généralement les attributs d'état.
6. Testez le résultat avec un lecteur d'écran pour vérifier que l'état est annoncé et qu'il se met à jour lorsqu'il change.

## Exemples

```html incorrect
<button type="button" aria-checked="true">Gras</button>
<h2 aria-expanded="false">Informations de livraison</h2>
```

```html correct
<button type="button" aria-pressed="true">Gras</button>
<h2><button type="button" aria-expanded="false">Informations de livraison</button></h2>
```
