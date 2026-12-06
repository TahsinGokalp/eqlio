---
title: N'utiliser que des valeurs autorisées dans les attributs ARIA
criteria: 4.1.2
---

## Ce que cela signifie

Un attribut ARIA de cet élément a une valeur que la spécification ARIA n'autorise pas. Chaque attribut ARIA attend un type de valeur particulier : `true` ou `false`, un mot d'une liste fixe, un nombre, ou l'`id` d'un autre élément. Quand la valeur ne convient pas, les navigateurs peuvent ignorer l'attribut ou revenir à une valeur par défaut, si bien que les technologies d'assistance reçoivent des informations erronées ou manquantes.

Les causes typiques sont une faute de frappe (`aria-expanded="ture"`), un mot issu de la mauvaise liste (`aria-live="on"`) ou une référence à un `id` absent de la page (`aria-controls="menu-1"` alors que le menu a un autre `id`).

La vérification automatique peut comparer une valeur à ce que la spécification autorise et rechercher les valeurs `id` référencées. Elle ne peut pas dire si une valeur valide correspond à ce que fait réellement le composant d'interface, comme `aria-expanded="false"` sur un menu ouvert ; testez cela avec une technologie d'assistance.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui peuvent entendre un état erroné, comme un menu replié annoncé comme déplié, ou aucun état.
- Les utilisateurs d'afficheur braille et d'autres technologies d'assistance qui lisent les mêmes propriétés.
- Les utilisateurs de commande vocale, lorsqu'une référence rompue supprime le nom qu'ils prononceraient.

## Comment corriger

1. Comparez l'attribut signalé aux valeurs autorisées pour lui. Les états booléens prennent `true` ou `false` ; les attributs à jetons comme `aria-live` ne prennent que les mots listés (`off`, `polite`, `assertive`).
2. Corrigez l'orthographe et la casse. Les valeurs s'écrivent en minuscules.
3. Pour les attributs qui pointent vers d'autres éléments (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`), assurez-vous que chaque `id` listé existe dans la page. Séparez plusieurs valeurs `id` par des espaces, pas par des virgules.
4. Si la valeur est définie par un script, assurez-vous que le script n'écrit jamais une chaîne vide, `undefined` ou `null`.
5. Supprimez entièrement un attribut ARIA plutôt que de le laisser avec une valeur provisoire.

## Exemples

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 articles dans le panier</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 articles dans le panier</div>
```
