---
title: Utiliser un code de langue valide sur l'élément html
criteria: 3.1.1
---

## Ce que cela signifie

L'élément `<html>` a un attribut `lang`, mais sa valeur n'est pas une étiquette de langue reconnaissable. Les causes fréquentes sont un nom de langue complet (`lang="english"`), un code de pays utilisé comme s'il s'agissait d'une langue (`lang="uk"` pour l'anglais, qui signifie en réalité ukrainien), un trait de soulignement au lieu d'un trait d'union (`lang="en_US"`), ou une valeur provisoire laissée par un gabarit.

Les navigateurs et les lecteurs d'écran lisent cette valeur pour choisir une voix, des règles de prononciation et des dictionnaires. S'ils ne la comprennent pas, ils l'ignorent et reviennent à une valeur par défaut, ce qui revient à un attribut absent. Une valeur valide mais erronée, comme `uk`, est pire : le texte est lu avec les règles d'une autre langue.

La vérification contrôle que la sous-étiquette de langue principale est un code connu. Elle ne peut pas dire si ce code correspond à la langue du texte : une personne doit donc encore confirmer que le contenu et la valeur concordent.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent la page avec une voix ou un accent qui ne convient pas.
- Les personnes qui utilisent des outils de lecture à voix haute comme aide à la lecture.
- Les utilisateurs du braille, dont la sortie braille dépend des tables de langue choisies.
- Les personnes qui utilisent la traduction automatique, qui peut se tromper sur la langue source.

## Comment corriger

1. Remplacez la valeur par une étiquette de langue valide. La première partie est un code de langue de deux ou trois lettres : `en`, `tr`, `de`, `fr`, `ja`.
2. Si vous ajoutez une région, séparez-la par un trait d'union, pas par un trait de soulignement : `en-US`, `de-AT`, `pt-BR`.
3. N'utilisez pas de codes de pays à la place des codes de langue. Par exemple, utilisez `sv` pour le suédois (et non `se`), `da` pour le danois (et non `dk`) et `en` pour l'anglais (et non `uk` ou `gb`).
4. Si la valeur provient d'un réglage du serveur ou du framework, corrigez-la à la source pour que chaque page reçoive l'étiquette corrigée.
5. Vérifiez les mêmes règles pour les attributs `lang` des autres éléments de la page.

## Exemples

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
