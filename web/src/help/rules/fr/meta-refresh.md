---
title: Ne pas recharger ni rediriger la page après un délai
criteria: 2.2.1
---

## Ce que cela signifie

La page contient un élément `<meta http-equiv="refresh">` avec un délai. Après ce nombre de secondes, le navigateur recharge la page ou envoie l'utilisateur vers une autre adresse, et l'utilisateur n'a aucun moyen de l'arrêter, de le ralentir ou de demander plus de temps.

Un changement minuté de ce type peut retirer la page à quelqu'un qui est encore en train de lire ou de remplir un formulaire. Sa position dans la page est perdue, et ce qu'il a saisi peut avoir disparu. Une redirection avec un délai de zéro n'est pas signalée, car elle a lieu avant que l'utilisateur commence à se servir de la page. Les délais de 20 heures ou plus sont aussi ignorés, car la limite de temps est assez longue pour ne gêner personne.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui sont renvoyés en haut de la page et doivent recommencer l'écoute.
- Les personnes qui lisent lentement ou ont besoin de plus de temps, comme les personnes ayant un handicap cognitif ou des troubles de l'apprentissage.
- Les personnes ayant un handicap moteur, à qui il faut parfois plus de temps pour terminer un formulaire ou atteindre un lien.
- Toute personne interrompue en pleine tâche qui revient et trouve une page modifiée.

## Comment corriger

1. Supprimez l'élément `<meta http-equiv="refresh">`.
2. Si la page a été déplacée, utilisez une redirection côté serveur (une réponse HTTP 301 ou 302) plutôt qu'une redirection minutée.
3. Si le contenu doit être mis à jour, ne mettez à jour par script que la partie qui a changé, et annoncez le changement de façon discrète plutôt que de recharger toute la page.
4. Si un rechargement est vraiment nécessaire, donnez à l'utilisateur un composant visible pour recharger, ou permettez-lui de désactiver l'actualisation automatique, de la prolonger ou de choisir un intervalle plus long avant qu'elle commence.
5. Si vous affichez un avis « vous allez être redirigé », donnez aussi un lien que l'utilisateur peut suivre quand il est prêt.

La vérification n'examine que l'élément `<meta>`. Les minuteries lancées par des scripts ne sont pas trouvées ; vérifiez-les donc manuellement.

## Exemples

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Résultats en direct</title>
</head>
```

```html correct
<head>
  <title>Résultats en direct</title>
</head>
<body>
  <button type="button" id="refresh-scores">Actualiser les résultats</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Cette page a été déplacée. <a href="/new-location">Aller à la nouvelle page</a>.</p>
```
