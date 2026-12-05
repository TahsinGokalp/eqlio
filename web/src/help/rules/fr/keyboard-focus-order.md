---
title: Faire suivre l'ordre visuel à l'ordre de tabulation
criteria: 2.4.3
---

## Ce que cela signifie

Lorsqu'une personne appuie sur Tab, le focus doit parcourir la page dans un ordre qui respecte son sens, généralement l'ordre dans lequel le contenu se lit. Si le focus saute d'un endroit à l'autre, les personnes perdent le fil et peuvent manquer des parties de la page.

Pendant l'analyse, un vrai navigateur parcourt la page avec la touche Tab. La vérification ne signale jamais d'échec, seulement des éléments à examiner : lorsque le focus remonte dans la page de plus d'une demi-hauteur d'écran, et lorsqu'un élément a un `tabindex` positif. Les arrêts dans des éléments fixes ou collants, comme un en-tête collant, ne sont pas pris en compte pour les sauts.

Tous les sauts ne posent pas problème : le focus peut à juste titre remonter vers une barre latérale ou passer à la colonne suivante d'une mise en page. Une personne doit décider si l'ordre garde son sens ; parcourez donc vous-même les endroits signalés avec la touche Tab.

## Qui est concerné

- Les utilisateurs du clavier, qui s'attendent à ce que le focus suive l'ordre de lecture.
- Les utilisateurs de loupe d'écran, qui ne voient qu'une partie de l'écran et perdent le fil lorsque le focus saute.
- Les utilisateurs de lecteurs d'écran, pour qui l'ordre du code détermine l'ordre dans lequel la page est lue.
- Les personnes ayant des troubles de l'attention ou de la mémoire.

## Comment corriger

1. Placez les éléments dans le code dans le même ordre qu'à l'écran.
2. N'utilisez pas de `tabindex` positif (comme `tabindex="1"`). Utilisez `tabindex="0"` ou aucun `tabindex`, et modifiez plutôt l'ordre du code.
3. Évitez le CSS qui modifie l'ordre visuel d'une façon qui en change le sens, comme `order`, `flex-direction: row-reverse` ou le positionnement absolu.
4. Parcourez la page avec la touche Tab et vérifiez que l'ordre a du sens.

## Exemples

```html incorrect
<form>
  <label for="name">Nom</label>
  <input id="name" tabindex="2">
  <label for="email">E-mail</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Envoyer</button>
</form>
```

```html correct
<form>
  <label for="name">Nom</label>
  <input id="name">
  <label for="email">E-mail</label>
  <input id="email">
  <button>Envoyer</button>
</form>
```
