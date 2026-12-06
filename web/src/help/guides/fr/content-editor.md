---
title: L'accessibilité pour les rédacteurs de contenu
summary: Titres, alternatives textuelles, intitulés de liens, tableaux, langage clair, et publication de documents et de vidéos.
---

Un gabarit accessible peut tout de même être rempli de contenus qui excluent des personnes : une image sans alternative textuelle, un lien « cliquez ici », un tableau construit avec des espaces, une vidéo sans sous-titres. Les rédacteurs en décident chaque jour, le plus souvent dans l'éditeur d'un système de gestion de contenu plutôt que dans le code. Ce guide présente ce qu'il faut vérifier avant de publier. Les exemples montrent le HTML que produit votre éditeur ; dans la plupart des éditeurs, les mêmes choix se font avec des boutons et des champs. Chaque section renvoie aux règles qui le vérifient et aux critères de succès sur lesquels elles reposent.

## Structurer la page avec un titre de page et des titres

Les utilisateurs de lecteurs d'écran passent d'un titre à l'autre pour s'orienter, comme les lecteurs voyants parcourent la page des yeux. Les titres n'aident que s'ils sont de vrais titres, et non du texte en gras, et si leurs niveaux reflètent la structure. Le titre de page, affiché dans l'onglet du navigateur, est la première chose annoncée.

- Donnez à chaque page un titre unique qui commence par ce qui lui est propre : « Horaires d'ouverture – Bibliothèque municipale ».
- Utilisez un seul titre de premier niveau pour le sujet de la page, puis des titres de deuxième niveau pour ses sections, sans sauter de niveau.
- Choisissez le niveau d'un titre selon sa place dans la structure, pas selon sa taille à l'écran.

```html incorrect
<title>Page</title>
<p><b>Horaires d'ouverture</b></p>
<h4>Jours fériés</h4>
```

```html correct
<title>Horaires d'ouverture – Bibliothèque municipale</title>
<h1>Horaires d'ouverture</h1>
<h2>Jours fériés</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Rédiger les alternatives textuelles des images

L'alternative textuelle remplace l'image pour les personnes qui ne peuvent pas la voir. Écrivez ce que l'image apporte au lecteur à cet endroit, en une phrase au plus ; la même photo peut demander un texte différent selon la page. Une image de décoration reçoit une alternative vide, pour que les lecteurs d'écran l'ignorent.

- Ne commencez pas par « Image de » ; les lecteurs d'écran annoncent déjà qu'il s'agit d'une image.
- Pour une image qui est un lien, indiquez la destination du lien.
- Pour un graphique ou une infographie, donnez une alternative courte et placez l'information complète dans le texte ou dans un tableau à côté.
- Ne mettez pas de texte dans les images ; si vous ne pouvez pas l'éviter, reprenez-le en entier dans l'alternative.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="Les douze membres de l'équipe d'assistance devant les nouveaux locaux">
<img src="sales-chart.png" alt="Les ventes ont augmenté chaque trimestre en 2026 ; les chiffres figurent dans le tableau ci-dessous.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Faire dire au lien où il mène

Beaucoup de personnes parcourent les liens d'une page sous forme de liste, sans le texte qui les entoure. « Cliquez ici », « En savoir plus » et les adresses brutes se ressemblent tous dans cette liste. L'intitulé du lien, seul ou avec sa phrase, doit dire où mène le lien.

- Placez dans le lien les mots qui disent ce qu'est la cible.
- Indiquez le format et la taille d'un fichier à télécharger : « Rapport annuel (PDF, 2 Mo) ».
- Donnez le même intitulé aux liens vers la même cible, et des intitulés différents aux liens vers des cibles différentes.

```html incorrect
<p>Notre rapport annuel est disponible. <a href="/report.pdf">Cliquez ici</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Téléchargez le <a href="/report.pdf">rapport annuel 2026 (PDF, 2 Mo)</a>.</p>
<a href="https://example.com/a/b?id=4031">Formulaire de demande de carte de bibliothèque</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Réserver les tableaux aux données, avec des cellules d'en-tête

Un lecteur d'écran lit un tableau de données cellule par cellule et annonce l'en-tête de chaque colonne et de chaque ligne, à condition que le tableau ait de vraies cellules d'en-tête. N'utilisez les tableaux que pour des données, jamais pour placer des textes côte à côte, et gardez-les simples.

- Balisez la première ligne, et la première colonne si elle nomme les lignes, comme cellules d'en-tête.
- Donnez au tableau un titre de tableau, ou placez juste avant lui un titre qui dit ce qu'il présente.
- Évitez les cellules fusionnées et les lignes vides servant d'espacement ; découpez un tableau complexe en plusieurs tableaux simples.

```html incorrect
<table>
  <tr><td><b>Jour</b></td><td><b>Horaires</b></td></tr>
  <tr><td>Lundi</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Horaires d'ouverture</caption>
  <tr><th scope="col">Jour</th><th scope="col">Horaires</th></tr>
  <tr><th scope="row">Lundi</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Écrire clairement et indiquer la langue

Un texte clair aide tout le monde, et certaines personnes plus que d'autres : les personnes ayant un handicap cognitif ou des troubles de l'apprentissage, celles qui lisent dans une langue seconde, celles qui sont pressées. Les lecteurs d'écran ont aussi besoin de connaître la langue du texte pour le prononcer correctement.

- Placez l'information la plus importante en premier ; utilisez des phrases courtes et des mots courants.
- Expliquez les abréviations et les termes techniques la première fois que vous les employez.
- Découpez les textes longs avec des titres et des listes.
- Lorsqu'un passage est dans une autre langue que la page, indiquez sa langue ; la plupart des éditeurs proposent un réglage pour cela.

```html incorrect
<p>Les demandes doivent être déposées postérieurement à la réception, par le SAU, des pièces justificatives requises.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Envoyez votre demande une fois que l'accueil vous a envoyé les formulaires.</p>
<p>Notre devise : <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Publier documents et vidéos avec soin

Un PDF ou une vidéo fait partie de la page et demande le même soin. Un PDF numérisé n'est qu'une image de texte ; une vidéo sans sous-titres exclut tous ceux qui ne peuvent pas l'entendre.

- Préférez une page web à un document. Lorsque vous publiez un PDF, exportez-le en PDF balisé à partir d'une source qui a des titres, un titre de document, une langue et des alternatives textuelles.
- Donnez à chaque vidéo parlée des sous-titres relus, pas seulement générés automatiquement, et une transcription pour l'audio.
- Décrivez dans la vidéo, ou dans une audiodescription, ce qui est montré sans être dit.
- Ne laissez pas un son ou une vidéo démarrer seul avec le son.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.fr.vtt" srclang="fr" label="Français">
</video>
<p><a href="welcome-transcript.html">Transcription de la vidéo de bienvenue</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
