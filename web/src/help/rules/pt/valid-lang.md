---
title: Utilizar códigos de idioma válidos nas partes da página
criteria: 3.1.2
---

## O que significa

Um elemento dentro da página tem um atributo `lang` cujo valor não é um código de idioma reconhecido, como `lang="english"`, `lang="fr_FR"` ou um código inventado. O atributo `lang` indica aos programas em que idioma está uma passagem.

Os leitores de ecrã utilizam-no para mudar para a voz e a pronúncia certas. Com um código inválido, continuam a ler no idioma principal da página, pelo que uma citação em francês lida com as regras do português pode ser difícil ou impossível de compreender. Os navegadores também utilizam o idioma para a hifenização, a verificação ortográfica e a tradução.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que ouvem as passagens noutro idioma mal pronunciadas.
- Os utilizadores de braille, cuja linha braille pode utilizar as regras de abreviatura erradas.
- As pessoas que utilizam ferramentas de tradução ou funcionalidades de síntese de voz.
- As pessoas que dependem de uma hifenização e de uma escolha de tipo de letra corretas para a legibilidade.

## Como corrigir

1. Substitua o valor por uma etiqueta de idioma válida: um código de idioma de duas ou três letras, como `fr`, `de` ou `tr`.
2. Se precisar de uma região, acrescente-a depois de um hífen, como `en-GB` ou `pt-BR`. Utilize um hífen, não um traço de sublinhado.
3. Remova os atributos `lang` vazios ou sem significado, em vez de tentar adivinhar.
4. Marque apenas as passagens que estão realmente noutro idioma. Os nomes e as palavras que foram adotados no idioma principal normalmente não precisam do seu próprio `lang`.
5. Certifique-se de que o elemento `<html>` também tem um `lang` válido; isso é verificado por outra regra.

A verificação confirma que o código é válido. Não consegue saber se corresponde ao idioma real do texto, pelo que uma pessoa o deve verificar.

## Exemplos

```html incorrect
<p>Como se diz em Paris, <span lang="french">c'est la vie</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>Como se diz em Paris, <span lang="fr">c'est la vie</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
