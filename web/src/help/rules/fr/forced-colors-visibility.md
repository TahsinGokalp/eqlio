---
title: Garder visibles les bords des composants d'interface et les icônes avec les couleurs forcées
criteria: 1.4.11
---

## Ce que cela signifie

Avec les couleurs forcées, comme un thème à contraste élevé sous Windows, le navigateur remplace les couleurs de la page par un petit ensemble choisi par la personne. Les couleurs d'arrière-plan prennent la couleur d'arrière-plan du thème, et les dégradés d'arrière-plan et les ombres portées (`box-shadow`) sont supprimés. Un bouton ou un champ de formulaire dont la forme n'était visible que grâce à l'un d'eux perd son bord, et l'on ne voit plus où il se trouve. Une icône dessinée comme une forme colorée peut devenir un aplat d'une seule couleur, ou disparaître.

Cette vérification ne s'exécute que lorsque le projet active le mode « Couleurs forcées ». Pendant l'analyse, un vrai navigateur active `forced-colors: active`. La vérification signale les composants d'interface, comme les boutons, les champs de formulaire et les éléments avec `role="button"`, qui n'ont pas de bordure et dont la forme n'était visible que grâce à une couleur d'arrière-plan, un dégradé ou une ombre portée. Elle signale aussi les petites images sans texte, comme les icônes SVG, en masque CSS ou en arrière-plan jusqu'à 96 pixels, qui deviennent une seule couleur unie. Un cas typique est une icône dessinée avec `mask-image` et `background-color`.

Chaque résultat est laissé à examiner : la vérification voit que le bord ou l'image a changé, pas si l'on peut encore utiliser le composant. Dans le même mode, l'analyse compare aussi chaque élément focalisable avec et sans focus, et signale un focus qui ne se voit plus sous la règle clavier `keyboard-focus-visible`, également à examiner.

## Qui est concerné

- Les personnes malvoyantes qui utilisent un thème à contraste élevé pour lire l'écran.
- Les personnes sensibles à la lumière ou migraineuses, qui utilisent des couleurs forcées sombres.
- Les personnes ayant des difficultés de lecture, qui choisissent leurs propres couleurs pour moins se fatiguer.

## Comment corriger

1. Donnez aux boutons et aux champs une bordure transparente, comme `border: 1px solid transparent`. Les couleurs forcées la rendent visible.
2. Dessinez les icônes SVG avec `currentColor`, pour qu'elles prennent la couleur de texte choisie par la personne.
3. Pour les icônes dessinées avec un masque CSS, définissez `background-color: CanvasText` ou `ButtonText` dans `@media (forced-colors: active)`, ou utilisez `forced-color-adjust` avec prudence.
4. Ne comptez pas sur `box-shadow` pour le focus ou le bord d'un composant ; utilisez `outline`, que les couleurs forcées conservent.
5. Activez vous-même un thème à contraste élevé et vérifiez que chaque composant et chaque icône restent visibles.

## Exemples

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
