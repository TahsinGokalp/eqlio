---
title: Utiliser des identifiants uniques pour les éléments référencés par les étiquettes et ARIA
criteria: 4.1.2
---

## Ce que cela signifie

Deux éléments ou plus de la page partagent le même `id`, et cet `id` est utilisé par un `<label for>` ou par un attribut ARIA comme `aria-labelledby`, `aria-describedby` ou `aria-controls`. Un `id` doit identifier un seul élément. Sinon, le navigateur n'en retient qu'un, généralement le premier, et la référence peut aboutir au mauvais élément.

Résultat : un champ de formulaire reçoit la mauvaise étiquette, un bouton est décrit par un message sans rapport, ou un composant d'interface pointe vers le mauvais panneau. Rien ne paraît anormal à l'écran, mais les technologies d'assistance disent aux utilisateurs autre chose que ce qu'ils voient.

La vérification automatique trouve les valeurs `id` répétées qui sont référencées. Elle ne peut pas dire quel élément devait être la cible ; c'est à vous d'en décider à partir du contenu.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui peuvent entendre une étiquette ou une description appartenant à un autre champ.
- Les utilisateurs de commande vocale, qui peuvent prononcer l'étiquette visible et constater que le nom attribué au champ par le navigateur est différent.
- Les personnes qui cliquent sur une étiquette pour placer le focus dans un champ ou le cocher, lorsque le clic aboutit à un autre champ.

## Comment corriger

1. Recherchez dans la page chaque `id` signalé et trouvez tous les éléments qui l'utilisent.
2. Donnez à chaque élément son propre `id`, et mettez à jour les valeurs `for`, `aria-labelledby`, `aria-describedby` ou `aria-controls` qui y font référence.
3. Quand un même composant apparaît plusieurs fois, générez les valeurs `id` dans le code (par exemple avec un compteur ou une fonction du framework) au lieu de les écrire en dur.
4. Vérifiez que les copies masquées, comme une version mobile et une version bureau d'un même formulaire, ne réutilisent pas les mêmes valeurs `id`.
5. Testez les champs corrigés avec un lecteur d'écran pour confirmer que chacun annonce la bonne étiquette.

## Exemples

```html incorrect
<label for="qty">Nombre de tasses</label>
<input id="qty" type="number">
<label for="qty">Nombre d'assiettes</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Nombre de tasses</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Nombre d'assiettes</label>
<input id="qty-plates" type="number">
```
