---
title: Rendre les zones défilantes accessibles au clavier
criteria: 2.1.1, 2.1.3
---

## Ce que cela signifie

Un élément de la page a sa propre barre de défilement, parce que son contenu est plus grand que la boîte et que son `overflow` vaut `auto` ou `scroll`. Mais ni l'élément ni son contenu ne peuvent recevoir le focus clavier.

Les utilisateurs de la souris et des écrans tactiles peuvent faire défiler la zone, mais les utilisateurs du clavier ne peuvent pas y amener le focus : les touches fléchées et Page suivante font alors défiler toute la page. Le contenu coupé ne peut jamais être lu. Certains navigateurs rendent désormais ces zones focalisables d'eux-mêmes, mais pas tous ; la page ne doit donc pas compter là-dessus.

## Qui est concerné

- Les utilisateurs du clavier, qui ne peuvent pas faire défiler la zone pour voir le contenu masqué.
- Les personnes ayant un handicap moteur qui utilisent des contacteurs ou d'autres modes de saisie semblables au clavier.
- Les utilisateurs de lecteurs d'écran, qui peuvent ne pas savoir que la zone défile ni ce qu'elle contient.

## Comment corriger

1. Ajoutez `tabindex="0"` à l'élément qui défile, pour que les utilisateurs du clavier puissent lui donner le focus et le faire défiler avec les touches fléchées.
2. Donnez-lui un nom et un rôle pour que les lecteurs d'écran annoncent ce que c'est, par exemple `role="region"` avec un `aria-label` ou un `aria-labelledby` qui pointe vers son titre.
3. Assurez-vous que le contour de focus est bien visible sur l'élément.
4. Si la zone contient des liens ou des champs de formulaire, vérifiez que leur donner le focus fait aussi défiler la partie masquée jusqu'à la vue ; si tout le contenu peut être atteint ainsi, aucun arrêt de tabulation supplémentaire n'est nécessaire.
5. Demandez-vous si le défilement intérieur est vraiment nécessaire. Laisser le contenu s'agrandir avec la page est souvent plus simple pour tout le monde.

La vérification trouve les zones défilantes sans élément focalisable. Elle ne peut pas dire si chaque partie du contenu peut être atteinte ; testez donc au clavier.

## Exemples

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Conditions générales …</p>
  <p>Encore du texte qui ne tient pas …</p>
</div>
```

```html correct
<h2 id="terms-heading">Conditions générales</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Conditions générales …</p>
  <p>Encore du texte qui ne tient pas …</p>
</div>
```
