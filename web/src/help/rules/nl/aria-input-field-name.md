---
title: Geef eigen invoervelden een naam
criteria: 4.1.2
---

## Wat het betekent

Een element met een invoerrol heeft geen toegankelijke naam. Het gaat om de rollen `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` en `textbox`. Dit zijn eigen velden, meestal gebouwd van `<div>`-elementen met script, dus ze kunnen geen `<label for>` gebruiken zoals native formulierelementen. Hun naam moet komen uit `aria-label`, `aria-labelledby` of `title`.

Een veld zonder naam wordt alleen met zijn rol aangekondigd, bijvoorbeeld "tekst bewerken" of "schuifregelaar". De gebruiker weet niet wat hij moet invullen of kiezen. Placeholdertekst of een kop in de buurt telt niet mee, tenzij die in de code met het veld is verbonden.

De controle vindt velden zonder enige naam. Ze kan niet beoordelen of een naam juist is of overeenkomt met het zichtbare label; dat moet een mens nakijken.

## Wie het treft

- Gebruikers van een schermlezer, die bij een veld komen zonder te weten waarvoor het dient.
- Gebruikers van spraakbesturing, die een veld meestal activeren door het zichtbare label uit te spreken; dat werkt alleen als het label ook de naam van het veld is.
- Mensen met een cognitieve beperking die hulpmiddelen gebruiken die labels voorlezen of formulieren vereenvoudigen.

## Hoe je het oplost

1. Overweeg een native element: `<input>`, `<select>` of `<textarea>` met een `<label>` dekt de meeste behoeften en brengt toetsenbordondersteuning mee.
2. Als je het eigen veld houdt, geef het dan een zichtbaar label en verbind het met `aria-labelledby`, dat naar de `id` van het label verwijst.
3. Als er geen ruimte is voor een zichtbaar label, gebruik dan `aria-label`, maar zorg dat het doel ook voor ziende gebruikers duidelijk blijft, bijvoorbeeld via een pictogram en de tooltip ervan.
4. Laat de naam overeenkomen met de zichtbare labeltekst, of er ten minste mee beginnen, zodat spraakopdrachten werken.
5. Vertrouw niet alleen op `aria-placeholder` of placeholdertekst; dat is een hint, geen naam.

## Voorbeelden

```html incorrect
<p>Opmerkingen voor de bezorging</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Opmerkingen voor de bezorging</p>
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
