---
title: Dar uma alternativa textual a cada imagem
criteria: 1.1.1
---

## O que significa

Um elemento `<img>` não tem uma alternativa textual que as tecnologias de apoio possam ler: não tem atributo `alt`, nem `aria-label`, `aria-labelledby` ou `title`. Sem ela, um leitor de ecrã recorre ao nome do ficheiro, ou ignora a imagem e deixa uma lacuna que o utilizador não consegue ver.

Cada imagem exige uma decisão. Se transmite informação, a alternativa diz qual é essa informação. Se é apenas decoração, um `alt=""` vazio indica às tecnologias de apoio que a ignorem.

## Quem é afetado

- As pessoas cegas e com baixa visão que utilizam um leitor de ecrã ou uma linha braille.
- As pessoas que navegam com as imagens desativadas, ou com uma ligação lenta em que as imagens não carregam.
- Os utilizadores de controlo por voz, que precisam de um nome para dizer quando uma imagem é uma ligação ou um botão.

## Como corrigir

1. Adicione um atributo `alt` a cada `<img>`.
2. Para uma imagem informativa, descreva a sua finalidade numa frase curta, não o seu aspeto: "Logótipo da empresa" é menos útil do que o nome da empresa.
3. Para uma imagem dentro de uma ligação ou de um botão sem outro texto, descreva para onde a ligação leva ou o que o botão faz.
4. Para uma imagem puramente decorativa, utilize `alt=""` (sem espaço entre as aspas), ou passe-a para o CSS.
5. Não comece com "Imagem de" ou "Fotografia de"; os leitores de ecrã já anunciam que se trata de uma imagem.
6. Se um gráfico ou um diagrama precisar de mais do que uma frase, mantenha o `alt` curto e dê a descrição completa no texto ao lado.

## Exemplos

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Padaria Northwind">
<a href="/cart"><img src="/icons/cart.svg" alt="Carrinho de compras"></a>
<img src="/images/divider.png" alt="">
```
