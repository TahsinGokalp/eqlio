---
title: L'accessibilité pour les développeurs
summary: HTML sémantique, clavier, quand se passer d'ARIA, formulaires et gestion du focus.
---

La plupart des obstacles naissent dans le code, et la plupart peuvent y être évités. Le navigateur donne déjà aux éléments natifs un rôle, un nom, un comportement au clavier et le focus ; l'essentiel du travail consiste à ne pas les leur retirer. Ce guide présente les habitudes qui évitent les problèmes qu'Eqlio trouve le plus souvent. Chaque section renvoie aux règles qui les vérifient et aux critères de succès sur lesquels elles reposent.

## Partir de l'élément qui fait déjà le travail

Un `<button>` est atteint avec Tab, activé avec Entrée et Espace, et annoncé comme un bouton. Un `<div>` muni d'un gestionnaire de clic ne fait rien de tout cela tant que vous ne l'avez pas reconstruit à la main, et la version reconstruite est souvent incomplète. Utilisez `<a href>` pour aller quelque part et `<button>` pour faire quelque chose. Balisez les listes comme des listes, les titres comme des titres, et les régions de la page avec `<header>`, `<nav>`, `<main>` et `<footer>`.

- Donnez à chaque bouton et à chaque lien un nom dans son texte, ou dans `aria-label` s'il n'affiche qu'une icône.
- Ne placez pas un élément interactif dans un autre, comme un bouton dans un lien.
- Gardez `<li>` dans `<ul>` ou `<ol>`, et `<dt>` et `<dd>` dans `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Enregistrer</div>
<a href="/cart"><button>Panier</button></a>
```

```html correct
<button type="button" onclick="save()">Enregistrer</button>
<a href="/cart">Panier</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Tout rendre utilisable au clavier

Tout ce que fait la souris, le clavier doit le faire aussi, dans un ordre logique et sans rester bloqué. Les composants d'interface natifs le font d'office. Les composants personnalisés ont besoin de `tabindex="0"` pour être atteints, de gestionnaires pour Entrée, Espace et les flèches lorsque le modèle les prévoit, et d'un moyen d'en sortir avec Échap ou Tab.

- N'utilisez pas de `tabindex` positif ; il casse l'ordre de la page.
- Une zone défilante sans contenu focalisable a besoin de `tabindex="0"` pour que le clavier puisse la faire défiler.
- Testez vous-même : écartez la souris et parcourez la page avec Tab, Maj+Tab, Entrée, Espace et Échap.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menu</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menu</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Journal d'activité">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## N'utiliser ARIA que là où HTML ne suffit pas

ARIA change ce qu'annoncent les technologies d'assistance ; il n'ajoute aucun comportement. Un rôle ou un état erroné est pire que rien, car il promet ce que l'élément ne fait pas. La première règle d'ARIA est de ne pas l'utiliser lorsqu'un élément ou un attribut natif existe.

- N'ajoutez pas un rôle que l'élément a déjà, comme `role="button"` sur un `<button>`.
- N'utilisez que des rôles, attributs et valeurs qui existent, et seulement sur les éléments qui les acceptent.
- Ne masquez jamais un élément focalisable avec `aria-hidden="true"` ; les utilisateurs du clavier l'atteignent encore, mais les lecteurs d'écran n'annoncent rien.
- Lorsque vous utilisez un rôle, ajoutez tout ce qu'il exige, comme `aria-checked` sur `role="checkbox"`, et tenez les états à jour par script.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Recevoir les nouveautés</div>
<a href="/help" aria-hidden="true">Aide</a>
```

```html correct
<label><input type="checkbox" name="updates"> Recevoir les nouveautés</label>
<a href="/help">Aide</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Donner une étiquette à chaque champ de formulaire

Un champ a besoin d'une étiquette visible, liée à lui dans le code, pour que les lecteurs d'écran l'annoncent et qu'un clic sur l'étiquette place le focus dans le champ. Un texte indicatif (`placeholder`) n'est pas une étiquette : il disparaît dès que l'on tape. Regroupez les boutons radio et cases à cocher liés dans un `<fieldset>` avec un `<legend>`.

- Reliez l'étiquette avec `<label for>` ou en y englobant le champ.
- Placez les indications et les messages d'erreur à côté du champ et reliez-les avec `aria-describedby` ; ajoutez `aria-invalid="true"` sur un champ en erreur.
- Ajoutez `autocomplete` avec une valeur valide sur les champs qui concernent l'utilisateur, comme `email` ou `postal-code`.
- Dites par écrit ce qui ne va pas et comment le corriger ; une bordure rouge seule ne suffit pas.

```html incorrect
<input type="email" placeholder="E-mail">
<span class="error">Invalide</span>
```

```html correct
<label for="email">E-mail</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Saisissez une adresse e-mail, par exemple nom@example.com.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Gérer le focus quand la page change

Lorsqu'un script change ce qui est à l'écran, le focus clavier doit aller à un endroit logique. Sinon, les utilisateurs du clavier et des lecteurs d'écran restent sur un contenu qui a disparu, ou repartent du haut de la page.

- À l'ouverture d'une boîte de dialogue, placez le focus à l'intérieur, gardez-l'y tant qu'elle est ouverte et ramenez-le, à la fermeture, sur le composant qui l'a ouverte. L'élément natif `<dialog>` avec `showModal()` fait presque tout cela.
- Après un changement de page côté client, placez le focus sur le titre principal de la nouvelle page ou sur `<main>`, et mettez à jour le titre de page.
- Donnez à la page un lien d'évitement vers le contenu principal, comme premier élément focalisable.
- Ne laissez pas les en-têtes fixes, bandeaux ou boutons de discussion masquer l'élément qui a le focus.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Supprimer le projet ?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Annuler</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
