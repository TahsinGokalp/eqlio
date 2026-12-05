---
title: Rendre les éléments cliquables accessibles au clavier
criteria: 2.1.1
---

## Ce que cela signifie

Tout ce qui peut se faire à la souris doit aussi être possible au clavier. Un `<div>` ou un `<span>` qui réagit aux clics ressemble à un bouton, mais le navigateur ne permet pas au focus clavier de l'atteindre : les utilisateurs du clavier ne peuvent donc pas s'en servir.

La vérification signale à examiner les éléments qui semblent cliquables, parce qu'ils ont un curseur en forme de main ou un attribut `onclick`, mais qui ne peuvent pas recevoir le focus clavier et ne contiennent rien qui le puisse. Elle ne signale jamais d'échec : un curseur en forme de main ne prouve pas à lui seul que l'élément fait quelque chose, et la même action peut être disponible d'une autre manière.

Les gestionnaires de clic ajoutés par des scripts ne sont pas visibles depuis la page ; la vérification peut donc manquer des éléments. Essayez la page au clavier pour les trouver.

## Qui est concerné

- Les utilisateurs du clavier, qui ne peuvent ni atteindre ni activer le composant d'interface.
- Les personnes qui utilisent des contacteurs ou d'autres modes de saisie semblables au clavier.
- Les utilisateurs de lecteurs d'écran, à qui rien n'indique que l'élément est un composant d'interface.
- Les utilisateurs de la commande vocale, qui peuvent ne pas pouvoir nommer l'élément.

## Comment corriger

1. Utilisez un `<button>` pour les actions et un `<a href>` pour les liens. Ils peuvent recevoir le focus et fonctionnent avec Entrée et Espace sans code supplémentaire.
2. Si vous devez créer un composant d'interface personnalisé, donnez-lui `tabindex="0"`, un `role` adapté (comme `role="button"`) et une gestion des touches Entrée et Espace.
3. Donnez au composant un indicateur de focus visible et un nom accessible.
4. Retirez le curseur en forme de main des éléments qui ne font rien quand on clique dessus.

## Exemples

```html incorrect
<div class="add-to-cart" onclick="addToCart()">Ajouter au panier</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">Ajouter au panier</button>
```
