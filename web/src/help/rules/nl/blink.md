---
title: Verwijder knipperende tekst die met het blink-element is gemaakt
criteria: 2.2.2
---

## Wat het betekent

De pagina gebruikt een `<blink>`-element. Dat was een niet-standaard manier om tekst aan en uit te laten knipperen, en het maakt geen deel uit van HTML. Moderne browsers animeren het niet meer, maar elke browser of elk hulpmiddel dat het nog wel doet, geeft gebruikers geen manier om het knipperen te stoppen.

WCAG vraagt dat alles wat automatisch langer dan vijf seconden knippert, scrolt of beweegt, naast andere content, kan worden gepauzeerd, gestopt of verborgen. `<blink>` biedt zo'n bediening niet. Zelfs waar het niet knippert, is het ongeldige markup die geen betekenis toevoegt en hulpmiddelen die de pagina verwerken in de war kan brengen.

De automatische controle vindt alleen het element. Ze kan niet zien of een CSS-animatie of script elders tekst op dezelfde manier laat knipperen; zoek daar zelf naar.

## Wie het treft

- Mensen met aandachts- of cognitieve beperkingen, die bewegende content afleidend vinden en zich misschien niet op de rest van de pagina kunnen concentreren.
- Slechtziende mensen en mensen met leesproblemen, die tekst die steeds verdwijnt niet kunnen lezen.
- Gebruikers van een schermvergroter, die hun plek kunnen kwijtraken als content verandert.
- Mensen die gevoelig zijn voor licht, voor wie knipperende content onaangenaam kan zijn.

## Hoe je het oplost

1. Verwijder het `<blink>`-element en zet de tekst in een passend element zoals `<strong>` of `<span>`.
2. Als je de aandacht ergens op wilt vestigen, gebruik dan statische nadruk: vet, een kleur met genoeg contrast, een pictogram of een kop.
3. Boots het effect niet na met een CSS-animatie of een script. Als beweging echt nodig is, stop die dan binnen vijf seconden of bied een zichtbare pauzeknop.
4. Respecteer de instelling `prefers-reduced-motion` voor elke animatie die je houdt.
5. Zorg dat de betekenis niet alleen van visuele nadruk afhangt; woorden zoals "Belangrijk:" helpen iedereen.

## Voorbeelden

```html incorrect
<p><blink>Uitverkoop eindigt vanavond!</blink></p>
```

```html correct
<p><strong>Uitverkoop eindigt vanavond!</strong></p>
```
