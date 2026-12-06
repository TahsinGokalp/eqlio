---
title: Garder le contenu masqué hors de l'ordre du focus clavier
criteria: 4.1.2
---

## Ce que cela signifie

Un élément marqué `aria-hidden="true"` peut toujours recevoir le focus clavier, soit parce qu'il est lui-même focalisable, soit parce qu'il contient des liens, des boutons, des champs de formulaire ou des éléments dont le `tabindex` vaut zéro ou plus. `aria-hidden` retire du contenu de ce que les technologies d'assistance restituent, mais n'empêche pas le navigateur d'y déplacer le focus.

Il en résulte un arrêt « fantôme » dans l'ordre de tabulation. Un utilisateur de lecteur d'écran appuie sur Tab et arrive sur quelque chose qui est annoncé sans nom ni rôle, ou pas annoncé du tout. Il ne peut pas savoir ce qui a le focus ni ce qui se passera s'il appuie sur Entrée.

Cela provient généralement de menus hors écran, de carrousels qui masquent les diapositives inactives, ou de contenu dupliqué masqué aux lecteurs d'écran sans avoir été rendu non focalisable.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui atteignent des arrêts de focus muets ou dénués de sens.
- Les utilisateurs du clavier malvoyants, qui peuvent perdre la trace du focus lorsqu'il arrive sur un contenu masqué ou hors écran.
- Les utilisateurs de commande vocale, qui peuvent ne pas réussir à cibler l'élément qui a le focus.

## Comment corriger

1. Déterminez si le contenu doit être masqué pour tout le monde. S'il n'est pas censé être visible pour le moment, masquez-le entièrement avec l'attribut `hidden` ou `display: none` ; vous n'avez alors plus du tout besoin de `aria-hidden`.
2. Si le contenu reste visible mais doit être ignoré, rendez tout ce qu'il contient non focalisable : ajoutez `tabindex="-1"` aux liens et aux composants personnalisés et `disabled` aux champs de formulaire, ou utilisez l'attribut `inert` sur le conteneur.
3. Si le contenu est destiné à être utilisé, retirez plutôt `aria-hidden`.
4. Pensez à annuler ces modifications lorsque le contenu redevient actif, par exemple à l'ouverture d'un menu ou lorsqu'une diapositive devient la diapositive courante.
5. La vérification trouve le contenu focalisable dans les zones masquées ; testez en parcourant la page avec la touche Tab pour confirmer que le focus ne disparaît jamais.

## Exemples

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Accueil</a>
  <a href="/contact">Contact</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Accueil</a>
  <a href="/contact">Contact</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Diapositive précédente</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Diapositive précédente</button>
</div>
```
