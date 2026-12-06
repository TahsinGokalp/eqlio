---
title: Usar um código de idioma válido no elemento html
criteria: 3.1.1
---

## O que significa

O elemento `<html>` tem um atributo `lang`, mas o seu valor não é uma etiqueta de idioma reconhecível. As causas comuns são o nome completo do idioma (`lang="english"`), um código de país usado como se fosse um idioma (`lang="uk"` para inglês, que na verdade significa ucraniano), um traço de sublinhado em vez de um hífen (`lang="en_US"`), ou um valor provisório esquecido num modelo.

Os navegadores e os leitores de ecrã leem este valor para escolher uma voz, regras de pronúncia e dicionários. Se não o conseguirem interpretar, ignoram-no e recorrem a um valor predefinido, com o mesmo efeito que a falta do atributo. Um valor válido mas errado, como `uk`, é pior: o texto é lido com as regras de outro idioma.

A verificação confirma que a subetiqueta do idioma principal é um código conhecido. Não consegue dizer se esse código corresponde ao idioma do texto, por isso uma pessoa deve ainda confirmar que o conteúdo e o valor coincidem.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem a página com a voz ou o sotaque errados.
- Pessoas que usam ferramentas de leitura em voz alta como apoio à leitura.
- Utilizadores de braille, cuja saída braille depende das tabelas de idioma escolhidas.
- Pessoas que usam a tradução automática, que pode identificar mal o idioma de origem.

## Como corrigir

1. Substitua o valor por uma etiqueta de idioma válida. A primeira parte é um código de idioma de duas ou três letras: `en`, `tr`, `de`, `fr`, `ja`.
2. Se acrescentar uma região, separe-a com um hífen, não com um traço de sublinhado: `en-US`, `de-AT`, `pt-PT`.
3. Não use códigos de país em vez de códigos de idioma. Por exemplo, use `sv` para sueco (não `se`), `da` para dinamarquês (não `dk`) e `en` para inglês (não `uk` nem `gb`).
4. Se o valor vier de uma definição do servidor ou da framework, corrija-o na origem para que todas as páginas recebam a etiqueta corrigida.
5. Aplique as mesmas regras aos atributos `lang` de outros elementos dentro da página.

## Exemplos

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
