---
title: Indicar el idioma de la página en el elemento html
criteria: 3.1.1
---

## Qué significa

El elemento `<html>` no tiene atributo `lang`, o está vacío. Sin él, los navegadores y la tecnología de apoyo tienen que adivinar en qué idioma está escrita la página. Los lectores de pantalla suelen recurrir a la voz predeterminada del usuario, así que una página en alemán puede leerse en voz alta con las reglas de pronunciación del inglés y resultar difícil o imposible de entender.

El ajuste de idioma también influye en otras cosas: qué diccionarios de separación silábica y de ortografía se aplican, cómo tratan la página las herramientas de traducción y qué glifos de la fuente se eligen para algunos sistemas de escritura.

La comprobación solo confirma que hay un valor de `lang`. No puede saber si el valor coincide con el idioma en el que está escrito realmente el texto; debe confirmarlo una persona que conozca el contenido.

## A quién afecta

- Los usuarios de lector de pantalla, que necesitan la voz y las reglas de pronunciación correctas para entender el texto.
- Las personas que usan herramientas de conversión de texto a voz o de lectura en voz alta como apoyo a la lectura, entre ellas muchas personas con dislexia.
- Las personas que dependen de la traducción automática, que funciona mejor cuando se conoce el idioma de origen.
- Los usuarios de línea braille, ya que las tablas de traducción a braille dependen del idioma.

## Cómo corregirlo

1. Añada al elemento `<html>` un atributo `lang` con el idioma principal de la página, como `lang="en"`, `lang="tr"` o `lang="de"`.
2. Use una etiqueta de idioma válida. La subetiqueta de región es opcional (`en-GB`, `pt-BR`); añádala solo cuando importe la variante regional.
3. En un sitio que ofrece varios idiomas, establezca el valor en cada página a partir de la misma fuente que elige el idioma del contenido, para que nunca se desincronicen.
4. Para los fragmentos en otro idioma dentro de la página, añada `lang` al elemento que los envuelve, por ejemplo `<blockquote lang="fr">`.
5. Asegúrese de que las aplicaciones de una sola página actualizan el atributo cuando el usuario cambia de idioma sin recargar la página.

## Ejemplos

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Horario de apertura</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="es">
  <head><title>Horario de apertura</title></head>
  <body>...</body>
</html>
```
