---
title: Commencer la page par un lien d'évitement qui fonctionne
criteria: 2.4.1
---

## Ce que cela signifie

Un lien d'évitement permet aux utilisateurs du clavier de passer l'en-tête et la navigation qui se répètent sur chaque page et d'aller directement au contenu principal. C'est généralement le premier lien de la page, masqué jusqu'à ce qu'il reçoive le focus.

Pendant l'analyse, un vrai navigateur parcourt la page avec la touche Tab. La vérification signale un échec lorsque l'un des trois premiers arrêts de tabulation est un lien vers un endroit de la même page, mais que sa cible n'existe pas ou que le suivre ne déplace pas le focus jusqu'à elle. Elle signale la page à examiner lorsqu'aucun lien de ce type ne figure parmi les premiers arrêts et qu'au moins cinq arrêts précèdent le contenu principal, ou dix sur une page sans région (landmark) `<main>`.

Une page sans lien d'évitement peut tout de même permettre de contourner les blocs répétés grâce aux régions et aux titres, entre lesquels les utilisateurs de lecteurs d'écran peuvent naviguer. La vérification ne peut pas juger si cela suffit ; une personne décide donc pour les pages signalées à examiner.

## Qui est concerné

- Les utilisateurs du clavier, qui devraient sinon parcourir toute la navigation avec la touche Tab sur chaque page.
- Les personnes qui utilisent des contacteurs ou d'autres modes de saisie lents, pour qui chaque étape supplémentaire coûte cher.
- Les utilisateurs de loupe d'écran, qui peuvent ne pas voir où commence le contenu principal.

## Comment corriger

1. Faites d'un lien « Aller au contenu principal » le premier élément focalisable de la page.
2. Faites-le pointer vers l'`id` du contenu principal, par exemple `href="#main"` et `<main id="main">`.
3. Si suivre le lien ne déplace pas le focus dans tous les navigateurs, ajoutez `tabindex="-1"` à la cible.
4. Le lien peut être masqué jusqu'à ce qu'il reçoive le focus, mais il doit alors devenir visible.
5. Suivez le lien au clavier et vérifiez que l'appui suivant sur Tab mène au premier élément du contenu principal.

## Exemples

```html incorrect
<a href="#content" class="skip-link">Aller au contenu principal</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Aller au contenu principal</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
