---
title: Indiquer la langue de la page sur l'élément html
criteria: 3.1.1
---

## Ce que cela signifie

L'élément `<html>` n'a pas d'attribut `lang`, ou celui-ci est vide. Sans lui, les navigateurs et les technologies d'assistance doivent deviner dans quelle langue la page est écrite. Les lecteurs d'écran utilisent généralement la voix par défaut de l'utilisateur : une page en allemand peut ainsi être lue avec les règles de prononciation de l'anglais et devenir difficile, voire impossible à comprendre.

Le réglage de la langue a aussi d'autres effets : il détermine les dictionnaires de césure et de correction orthographique appliqués, la façon dont les outils de traduction traitent la page, et les glyphes de police choisis pour certaines écritures.

La vérification confirme seulement qu'une valeur `lang` est présente. Elle ne peut pas dire si cette valeur correspond à la langue dans laquelle le texte est réellement écrit ; une personne qui connaît le contenu doit le confirmer.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui ont besoin de la bonne voix et des bonnes règles de prononciation pour comprendre le texte.
- Les personnes qui utilisent la synthèse vocale ou des outils de lecture à voix haute comme aide à la lecture, dont beaucoup de personnes dyslexiques.
- Les personnes qui dépendent de la traduction automatique, qui fonctionne mieux lorsque la langue source est connue.
- Les utilisateurs d'afficheur braille, car les tables de transcription braille dépendent de la langue.

## Comment corriger

1. Ajoutez à l'élément `<html>` un attribut `lang` indiquant la langue principale de la page, comme `lang="en"`, `lang="tr"` ou `lang="de"`.
2. Utilisez une étiquette de langue valide. Une sous-étiquette de région est facultative (`en-GB`, `pt-BR`) ; ajoutez-la seulement lorsque la variante régionale compte.
3. Sur un site proposé en plusieurs langues, définissez la valeur pour chaque page à partir de la même source que celle qui choisit la langue du contenu, pour qu'elles ne divergent jamais.
4. Pour les passages dans une autre langue au sein de la page, ajoutez `lang` à l'élément qui les entoure, par exemple `<blockquote lang="fr">`.
5. Assurez-vous que les applications monopages mettent à jour l'attribut lorsque l'utilisateur change de langue sans rechargement de la page.

## Exemples

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Horaires d'ouverture</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="fr">
  <head><title>Horaires d'ouverture</title></head>
  <body>...</body>
</html>
```
