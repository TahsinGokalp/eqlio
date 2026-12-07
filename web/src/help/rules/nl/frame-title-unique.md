---
title: Geef elk frame een titel die het van de andere onderscheidt
criteria: 4.1.2
---

## Wat het betekent

Twee of meer `<iframe>`- of `<frame>`-elementen op de pagina hebben dezelfde toegankelijke naam, meestal hetzelfde `title`-attribuut. Schermlezers kunnen alle frames op een pagina opsommen en mensen er direct naartoe laten springen. Als meerdere items in die lijst hetzelfde luiden, bijvoorbeeld drie keer "Ingesloten content", moet iemand elk frame openen om te weten wat erin staat.

De naam van een frame werkt als een bordje op een deur. Het helpt alleen als de bordjes op verschillende deuren verschillen. De controle vergelijkt namen en markeert exacte dubbelingen. Ze kan niet beoordelen of twee verschillende namen nog steeds te vaag zijn om ze uit elkaar te houden, zoals "Video" en "Videospeler"; daar is het oordeel van een mens voor nodig.

Als twee frames echt dezelfde content laden, kan dezelfde naam juist zijn. Vraag je in dat geval af of beide frames wel op de pagina moeten staan.

## Wie het treft

- Gebruikers van een schermlezer die door een lijst met frames bladeren of van frame naar frame gaan.
- Gebruikers van spraakbesturing, die misschien de naam van een frame uitspreken om de focus ernaartoe te verplaatsen.
- Mensen met een cognitieve beperking, die baat hebben bij duidelijke, onderscheidende labels voor elk deel van een pagina.

## Hoe je het oplost

1. Zoek de frames met dezelfde naam en ga na wat elk frame echt bevat.
2. Herschrijf elke `title` zodat die dat ene frame beschrijft: "Kaart van ons kantoor in Berlijn" en "Kaart van ons kantoor in München" in plaats van twee keer "Kaart".
3. Houd titels kort en zet het onderscheidende woord vooraan, zodat mensen het verschil snel horen.
4. Als de frames uit een template worden gegenereerd, geef dan het specifieke onderwerp door aan de template in plaats van een vaste tekst.
5. Als er ook een `aria-label` of `aria-labelledby` is, bedenk dan dat die voorgaat op `title`; maak ook die naam uniek.

## Voorbeelden

```html incorrect
<iframe src="https://video.example/v/123" title="Video"></iframe>
<iframe src="https://video.example/v/456" title="Video"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Video: je account instellen"></iframe>
<iframe src="https://video.example/v/456" title="Video: je team uitnodigen"></iframe>
```
