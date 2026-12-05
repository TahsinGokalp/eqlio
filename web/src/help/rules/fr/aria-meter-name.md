---
title: Donner un nom à chaque jauge
criteria: 1.1.1
---

## Ce que cela signifie

Un élément avec `role="meter"` n'a pas de nom accessible. Une jauge affiche une mesure dans une plage connue, comme l'espace disque utilisé, le niveau de batterie ou la robustesse d'un mot de passe. Visuellement, la barre et sa couleur suffisent, mais les technologies d'assistance ne peuvent restituer que le nombre : sans nom, un lecteur d'écran dit quelque chose comme « jauge, 70 pour cent » sans indiquer ce qui est mesuré.

Quand une page contient plusieurs jauges, le problème s'aggrave : l'utilisateur entend plusieurs nombres et ne peut pas les distinguer.

La vérification trouve les jauges sans aucun nom. Elle ne peut pas juger si le nom que vous ajoutez explique bien la mesure, ni si la valeur elle-même est restituée de façon utile.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent une valeur sans savoir à quoi elle se rapporte.
- Les utilisateurs d'afficheur braille, qui reçoivent le même nombre brut.
- Les personnes ayant un handicap cognitif qui utilisent des outils de lecture pour comprendre les éléments graphiques affichés.

## Comment corriger

1. Si la jauge a une étiquette visible, donnez à l'étiquette un `id` et faites-y référence avec `aria-labelledby` sur la jauge.
2. S'il n'y a pas d'étiquette visible, ajoutez un `aria-label` qui nomme la mesure, par exemple « Espace de stockage utilisé ».
3. Envisagez plutôt l'élément natif `<meter>`, étiqueté par un `<label for>`.
4. Si le nombre brut n'a pas de sens à lui seul, ajoutez `aria-valuetext` avec une version lisible, par exemple « 7 Go sur 10 ».
5. N'utilisez pas une jauge pour la progression d'une tâche ; c'est le rôle de `progressbar`.

## Exemples

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Espace de stockage utilisé</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 Go sur 10">
  <div class="fill" style="width: 70%"></div>
</div>
```
