---
title: Ne pas laisser l'élément qui a le focus disparaître derrière un contenu fixe
criteria: 2.4.11
---

## Ce que cela signifie

Lorsqu'un élément reçoit le focus clavier, au moins une partie de cet élément doit rester visible. Les en-têtes collants, les bandeaux de cookies, les boutons de discussion et d'autres éléments fixes ou collants restent souvent à l'écran pendant le défilement de la page, et peuvent recouvrir l'élément qui vient de recevoir le focus.

Pendant l'analyse, un vrai navigateur parcourt la page avec la touche Tab. La vérification signale un échec lorsque l'élément qui a le focus est entièrement recouvert par un élément fixe ou collant doté de son propre arrière-plan. Elle signale un élément à examiner lorsque l'élément qui le recouvre n'a pas d'arrière-plan, car l'élément qui a le focus peut encore apparaître au travers. Les éléments seulement partiellement recouverts ne sont pas signalés.

La vérification examine la page telle qu'elle a été chargée. Des bandeaux qui apparaissent plus tard, ou des menus qui s'ouvrent par-dessus le contenu, peuvent masquer le focus dans d'autres situations ; parcourez donc aussi la page vous-même avec la touche Tab.

## Qui est concerné

- Les utilisateurs du clavier, qui ne savent plus où ils se trouvent lorsque l'élément qui a le focus disparaît derrière un bandeau.
- Les personnes malvoyantes qui utilisent le zoom, pour qui les éléments fixes occupent une plus grande part de l'écran.
- Les personnes ayant des troubles de l'attention ou de la mémoire, qui ont besoin de voir ce qu'elles s'apprêtent à activer.

## Comment corriger

1. Ajoutez `scroll-padding-top` au conteneur qui défile (souvent `html`), avec la hauteur de l'en-tête collant, afin que les éléments qui reçoivent le focus défilent jusqu'à une position située en dessous.
2. Utilisez `scroll-margin` sur les éléments qui ont besoin de plus d'espace, par exemple devant un pied de page collant.
3. Placez les bandeaux de cookies et autres bandeaux de façon qu'ils ne recouvrent pas le contenu, par exemple en haut de la page, dans le flux normal.
4. Permettez de fermer les bandeaux et les fenêtres de discussion, et ne les rouvrez pas sur chaque page.
5. Parcourez la page avec la touche Tab, y compris avec un zoom élevé, et vérifiez que l'élément qui a le focus est toujours visible.

## Exemples

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
