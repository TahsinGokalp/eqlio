---
title: Donner une étiquette à chaque champ de formulaire
criteria: 4.1.2
---

## Ce que cela signifie

Un champ de formulaire comme un `<input>`, un `<select>` ou un `<textarea>` n'a pas de nom accessible. Rien n'indique aux technologies d'assistance à quoi sert le champ : il n'est pas relié à un élément `<label>`, il n'a ni `aria-label` ni `aria-labelledby`, et il n'a pas de `title`. Un lecteur d'écran annonce alors seulement « texte modifiable » ou « zone de liste déroulante », et l'utilisateur doit deviner quoi saisir.

Le texte indicatif (placeholder) n'est pas un substitut fiable. Il disparaît dès que l'utilisateur commence à saisir, il est souvent peu contrasté, et il n'est pas traité comme une étiquette de manière cohérente par les navigateurs et les technologies d'assistance.

La vérification peut dire si un champ a un nom. Elle ne peut pas dire si ce nom est clair ou correspond à ce que le champ demande réellement ; une personne doit lire les étiquettes dans leur contexte.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui ne voient pas le texte voisin et dépendent du nom du champ.
- Les utilisateurs de la commande vocale, qui prononcent l'étiquette d'un champ pour s'y rendre.
- Les personnes ayant des troubles cognitifs ou de la mémoire, qui ont besoin que l'étiquette reste visible pendant la saisie.
- Les personnes ayant un handicap moteur, à qui un `<label>` cliquable est utile car il agrandit la cible.

## Comment corriger

1. Ajoutez un `<label>` visible pour chaque champ et reliez-le avec `for` et un `id` correspondant, ou placez le champ à l'intérieur du `<label>`.
2. Faites décrire au texte de l'étiquette ce qu'il faut saisir : « Adresse e-mail », « Date de naissance ».
3. Si une étiquette visible ne trouve vraiment pas sa place dans la mise en page, comme pour un champ de recherche unique à côté d'un bouton « Rechercher », utilisez `aria-label` ou faites pointer `aria-labelledby` vers un texte existant.
4. Ne vous fiez pas au seul `placeholder`. Vous pouvez le garder pour une valeur d'exemple, mais ajoutez aussi une vraie étiquette.
5. Pour un groupe de boutons radio ou de cases à cocher, étiquetez chaque option et placez le groupe dans un `<fieldset>` avec une `<legend>`.
6. Les champs masqués (`type="hidden"`) n'ont pas besoin d'étiquette.

## Exemples

```html incorrect
<p>E-mail</p>
<input type="email" name="email" placeholder="vous@example.com">
```

```html correct
<label for="email">E-mail</label>
<input type="email" id="email" name="email" placeholder="vous@example.com">
```
