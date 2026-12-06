---
title: Utiliser des codes de langue valides pour les parties de la page
criteria: 3.1.2
---

## Ce que cela signifie

Un élément de la page a un attribut `lang` dont la valeur n'est pas un code de langue reconnu, comme `lang="english"`, `lang="fr_FR"` ou un code inventé. L'attribut `lang` indique aux logiciels dans quelle langue est rédigé un passage.

Les lecteurs d'écran l'utilisent pour passer à la bonne voix et à la bonne prononciation. Avec un code invalide, ils continuent de lire dans la langue principale de la page : une citation anglaise lue avec les règles du français peut devenir difficile, voire impossible à comprendre. Les navigateurs utilisent aussi la langue pour la césure, la vérification orthographique et la traduction.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui entendent les passages en langue étrangère mal prononcés.
- Les utilisateurs du braille, dont l'afficheur peut appliquer les mauvaises règles d'abrégé.
- Les personnes qui utilisent des outils de traduction ou des fonctions de synthèse vocale.
- Les personnes qui ont besoin d'une césure et d'un choix de police corrects pour bien lire.

## Comment corriger

1. Remplacez la valeur par une étiquette de langue valide : un code de langue de deux ou trois lettres comme `fr`, `de` ou `tr`.
2. Si vous avez besoin d'une région, ajoutez-la après un trait d'union, comme `en-GB` ou `pt-BR`. Utilisez un trait d'union, pas un trait de soulignement.
3. Supprimez les attributs `lang` vides ou sans signification plutôt que de deviner.
4. Ne marquez que les passages qui sont vraiment dans une autre langue. Les noms et les mots entrés dans la langue principale n'ont généralement pas besoin de leur propre `lang`.
5. Assurez-vous que l'élément `<html>` a lui aussi un `lang` valide ; c'est une autre règle qui le vérifie.

La vérification confirme que le code est valide. Elle ne peut pas dire s'il correspond à la langue réelle du texte ; une personne doit le vérifier.

## Exemples

```html incorrect
<p>Comme on dit à Londres, <span lang="english">practice makes perfect</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>Comme on dit à Londres, <span lang="en">practice makes perfect</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
