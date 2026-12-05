---
title: Fournir des sous-titres pour les vidéos
criteria: 1.2.2
---

## Ce que cela signifie

Un élément `<video>` n'a pas d'élément `<track>` avec `kind="captions"`. Si la vidéo contient de la parole ou des sons importants, les personnes qui ne peuvent pas entendre l'audio n'ont aucun moyen de la suivre.

Les sous-titres affichent les paroles sous forme de texte, en synchronisation avec la vidéo, et signalent aussi les sons qui comptent, comme la musique, des rires ou une sonnette. Des sous-titres qui ne font que traduire les dialogues ne sont pas la même chose, car ils supposent que le spectateur entend les autres sons.

## Qui est concerné

- Les personnes sourdes et malentendantes.
- Les personnes qui regardent sans le son, par exemple dans une bibliothèque, dans les transports en commun ou avec un haut-parleur en panne.
- Les personnes qui ne maîtrisent pas bien la langue parlée, ou qui comprennent mieux en lisant.
- Les personnes ayant certains troubles cognitifs ou de l'attention, à qui il est utile de voir et d'entendre les mots.

## Comment corriger

1. Créez un fichier de sous-titres, généralement au format WebVTT, qui couvre toutes les paroles, les changements de locuteur et les sons importants.
2. Ajoutez-le à la vidéo avec `<track kind="captions" src="…" srclang="…" label="…">`. Ajoutez `default` si les sous-titres doivent être activés dès le départ.
3. Comparez les sous-titres avec l'audio : les sous-titres automatiques contiennent souvent des erreurs et doivent être corrigés.
4. Si la vidéo n'a pas d'audio, ou aucun son significatif, les sous-titres ne sont pas nécessaires ; indiquez qu'elle est muette ou qu'elle n'a pas de son.
5. Si la vidéo est elle-même une alternative média à un texte déjà présent sur la page, et qu'elle est clairement présentée comme telle, les sous-titres ne sont pas exigés.

La vérification ne cherche qu'une piste de sous-titres. Elle ne peut pas dire si les sous-titres sont exacts, complets ou synchronisés, et elle ne voit pas les sous-titres incrustés dans l'image. Une personne doit les examiner.

## Exemples

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.fr.vtt" srclang="fr" label="Français" default>
</video>
```
