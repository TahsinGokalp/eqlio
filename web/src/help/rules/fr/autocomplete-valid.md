---
title: Utiliser des valeurs autocomplete valides sur les champs de données personnelles
criteria: 1.3.5
---

## Ce que cela signifie

Un champ de formulaire a un attribut `autocomplete` dont le navigateur ne reconnaît pas la valeur, ou dont la valeur ne convient pas au type de champ. HTML définit un ensemble fixe de jetons comme `name`, `email`, `tel`, `street-address` et `postal-code`. Quand un champ en utilise un correctement, les navigateurs peuvent le remplir à partir des informations enregistrées, et les outils d'assistance peuvent y ajouter des icônes ou des étiquettes familières.

Une valeur inventée (`autocomplete="mail"`), une faute d'orthographe, des jetons dans le mauvais ordre, ou un jeton incompatible avec le type de champ (comme `autocomplete="email"` sur une case à cocher) empêchent tout cela de fonctionner.

La vérification automatique peut confirmer qu'une valeur est valide et adaptée au type de champ. Elle ne peut pas dire si un champ qui recueille des données personnelles n'a pas du tout d'`autocomplete`, ni si le jeton décrit ce que le champ demande réellement. Examinez ces deux points manuellement.

## Qui est concerné

- Les personnes ayant un handicap moteur, pour qui la saisie est lente ou fatigante et le remplissage automatique épargne un réel effort.
- Les personnes ayant un handicap cognitif ou des troubles de la mémoire, qui peuvent avoir du mal à se rappeler ou à orthographier des informations comme un code postal.
- Les personnes qui utilisent des outils ajoutant des symboles ou des étiquettes simplifiées aux types de champs connus.
- Les utilisateurs sur mobile, qui profitent de frappes moins nombreuses.

## Comment corriger

1. Pour chaque champ qui concerne l'utilisateur, choisissez le jeton qui correspond à sa fonction : `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code`, etc.
2. Corrigez l'orthographe et l'ordre. Les parties facultatives viennent en premier : un nom de section (`section-…`), puis `shipping` ou `billing`, puis `home`, `work` ou `mobile` pour les champs de contact, puis le jeton du champ.
3. Assurez-vous que le jeton convient au type de champ ; `tel` va sur un champ de texte ou de téléphone, pas sur un champ numérique.
4. N'utilisez `autocomplete="off"` que s'il y a une vraie raison, comme un code à usage unique ; c'est une valeur valide, mais elle supprime le bénéfice.
5. N'utilisez pas `autocomplete` pour stocker vos propres libellés ; utilisez plutôt un attribut `data-`.

## Exemples

```html incorrect
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Code postal</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Code postal</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
