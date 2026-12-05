---
title: Donner à chaque cadre un nom qui décrit son contenu
criteria: 4.1.2
---

## Ce que cela signifie

Un `<iframe>` ou un `<frame>` n'a pas de nom accessible. Il n'a pas d'attribut `title`, ou son `title` est vide, et il n'a pas non plus de `aria-label` ni de `aria-labelledby`. Quand un lecteur d'écran atteint le cadre, il ne peut annoncer que « cadre » ou lire l'adresse de la page intégrée, ce qui aide rarement.

Les cadres contiennent souvent un contenu important : vidéos, cartes, formulaires de paiement, fenêtres de discussion, publicités. Un nom permet aux utilisateurs de décider s'ils entrent dans le cadre ou s'ils le passent, et de le retrouver dans la liste des cadres de la page.

La vérification peut dire si un nom existe. Elle ne peut pas dire s'il a du sens ; un `title` comme « iframe » ou « frame1 » passe la vérification mais n'aide personne : une personne doit donc lire les noms.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent le nom du cadre lorsqu'ils l'atteignent ou lorsqu'ils listent les cadres d'une page.
- Les utilisateurs de commande vocale, qui ont besoin d'un nom à prononcer pour se rendre dans le cadre.
- Les utilisateurs d'afficheur braille, sur lequel un cadre sans nom n'apparaît que sous la forme d'un rôle seul.

## Comment corriger

1. Ajoutez un attribut `title` à chaque `<iframe>` et `<frame>`.
2. Décrivez en quelques mots ce que contient ou fait le cadre : « Carte de nos magasins », « Formulaire de paiement par carte », « Vidéo de démonstration du produit ».
3. Évitez les mots génériques employés seuls, comme « iframe », « intégration » ou « contenu ».
4. Si le cadre est décoratif ou purement technique (par exemple un cadre de suivi masqué), masquez-le pour tout le monde avec `hidden` ou `display: none` et ne lui donnez aucun contenu focalisable, plutôt que de le laisser sans nom.
5. Si un titre visible décrit déjà le contenu intégré, vous pouvez y faire référence avec `aria-labelledby` plutôt que de répéter le texte dans `title`.
6. Rendez le nom unique si la page contient plusieurs cadres.

## Exemples

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Carte indiquant notre boutique rue du Port"></iframe>
```
