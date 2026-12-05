---
title: Ne pas placer un composant d'interface dans un autre
criteria: 4.1.2
---

## Ce que cela signifie

Un élément interactif, comme un bouton, contient un autre élément qui peut recevoir le focus clavier, comme un lien, un champ de formulaire ou un élément doté d'un `tabindex`. Certains rôles, dont `button`, `checkbox`, `tab`, `switch` et `img`, traitent leur contenu comme du texte simple. Les technologies d'assistance les lisent comme un seul tout : le composant intérieur leur est donc caché.

Il en résulte un arrêt de focus qu'un lecteur d'écran annonce sans nom ou avec un nom déroutant, ou un composant qui ne peut pas du tout être atteint ni utilisé. Un clic peut aussi déclencher les deux composants à la fois, si bien que le résultat est difficile à prévoir.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui peuvent entendre un composant sans nom ou ne pas entendre du tout le composant intérieur.
- Les utilisateurs du clavier, qui rencontrent des arrêts de tabulation superflus ou inattendus.
- Les utilisateurs de la commande vocale, qui ne peuvent pas désigner le composant intérieur par son nom.
- Les personnes qui utilisent des contacteurs, qui doivent passer par chaque arrêt de focus.

## Comment corriger

1. Repérez le composant extérieur et l'élément focalisable qu'il contient.
2. Sortez le composant intérieur pour que les deux soient côte à côte, chacun avec son propre nom.
3. Si toute la zone doit agir comme un seul composant, gardez un seul composant et transformez l'élément intérieur en contenu simple (par exemple, remplacez un lien imbriqué par du texte).
4. Si l'élément intérieur doit seulement être cliquable à la souris, retirez son `tabindex` et gérez le clic sur le composant extérieur.
5. Pour une carte qui est un lien mais qui contient aussi des boutons, ne faites un lien que du titre et placez les autres composants à côté.

La vérification trouve l'imbrication dans le balisage. Une personne doit encore décider lequel des deux composants la conception exige réellement.

## Exemples

```html incorrect
<button type="button">
  Télécharger le rapport
  <a href="/help/reports">Qu'est-ce que c'est ?</a>
</button>
```

```html correct
<button type="button">Télécharger le rapport</button>
<a href="/help/reports">Qu'est-ce que c'est ?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Accepter les <a href="/terms">conditions</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Accepter les conditions</label>
<a href="/terms">Lire les conditions</a>
```
