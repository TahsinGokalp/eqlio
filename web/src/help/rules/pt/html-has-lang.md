---
title: Indicar o idioma da página no elemento html
criteria: 3.1.1
---

## O que significa

O elemento `<html>` não tem atributo `lang`, ou este está vazio. Sem ele, os navegadores e a tecnologia de apoio têm de adivinhar em que idioma a página está escrita. Os leitores de ecrã recorrem normalmente à voz predefinida do utilizador, pelo que uma página em alemão pode ser lida em voz alta com as regras de pronúncia do inglês e tornar-se difícil ou impossível de compreender.

A definição do idioma afeta também outras coisas: que dicionários de translineação e de verificação ortográfica se aplicam, como as ferramentas de tradução tratam a página, e que glifos de letra são escolhidos para alguns sistemas de escrita.

A verificação apenas confirma que existe um valor `lang`. Não consegue dizer se o valor corresponde ao idioma em que o texto está realmente escrito; uma pessoa que conheça o conteúdo deve confirmá-lo.

## A quem afeta

- Utilizadores de leitores de ecrã, que precisam da voz e das regras de pronúncia certas para compreender o texto.
- Pessoas que usam ferramentas de síntese de voz ou de leitura em voz alta como apoio à leitura, incluindo muitas pessoas com dislexia.
- Pessoas que dependem da tradução automática, que funciona melhor quando o idioma de origem é conhecido.
- Utilizadores de linhas braille, já que as tabelas de tradução para braille dependem do idioma.

## Como corrigir

1. Acrescente ao elemento `<html>` um atributo `lang` com o idioma principal da página, como `lang="pt"`, `lang="en"` ou `lang="de"`.
2. Use uma etiqueta de idioma válida. Uma subetiqueta de região é opcional (`pt-PT`, `pt-BR`); acrescente-a apenas quando a variante regional for relevante.
3. Num sítio que serve vários idiomas, defina o valor em cada página a partir da mesma fonte que escolhe o idioma do conteúdo, para que nunca fiquem dessincronizados.
4. Para passagens noutro idioma dentro da página, acrescente `lang` ao elemento que as envolve, por exemplo `<blockquote lang="fr">`.
5. Assegure que as aplicações de página única atualizam o atributo quando o utilizador muda de idioma sem recarregar a página.

## Exemplos

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Opening hours</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="en">
  <head><title>Opening hours</title></head>
  <body>...</body>
</html>
```
