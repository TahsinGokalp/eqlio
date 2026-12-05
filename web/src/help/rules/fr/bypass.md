---
title: Fournir un moyen de passer le contenu répété
criteria: 2.4.1
---

## Ce que cela signifie

La page n'offre aucun moyen de passer les blocs qui se répètent sur chaque page, comme l'en-tête du site et la navigation principale. La vérification recherche au moins l'un des éléments suivants : une région (landmark) `<main>` (ou `role="main"`), un lien d'évitement qui pointe vers le contenu principal, ou des titres qui marquent le début des sections. Elle n'en a trouvé aucun.

Sans eux, un utilisateur du clavier doit parcourir avec la touche Tab chaque élément du menu sur chaque page avant d'atteindre le contenu, et un utilisateur de lecteur d'écran n'a aucun moyen rapide d'aller là où la page commence vraiment.

La vérification automatique peut seulement confirmer que l'un de ces mécanismes existe. Elle ne peut pas dire si un lien d'évitement fonctionne réellement, si l'élément `<main>` entoure le bon contenu, ni si les titres sont placés de façon pertinente. Testez-les manuellement.

## Qui est concerné

- Les utilisateurs du clavier, qui peuvent avoir besoin de dizaines d'appuis de touche pour dépasser la navigation sur chaque page.
- Les utilisateurs de lecteur d'écran, qui s'appuient sur les régions et les titres pour se déplacer dans une page.
- Les personnes ayant un handicap moteur qui utilisent des contacteurs ou d'autres modes de saisie lents, pour qui chaque étape supplémentaire coûte cher.

## Comment corriger

1. Entourez le contenu principal de chaque page d'un unique élément `<main>`.
2. Utilisez `<header>`, `<nav>` et `<footer>` pour les autres zones, afin que les technologies d'assistance puissent les lister comme régions.
3. Ajoutez un lien « Aller au contenu principal » comme premier élément focalisable. Il peut rester masqué jusqu'à ce qu'il reçoive le focus, mais il doit alors devenir visible.
4. Faites pointer le lien d'évitement vers l'`id` du contenu principal, et vérifiez que le focus s'y déplace réellement quand on l'utilise.
5. Donnez un titre au contenu principal, généralement un `<h1>`, pour que la navigation par titres fonctionne aussi.

## Exemples

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Historique des commandes</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Aller au contenu principal</a>
  <header><nav aria-label="Principale">...</nav></header>
  <main id="main"><h1>Historique des commandes</h1>...</main>
</body>
```
