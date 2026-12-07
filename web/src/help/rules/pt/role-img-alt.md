---
title: Dar um nome aos elementos marcados como imagens
criteria: 1.1.1
---

## O que significa

Um elemento tem `role="img"`, mas não tem alternativa textual: não tem `aria-label`, nem `aria-labelledby`, nem `title`. A função indica às tecnologias de apoio que tratem o elemento e tudo o que está dentro dele como uma única imagem, pelo que qualquer texto ou elemento filho no seu interior fica oculto. Sem nome, um leitor de ecrã anuncia "imagem" e nada mais.

Isto acontece muitas vezes com ícones desenhados em CSS, imagens de fundo, classificações com estrelas, emojis e grupos de formas que, em conjunto, formam uma imagem.

## Quem é afetado

- As pessoas cegas e com baixa visão que utilizam um leitor de ecrã ou uma linha braille.
- Os utilizadores de controlo por voz, que precisam de um nome para se referirem à imagem.
- As pessoas que utilizam ferramentas que leem o conteúdo da página em voz alta.

## Como corrigir

1. Adicione `aria-label` com uma descrição curta do que a imagem transmite ao utilizador, como "Classificação de 4 em 5".
2. Se um texto visível na página já a descrever, utilize `aria-labelledby` com o `id` desse texto.
3. Se o elemento for decorativo, remova `role="img"` e oculte-o com `aria-hidden="true"` em vez de lhe dar um nome vazio.
4. Se o elemento for uma imagem real, considere utilizar um elemento `<img>` com `alt` em vez de uma função.
5. Evite depender apenas de `title`: não é mostrado aos utilizadores de teclado nem de ecrã tátil, e alguns leitores de ecrã ignoram-no.

A verificação consegue saber se existe um nome. Não consegue saber se o nome diz o que um utilizador que vê ficaria a saber pela imagem; uma pessoa tem de o verificar.

## Exemplos

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Classificação de 4 em 5"></div>
<span role="img" aria-label="Celebração">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
