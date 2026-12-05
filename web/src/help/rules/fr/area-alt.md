---
title: Donner une alternative textuelle à chaque zone cliquable d'une image réactive
criteria: 2.4.4, 4.1.2
---

## Ce que cela signifie

Une image réactive découpe une image en plusieurs zones cliquables, chacune définie par un élément `<area>` doté d'un `href`. Au moins une de ces zones n'a aucun texte que les technologies d'assistance peuvent utiliser comme nom : elle n'a pas d'attribut `alt`, ou son `alt` est vide, et aucun `aria-label` ni `aria-labelledby` ne vient combler ce manque.

Chaque `<area>` se comporte comme un lien. Sans nom, un lecteur d'écran peut lire le nom du fichier ou l'URL, ou annoncer seulement « lien », et l'utilisateur ne peut pas savoir où il mène. Le `alt` de l'`<img>` parente ne nomme pas les zones ; chacune a besoin du sien.

La vérification peut trouver une zone sans aucun nom. Elle ne peut pas dire si le texte que vous avez écrit correspond vraiment à la zone qu'il décrit : relisez donc les alternatives en les comparant à l'image.

## Qui est concerné

- Les utilisateurs de lecteur d'écran et d'afficheur braille, qui entendent chaque zone comme un lien et s'appuient sur son nom pour choisir.
- Les utilisateurs de commande vocale, qui ont besoin d'un nom visible ou prononçable pour activer la bonne zone.
- Les personnes qui naviguent avec les images désactivées et qui ne voient parfois que le texte du lien à la place de l'image.

## Comment corriger

1. Repérez chaque `<area>` doté d'un `href` dans la `<map>`.
2. Donnez à chacun un `alt` qui indique où mène le lien ou ce qu'il fait, par exemple le nom de la zone ou de la page qu'il ouvre.
3. Rendez chaque nom suffisamment distinct pour différencier les zones lorsqu'elles sont listées hors contexte.
4. Conservez aussi le `alt` de l'`<img>` ; il doit décrire l'image dans son ensemble, par exemple « Plan des rayons du magasin ».
5. Si les zones ont des formes simples, envisagez de remplacer l'image réactive par des liens ordinaires placés sur l'image, ou par une simple liste de liens à côté. C'est souvent plus facile à mettre en forme et à faire fonctionner sur les petits écrans.
6. Un `<area>` sans `href` n'est pas un lien et n'est pas vérifié par cette règle.

## Exemples

```html incorrect
<img src="/images/floor-plan.png" alt="Plan du magasin" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Plan du magasin" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Rayon jardin">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Rayon cuisine">
</map>
```
