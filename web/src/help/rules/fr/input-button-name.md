---
title: Donner un texte aux boutons de type input
criteria: 4.1.2
---

## Ce que cela signifie

Un `<input>` de type `button`, `submit` ou `reset` n'a pas de nom accessible. Pour ces boutons, le texte visible provient de l'attribut `value`. Un input `type="button"` sans `value`, ou avec une valeur vide, s'affiche comme un bouton vide, et les technologies d'assistance n'annoncent que « bouton », sans rien qui dise ce qu'il fait.

Les inputs submit et reset reçoivent du navigateur un texte par défaut (« Envoyer », « Réinitialiser ») lorsque `value` est absent ; ils passent donc généralement la vérification. La règle les signale tout de même lorsque `value=""` est défini explicitement, ce qui supprime ce texte par défaut.

La vérification peut dire si un nom existe. Elle ne peut pas dire si « OK » ou « Aller » est assez clair dans le contexte ; une personne doit lire le texte à côté du formulaire auquel il appartient.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui entendent « bouton » sans indication de ce qu'il va faire.
- Les utilisateurs de la commande vocale, qui ont besoin d'un nom à prononcer pour appuyer sur le bouton.
- Les personnes voyantes, qui voient un composant d'interface vide ou peu clair lorsque `value` est absent.
- Les personnes ayant un handicap cognitif, qui s'appuient sur des textes clairs et précis.

## Comment corriger

1. Ajoutez un attribut `value` qui dit ce que fait le bouton : `value="Rechercher"`, `value="Ajouter au panier"`.
2. Préférez un verbe précis à un verbe générique ; « Envoyer le message » est plus clair que « Valider ».
3. Si vous avez besoin d'une icône ou d'un contenu plus riche, utilisez plutôt un élément `<button>`, qui peut contenir du texte et des images.
4. N'utilisez `aria-label` que lorsqu'il est impossible de donner au bouton un texte visible, et gardez-le cohérent avec l'icône affichée.
5. Supprimez `value=""` des inputs submit et reset, sauf si vous le remplacez par un vrai texte.
6. Évitez si possible `type="reset"` ; on l'active facilement par erreur, et il efface la saisie de l'utilisateur.

## Exemples

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Appliquer les filtres" onclick="applyFilters()">
<input type="submit" value="Envoyer le message">
```
