---
title: Ne jamais recharger ni rediriger la page après un délai
criteria: 2.2.4, 3.2.5
---

## Ce que cela signifie

La page contient un élément `<meta http-equiv="refresh">` avec un délai. Après ce nombre de secondes, le navigateur recharge la page ou envoie l'utilisateur vers une autre adresse, sans que l'utilisateur l'ait demandé.

Le niveau A signale déjà un tel délai lorsqu'il est inférieur à 20 heures. Le niveau AAA n'admet aucune exception : les interruptions doivent dépendre de l'utilisateur (2.2.4 Interruptions), et la page ne doit changer qu'à la demande de l'utilisateur (3.2.5 Changement à la demande). Toute actualisation avec un délai est donc signalée ici, quelle que soit sa durée. Une redirection avec un délai de zéro ne l'est pas, car elle a lieu avant que l'utilisateur commence à se servir de la page.

Il s'agit d'une règle de niveau AAA. Les WCAG ne recommandent pas d'exiger le niveau AAA comme politique générale pour des sites entiers, et les résultats de cette règle ne modifient pas le score.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui sont renvoyés en haut de la page et doivent recommencer l'écoute.
- Les personnes qui lisent lentement ou ont besoin de plus de temps, comme les personnes ayant un handicap cognitif ou des troubles de l'apprentissage.
- Les personnes ayant un handicap moteur, à qui il faut parfois plus de temps pour terminer un formulaire ou atteindre un lien.
- Toute personne interrompue en pleine tâche qui revient et trouve une page modifiée.

## Comment corriger

1. Supprimez l'élément `<meta http-equiv="refresh">`.
2. Si la page a été déplacée, utilisez une redirection côté serveur (une réponse HTTP 301 ou 302) plutôt qu'une redirection minutée.
3. Si le contenu doit être mis à jour, donnez à l'utilisateur un composant visible pour le mettre à jour, ou ne mettez à jour que la partie qui a changé lorsque l'utilisateur active les mises à jour automatiques.

La vérification n'examine que l'élément `<meta>`. Les minuteries lancées par des scripts ne sont pas trouvées ; vérifiez-les donc manuellement.

## Exemples

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Menu du jour</title>
</head>
```

```html correct
<head>
  <title>Menu du jour</title>
</head>
<body>
  <button type="button" id="refresh-menu">Afficher le dernier menu</button>
</body>
```
