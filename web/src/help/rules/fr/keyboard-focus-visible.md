---
title: Montrer où se trouve le focus clavier
criteria: 2.4.7
---

## Ce que cela signifie

Lorsqu'une personne appuie sur Tab, l'élément qui reçoit le focus doit changer de façon visible, pour qu'elle voie où elle se trouve dans la page. Pendant l'analyse, un vrai navigateur parcourt la page avec la touche Tab. Pour chaque arrêt, il compare l'élément et la zone qui l'entoure (8 pixels de chaque côté) avec et sans focus.

La vérification signale un échec lorsque rien ne change du tout à l'écran, généralement parce que la page supprime le contour du navigateur avec `outline: none` sans rien mettre à la place. Elle signale un élément à examiner lorsque le changement est très faible, ou lorsque le focus arrive sur un élément situé hors de l'écran ou sans dimensions, comme les liens d'un menu fermé simplement déplacé hors de la vue.

La vérification peut dire que quelque chose a changé, pas si ce changement se remarque facilement. Une ligne fine et pâle peut passer la vérification et rester difficile à voir. Examinez vous-même les éléments signalés, et parcourez la page avec la touche Tab pour voir où va le focus.

## Qui est concerné

- Les utilisateurs du clavier, qui ne peuvent pas savoir quel lien ou quel bouton ils s'apprêtent à activer.
- Les personnes malvoyantes ou ayant des troubles de l'attention, qui ont besoin d'un indicateur de focus net et marqué pour ne pas perdre le fil.
- Les personnes qui utilisent des contacteurs ou la commande vocale avec le clavier.

## Comment corriger

1. Donnez à chaque élément focalisable un style de focus visible, par exemple avec `:focus-visible`.
2. Utilisez un contour légèrement décalé de l'élément, dans une couleur suffisamment contrastée à la fois avec l'élément et avec l'arrière-plan.
3. Ne définissez jamais `outline: none` ou `outline: 0` sans un remplacement au moins aussi facile à voir.
4. Masquez les liens des menus et panneaux fermés avec `display: none`, `visibility: hidden` ou l'attribut `inert`, pour que le focus n'arrive pas sur quelque chose d'invisible.
5. Parcourez la page avec la touche Tab et vérifiez que vous voyez toujours où se trouve le focus.

## Exemples

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Produits</a>
  <a href="/contact">Contact</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Produits</a>
  <a href="/contact">Contact</a>
</nav>
```
