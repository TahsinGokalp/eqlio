---
title: Donner un nom accessible à chaque onglet
criteria: 4.1.2
---

## Ce que cela signifie

Un élément avec `role="tab"` n'a pas de nom accessible. Un onglet est le composant d'interface qui permet de passer d'un panneau à l'autre dans un ensemble d'onglets : sans nom, un lecteur d'écran annonce seulement « onglet, 2 sur 4 » et l'utilisateur doit deviner ce que chacun ouvre.

Cela arrive généralement quand un onglet n'affiche qu'une icône, quand son texte est masqué aux technologies d'assistance, ou quand `aria-labelledby` pointe vers un `id` qui n'existe pas dans la page.

La vérification automatique peut détecter qu'un nom manque. Elle ne peut pas dire si un nom qu'elle trouve est clair : vérifiez donc que le nom de chaque onglet correspond au titre ou au contenu du panneau qu'il contrôle.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent chaque onglet annoncé sans étiquette et ne peuvent pas distinguer les panneaux.
- Les utilisateurs de commande vocale, qui ont besoin d'un nom visible et prononçable pour changer d'onglet.
- Les utilisateurs d'afficheur braille, qui reçoivent la même annonce vide sous forme de texte.

## Comment corriger

1. Placez un texte visible dans chaque élément avec `role="tab"`. C'est la correction la plus simple et la plus robuste, et elle aide aussi les utilisateurs voyants.
2. Si un onglet n'affiche qu'une icône, ajoutez un `aria-label` avec un nom court, ou incluez un texte masqué visuellement dans l'onglet. Marquez l'icône elle-même avec `aria-hidden="true"` pour qu'elle ne soit pas lue deux fois.
3. Si vous utilisez `aria-labelledby`, assurez-vous que chaque `id` listé existe et contient du texte.
4. Gardez des noms d'onglets courts et distincts. Deux onglets nommés « Détails » dans le même ensemble sont aussi déroutants que des onglets sans nom.
5. Assurez-vous que le texte visible et le nom accessible correspondent, ou au moins que le nom commence par les mots visibles, pour que les utilisateurs de commande vocale puissent dire ce qu'ils voient.
6. Profitez-en pour vérifier le reste du modèle d'onglets : les onglets se trouvent dans un élément avec `role="tablist"`, et chaque onglet pointe vers son panneau avec `aria-controls`.

## Exemples

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Aperçu"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Paramètres</button>
</div>
```
