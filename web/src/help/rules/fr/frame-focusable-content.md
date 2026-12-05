---
title: Permettre aux utilisateurs du clavier d'atteindre le contenu des cadres
criteria: 2.1.1
---

## Ce que cela signifie

Un `<iframe>` ou un `<frame>` porte `tabindex="-1"`, mais le document qu'il contient comporte des liens, des boutons, des champs de formulaire ou d'autres éléments pouvant recevoir le focus. Un `tabindex` négatif sur un cadre retire ce cadre de l'ordre de tabulation et, dans plusieurs navigateurs, la touche Tab n'entre alors jamais dans le document intégré. Tout ce qui y est interactif ne peut plus être utilisé qu'à la souris ou au toucher.

Les auteurs ajoutent souvent `tabindex="-1"` pour empêcher un contenu intégré de « voler » le focus, ou parce qu'ils supposent que le cadre est décoratif. Si le cadre contient quoi que ce soit qu'une personne pourrait actionner, comme un lecteur vidéo, une carte, un formulaire de paiement ou une fenêtre de discussion, cette supposition exclut les utilisateurs du clavier.

La vérification ne peut examiner que les cadres dont elle est autorisée à lire le contenu. Un cadre chargé depuis une autre origine peut être ignoré : une personne doit donc encore parcourir avec la touche Tab les contenus intégrés provenant de tiers.

## Qui est concerné

- Les personnes qui utilisent uniquement le clavier, dont beaucoup de personnes ayant un handicap moteur ou des tremblements.
- Les utilisateurs de lecteur d'écran, qui se déplacent dans la page au clavier et peuvent ne jamais entendre les composants d'interface du cadre.
- Les personnes qui utilisent des contacteurs ou d'autres dispositifs de saisie qui se comportent comme un clavier.
- Les utilisateurs avancés qui préfèrent simplement le clavier et perdent l'accès à une partie de la page.

## Comment corriger

1. Retirez `tabindex="-1"` du cadre si son contenu comporte quoi que ce soit de focalisable. Les cadres font partie de l'ordre de tabulation d'eux-mêmes ; ils ont rarement besoin d'un `tabindex`.
2. Si le cadre doit vraiment être masqué pour tout le monde, masquez-le entièrement avec l'attribut `hidden` ou `display: none` plutôt que de seulement le retirer de l'ordre de tabulation.
3. Si le contenu intégré est purement décoratif et ne comporte aucun composant d'interface, assurez-vous que le document du cadre ne contient pas non plus d'éléments focalisables, pour que le cadre n'ait pas besoin d'être ignoré.
4. Après la modification, parcourez la page avec la touche Tab et vérifiez que le focus entre dans le cadre, passe par ses composants d'interface dans un ordre logique, puis en ressort.
5. Pour les contenus intégrés de tiers, consultez les réglages du fournisseur ; certains proposent une option qui garde leurs composants d'interface accessibles au clavier.

## Exemples

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Réserver une table"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Réserver une table"></iframe>
```
