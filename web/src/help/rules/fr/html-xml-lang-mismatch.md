---
title: Faire indiquer la même langue à lang et à xml:lang
criteria: 3.1.1
---

## Ce que cela signifie

L'élément `<html>` possède à la fois un attribut `lang` et un attribut `xml:lang`, et ils indiquent des langues de base différentes, par exemple `lang="en"` et `xml:lang="fr"`. L'attribut `xml:lang` est un vestige du XHTML. Certains outils lisent l'un des attributs, d'autres lisent l'autre : une incohérence signifie donc que des logiciels différents peuvent traiter la page comme étant dans des langues différentes.

Pour un lecteur d'écran, cela peut signifier que la page est lue avec la mauvaise voix et la mauvaise prononciation. Pour un outil de traduction ou un moteur de recherche, cela peut signifier qu'une mauvaise langue source est supposée. C'est la contradiction elle-même qui pose problème : il n'existe aucun moyen fiable de savoir quelle valeur l'emportera.

La vérification ne compare que les sous-étiquettes de langue principales. `lang="en-US"` avec `xml:lang="en-GB"` n'est pas signalé, car les deux désignent l'anglais. Une personne doit tout de même confirmer que la langue retenue est bien celle dans laquelle la page est rédigée.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui peuvent entendre le texte avec les règles d'une autre langue.
- Les personnes qui utilisent la synthèse vocale ou des outils de lecture à voix haute.
- Les utilisateurs d'afficheurs braille, car la sortie braille dépend de la langue.
- Les personnes qui s'appuient sur la traduction automatique.

## Comment corriger

1. Déterminez dans quelle langue la page est réellement rédigée.
2. Donnez cette langue aux deux attributs, ou supprimez simplement `xml:lang`. Les pages servies en HTML ordinaire n'en ont pas besoin.
3. Si la page est servie en XHTML (`application/xhtml+xml`), conservez les deux attributs et donnez-leur la même valeur.
4. Trouvez d'où viennent les deux valeurs. Souvent, l'une est codée en dur dans un gabarit tandis que l'autre suit le réglage de langue du site ; faites-les suivre toutes les deux le même réglage.
5. Vérifiez les autres éléments de la page qui portent les deux attributs, car la même incohérence peut s'y trouver.

## Exemples

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
