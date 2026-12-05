---
title: Rendre les composants assez grands, ou laisser de l'espace autour
criteria: 2.5.8
---

## Ce que cela signifie

Les composants d'interface petits et rapprochés sont faciles à manquer et faciles à activer par erreur. Un composant doit mesurer au moins 24 pixels CSS sur 24, ou avoir assez d'espace autour de lui : un cercle de 24 pixels CSS centré sur lui ne doit toucher ni un autre composant, ni le cercle d'un autre petit composant.

La règle `target-size` du moteur de règles mesure les composants focalisables comme les liens et les boutons. Cette vérification mesure les éléments cliquables que cette règle ne juge pas, comme les éléments dotés d'un gestionnaire de clic ou d'un curseur en forme de main qui ne sont pas focalisables, et laisse au moteur tous les éléments qu'il a jugés, pour qu'aucun composant ne soit compté deux fois. Elle ne signale pas les liens dans une phrase, dont la taille dépend de la ligne de texte, ni les composants qui ont assez d'espace autour d'eux.

Elle signale un échec pour un petit composant qui a un rôle, un gestionnaire de clic ou un tabindex. Elle laisse à examiner un champ de formulaire dessiné par le navigateur lui-même (l'exception de l'agent utilisateur prévue par le critère de succès), un champ doté d'une étiquette sur laquelle on peut cliquer à la place, et un élément reconnu comme cliquable uniquement par son curseur en forme de main. Les autres exceptions, un autre composant de la même page qui fait la même chose et qui est assez grand, et une taille essentielle, doivent être jugées par une personne.

## Qui est concerné

- Les personnes ayant des tremblements ou une dextérité limitée.
- Les personnes qui utilisent un écran tactile, un pointeur frontal ou d'autres dispositifs de pointage.
- Toute personne qui utilise un appareil en se déplaçant.

## Comment corriger

1. Donnez aux boutons icônes et aux autres petits composants au moins 24 pixels CSS sur 24, par exemple avec `min-width`, `min-height` ou une marge intérieure.
2. Laissez de l'espace entre les petits composants, pour que leurs cercles de 24 pixels ne se touchent pas.
3. Utilisez de vrais éléments `button` et `a` plutôt que des éléments `div` ou `span` cliquables ; ils fonctionnent aussi au clavier.
4. Intégrez l'étiquette d'une case à cocher ou d'un bouton radio à la zone cliquable avec un élément `label`.

## Exemples

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">G</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">G</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
