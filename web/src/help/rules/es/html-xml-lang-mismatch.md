---
title: Hacer que lang y xml:lang indiquen el mismo idioma
criteria: 3.1.1
---

## Qué significa

El elemento `<html>` tiene un atributo `lang` y un atributo `xml:lang`, y estos indican idiomas base distintos, por ejemplo `lang="en"` y `xml:lang="fr"`. El atributo `xml:lang` es un resto de XHTML. Algunas herramientas leen un atributo y otras leen el otro, así que una discrepancia hace que distintos programas puedan tratar la página como si estuviera en idiomas distintos.

Para un lector de pantalla, eso puede significar que la página se lea con la voz y la pronunciación equivocadas. Para una herramienta de traducción o un motor de búsqueda, puede significar que se suponga un idioma de origen incorrecto. El problema es la propia contradicción: no hay una forma fiable de saber qué valor prevalecerá.

La comprobación compara solo las subetiquetas del idioma principal. `lang="en-US"` con `xml:lang="en-GB"` no se señala, porque ambos son inglés. Una persona debe confirmar aún que el idioma acordado es aquel en el que está escrita la página.

## A quién afecta

- Los usuarios de lectores de pantalla, que pueden oír el texto con las reglas de otro idioma.
- Las personas que usan herramientas de texto a voz o de lectura en voz alta.
- Los usuarios de líneas braille, ya que la salida en braille depende del idioma.
- Las personas que dependen de la traducción automática.

## Cómo corregirlo

1. Decida en qué idioma está escrita realmente la página.
2. Asigne ese idioma a los dos atributos, o simplemente elimine `xml:lang`. Las páginas que se sirven como HTML normal no lo necesitan.
3. Si la página se sirve como XHTML (`application/xhtml+xml`), mantenga los dos atributos y deles el mismo valor.
4. Averigüe de dónde vienen los dos valores. A menudo uno está escrito de forma fija en una plantilla mientras que el otro sigue la configuración de idioma del sitio; haga que ambos sigan la misma configuración.
5. Revise otros elementos de la página que tengan los dos atributos, ya que la misma discrepancia puede aparecer en ellos.

## Ejemplos

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
