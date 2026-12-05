---
title: Donner un nom aux champs de saisie personnalisés
criteria: 4.1.2
---

## Ce que cela signifie

Un élément ayant un rôle de champ de saisie n'a pas de nom accessible. Les rôles concernés sont `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` et `textbox`. Ce sont des champs personnalisés, généralement construits à partir d'éléments `<div>` et de script : ils ne peuvent donc pas utiliser un `<label for>` comme les champs de formulaire natifs. Leur nom doit venir de `aria-label`, de `aria-labelledby` ou de `title`.

Un champ sans nom n'est annoncé que par son rôle, par exemple « zone de texte modifiable » ou « curseur ». L'utilisateur ne peut pas savoir quoi saisir ou choisir. Un texte indicatif (placeholder) ou un titre voisin ne compte pas, sauf s'il est relié au champ dans le code.

La vérification trouve les champs sans aucun nom. Elle ne peut pas dire si un nom est exact ou correspond à l'étiquette visible : cela doit être examiné par une personne.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui arrivent sur un champ sans savoir à quoi il sert.
- Les utilisateurs de commande vocale, qui activent généralement un champ en prononçant son étiquette visible ; cela ne fonctionne que si l'étiquette est aussi le nom du champ.
- Les personnes ayant un handicap cognitif qui utilisent des outils lisant les étiquettes à voix haute ou simplifiant les formulaires.

## Comment corriger

1. Envisagez plutôt un élément natif : `<input>`, `<select>` ou `<textarea>` avec un `<label>` couvrent la plupart des besoins et apportent la prise en charge du clavier.
2. Si vous conservez le champ personnalisé, donnez-lui une étiquette visible et reliez-la avec `aria-labelledby`, qui pointe vers l'`id` de l'étiquette.
3. S'il n'y a pas de place pour une étiquette visible, utilisez `aria-label`, mais assurez-vous que la fonction du champ reste claire pour les utilisateurs voyants, par exemple grâce à une icône et son infobulle.
4. Faites correspondre le nom au texte de l'étiquette visible, ou faites-le au moins commencer par ce texte, pour que les commandes vocales fonctionnent.
5. Ne vous fiez pas uniquement à `aria-placeholder` ou à un texte indicatif ; c'est une indication, pas un nom.

## Exemples

```html incorrect
<p>Instructions de livraison</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Instructions de livraison</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Volume"></div>
```
