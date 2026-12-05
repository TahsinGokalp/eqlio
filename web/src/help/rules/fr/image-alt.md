---
title: Donner une alternative textuelle à chaque image
criteria: 1.1.1
---

## Ce que cela signifie

Un élément `<img>` n'a pas d'alternative textuelle que les technologies d'assistance puissent lire : il n'a pas d'attribut `alt`, ni `aria-label`, `aria-labelledby` ou `title`. Sans alternative, un lecteur d'écran lit le nom du fichier à la place, ou ignore l'image et laisse un vide que l'utilisateur ne peut pas voir.

Chaque image demande une décision. Si elle porte une information, l'alternative dit quelle est cette information. Si elle n'est que décorative, un `alt=""` vide indique aux technologies d'assistance de l'ignorer.

## Qui est concerné

- Les personnes aveugles et malvoyantes qui utilisent un lecteur d'écran ou un afficheur braille.
- Les personnes qui naviguent avec les images désactivées, ou avec une connexion lente où les images ne se chargent pas.
- Les utilisateurs de la commande vocale, qui ont besoin d'un nom à prononcer lorsqu'une image est un lien ou un bouton.

## Comment corriger

1. Ajoutez un attribut `alt` à chaque `<img>`.
2. Pour une image informative, décrivez sa fonction en quelques mots, pas son apparence : « Logo de l'entreprise » est moins utile que le nom de l'entreprise.
3. Pour une image placée dans un lien ou un bouton sans autre texte, décrivez la destination du lien ou l'action du bouton.
4. Pour une image purement décorative, utilisez `alt=""` (sans espace entre les guillemets), ou déplacez-la dans le CSS.
5. Ne commencez pas par « Image de » ou « Photo de » ; les lecteurs d'écran annoncent déjà qu'il s'agit d'une image.
6. Si un graphique ou un schéma demande plus d'une phrase, gardez un `alt` court et donnez la description complète dans le texte voisin.

## Exemples

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Boulangerie Northwind">
<a href="/cart"><img src="/icons/cart.svg" alt="Panier"></a>
<img src="/images/divider.png" alt="">
```
