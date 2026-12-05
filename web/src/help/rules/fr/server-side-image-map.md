---
title: Remplacer les images réactives côté serveur par de vrais liens
criteria: 2.1.1
---

## Ce que cela signifie

Une image placée dans un lien porte l'attribut `ismap`. C'est une image réactive côté serveur : lorsqu'on clique sur l'image, le navigateur envoie les coordonnées du clic au serveur, qui décide alors où aller.

Comme la destination dépend de l'endroit où arrive le pointeur de la souris, les zones de l'image ne peuvent être ni atteintes ni choisies au clavier. Les technologies d'assistance ne peuvent pas non plus lister les zones, car la page ne dit pas ce qu'elles sont ni où elles mènent.

## Qui est concerné

- Les utilisateurs du clavier, qui ne peuvent suivre le lien que dans son ensemble, sans choisir de zone.
- Les utilisateurs de lecteurs d'écran, qui ne savent pas que les zones existent.
- Les utilisateurs de la commande vocale et de contacteurs, qui ne peuvent pas pointer une position précise.
- Les personnes ayant des tremblements ou une motricité fine limitée, pour qui les petites zones cliquables sont difficiles à atteindre.

## Comment corriger

1. Supprimez l'attribut `ismap` et le lien qui en dépend.
2. Remplacez-les par une image réactive côté client : un élément `<map>` avec un `<area>` par zone, chacun avec un `href` et un `alt` qui nomme la destination. Reliez-le à l'image avec `usemap`.
3. Mieux encore, proposez les choix sous forme de liste de liens ordinaire à côté de l'image, ou construisez l'image à partir d'éléments liés séparés. Cela fonctionne sur tous les appareils.
4. Donnez à l'image elle-même une alternative textuelle qui décrit ce qu'elle montre.

La vérification trouve l'attribut `ismap`. Elle ne vérifie pas si les liens de remplacement couvrent toutes les destinations que proposait l'ancienne image ; comparez-les manuellement.

## Exemples

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Régions commerciales" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Régions commerciales" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Région Nord">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Région Sud">
</map>
```
