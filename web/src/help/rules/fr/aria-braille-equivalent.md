---
title: Associer les étiquettes réservées au braille à un équivalent textuel ordinaire
criteria: 4.1.2
---

## Ce que cela signifie

Un élément utilise `aria-braillelabel` ou `aria-brailleroledescription` sans l'attribut ordinaire qu'il est censé accompagner. Ces attributs braille permettent de fournir une version plus courte ou spécialement formatée d'un nom ou d'une description de rôle pour les afficheurs braille. Ils sont prévus comme un complément, jamais comme la seule source de cette information.

Les paires sont les suivantes :

- `aria-braillelabel` n'a de sens que sur un élément qui a déjà un nom accessible, issu de son contenu, d'un `<label>`, de `aria-label` ou de `aria-labelledby`.
- `aria-brailleroledescription` n'a de sens qu'avec un `aria-roledescription`.

Quand la version ordinaire manque, la synthèse vocale et la plupart des autres outils n'ont rien à annoncer, et les afficheurs braille qui ne prennent pas en charge ces attributs récents non plus. Seul un petit groupe d'utilisateurs obtiendrait le texte, et le composant d'interface reste sans nom pour tous les autres.

## Qui est concerné

- Les utilisateurs de lecteur d'écran qui écoutent la synthèse vocale, qui n'obtiennent ni nom ni description de rôle personnalisée.
- Les utilisateurs du braille dont l'afficheur ou le lecteur d'écran ne prend pas encore en charge les attributs braille.
- Les utilisateurs de commande vocale, qui ont besoin d'un nom à prononcer.

## Comment corriger

1. Pour chaque `aria-braillelabel`, assurez-vous d'abord que l'élément a un vrai nom accessible. Ajoutez un texte visible, un `<label>`, `aria-label` ou `aria-labelledby`.
2. Pour chaque `aria-brailleroledescription`, ajoutez un `aria-roledescription` avec la formulation complète.
3. Demandez-vous si l'attribut braille est vraiment nécessaire. Dans la plupart des cas, le nom ordinaire fonctionne bien en braille, et la version propre au braille est à réserver aux vraies abréviations ou aux symboles que les lecteurs du braille attendent.
4. Gardez une version braille de même sens que la version ordinaire ; elle doit en être une forme abrégée, pas une information différente.
5. La vérification confirme qu'un équivalent ordinaire existe. Elle ne peut pas juger si le texte braille est une abréviation pertinente : faites-le relire par une personne qui lit le braille si possible.

## Exemples

```html incorrect
<button type="button" aria-braillelabel="env">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="dia">Résultats trimestriels</article>
```

```html correct
<button type="button" aria-label="Envoyer" aria-braillelabel="env">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="diapositive" aria-brailleroledescription="dia">Résultats trimestriels</article>
```
