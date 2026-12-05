---
title: Donner un nom à chaque interrupteur, case à cocher et bouton radio personnalisé
criteria: 4.1.2
---

## Ce que cela signifie

Un élément construit comme un composant d'interface personnalisé à deux états n'a pas de nom accessible. La vérification porte sur les éléments ayant les rôles `checkbox`, `switch`, `radio`, `menuitemcheckbox` et `menuitemradio`. Les technologies d'assistance peuvent annoncer le type du composant d'interface et s'il est activé ou non, mais pas ce qu'il active ou désactive.

Les `<input type="checkbox">` et `<input type="radio">` natifs reçoivent leur nom d'un `<label>`. Un `<div>` ou un `<span>` doté d'un rôle ARIA ne peut pas utiliser `<label for>` : son nom doit donc venir de son propre texte, de `aria-label` ou de `aria-labelledby`. Quand aucun d'eux n'est présent, l'utilisateur entend quelque chose comme « interrupteur, désactivé » et rien d'autre.

La vérification automatique trouve les composants d'interface sans aucun nom. Elle ne peut pas juger si un nom existant décrit bien le réglage ; une personne doit le lire.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui ne peuvent pas savoir quelle option ils modifient.
- Les utilisateurs de commande vocale, qui n'ont aucun nom à prononcer pour actionner le composant d'interface.
- Les personnes ayant un handicap cognitif, qui s'appuient sur des étiquettes claires à côté des réglages et ont avantage à ce que l'étiquette visible soit reliée au composant d'interface.

## Comment corriger

1. Quand c'est possible, utilisez un `<input type="checkbox">` ou un `<input type="radio">` natif avec un `<label>`. Il obtient d'office un nom, la prise en charge du clavier et la gestion de l'état.
2. Pour un composant personnalisé, placez le texte de l'étiquette dans l'élément, ou faites pointer `aria-labelledby` vers l'`id` de l'étiquette visible voisine.
3. N'utilisez `aria-label` que s'il n'y a aucun texte visible auquel faire référence, et gardez la même formulation que ce que voient les utilisateurs voyants.
4. Pour un groupe de boutons radio, nommez chaque option et donnez aussi un nom au groupe, par exemple avec `role="radiogroup"` et `aria-labelledby` pointant vers la question.
5. Vérifiez que le nom décrit le réglage (« Notifications par e-mail ») et non l'état (« Activé ») ; l'état vient de `aria-checked`.

## Exemples

```html incorrect
<span>Mode sombre</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Mode sombre</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Afficher la grille</li>
```
