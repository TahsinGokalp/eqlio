---
title: Donner aux boutons image une alternative textuelle qui dit ce qu'ils font
criteria: 1.1.1, 4.1.2
---

## Ce que cela signifie

Un `<input type="image">` n'a pas d'alternative textuelle. Ce type d'input est un bouton d'envoi dessiné avec une image : l'image est donc sa seule étiquette. Sans attribut `alt` (ni `aria-label` ou `aria-labelledby`), les technologies d'assistance n'ont rien d'autre à annoncer que « bouton », ou elles lisent le nom du fichier image.

Comme l'image sert de bouton, son alternative textuelle doit décrire l'action, pas l'image. Une icône de loupe doit être annoncée « Rechercher », pas « Loupe ».

La vérification peut trouver une alternative absente ou vide. Elle ne peut pas juger si le texte correspond à ce que fait réellement le bouton ; une personne doit donc le relire.

## Qui est concerné

- Les personnes aveugles et malvoyantes qui utilisent un lecteur d'écran ou un afficheur braille.
- Les utilisateurs de la commande vocale, qui ont besoin d'un nom à prononcer pour activer le bouton.
- Les personnes qui naviguent avec les images désactivées, ou dont les images ne se chargent pas, et qui verraient sinon un composant d'interface vide.
- Les personnes ayant un handicap cognitif, à qui un verbe d'action clair est utile.

## Comment corriger

1. Ajoutez un attribut `alt` à chaque `<input type="image">`.
2. Écrivez l'action que réalise le bouton : « Rechercher », « Se connecter », « Passer la commande ».
3. Si l'image contient du texte, reprenez ce texte dans `alt`.
4. N'utilisez pas `alt=""`. Contrairement à une image de décoration, un bouton image a toujours besoin d'un nom, car c'est un composant d'interface.
5. Envisagez d'utiliser un `<button type="submit">` contenant un `<img>` ou un SVG intégré ; il est plus facile à mettre en forme et à étiqueter.

## Exemples

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Termes de recherche">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Termes de recherche">
  <input type="image" src="/icons/magnifier.svg" alt="Rechercher">
</form>
```
