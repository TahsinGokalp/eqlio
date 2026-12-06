---
title: Ne pas utiliser d'attributs ARIA interdits pour l'élément
criteria: 4.1.2
---

## Ce que cela signifie

Un élément utilise un attribut ARIA explicitement interdit pour son rôle. Le cas le plus fréquent est un nom, `aria-label` ou `aria-labelledby`, sur un élément qui n'a pas le droit d'en avoir. Cela comprend les éléments `<div>` et `<span>` simples sans rôle (leur rôle est `generic`), les éléments avec `role="presentation"` ou `role="none"`, et les rôles de niveau texte comme `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` et `caption`.

Les navigateurs et les lecteurs d'écran traitent ces attributs de façon incohérente. Certains ignorent l'étiquette, si bien que le texte n'atteint jamais l'utilisateur ; d'autres la lisent à la place du contenu, si bien que le texte visible est perdu. Dans les deux cas, l'auteur ne peut pas se fier à ce qui est entendu.

La vérification trouve l'attribut interdit. Elle ne peut pas savoir ce que l'auteur voulait exprimer : c'est à vous de décider comment transmettre correctement cette information.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui peuvent manquer l'étiquette ou le contenu qu'elle a remplacé, selon leur logiciel.
- Les utilisateurs d'afficheur braille, qui subissent la même incohérence.
- Les utilisateurs de commande vocale, qui ne peuvent pas compter sur l'étiquette pour cibler l'élément.

## Comment corriger

1. Demandez-vous à quoi l'étiquette devait servir. Si elle ajoute une information que les utilisateurs voyants obtiennent d'une icône ou d'un symbole, placez cette information dans un texte visible ou dans un texte masqué visuellement à l'intérieur de l'élément.
2. Si l'élément est en réalité une image composée de texte ou de symboles, comme une note en étoiles, donnez-lui `role="img"` et conservez le `aria-label`.
3. Si l'élément est en réalité interactif, utilisez un vrai composant d'interface comme `<button>`, qui peut recevoir un nom.
4. Si l'étiquette répète le texte visible, supprimez-la simplement.
5. Pour `role="none"` ou `role="presentation"`, retirez le rôle ou l'attribut ; un élément ne peut pas être à la fois exclu de la sémantique et nommé.

## Exemples

```html incorrect
<span aria-label="Note : 4 sur 5">★★★★☆</span>
<p aria-label="Important">Le paiement est dû le premier du mois.</p>
```

```html correct
<span role="img" aria-label="Note : 4 sur 5">★★★★☆</span>
<p><strong>Important :</strong> Le paiement est dû le premier du mois.</p>
```
