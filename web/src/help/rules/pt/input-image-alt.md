---
title: Dar aos botões de imagem um texto alternativo que diga o que fazem
criteria: 1.1.1, 4.1.2
---

## O que significa

Um `<input type="image">` não tem alternativa textual. Este tipo de input é um botão de submissão desenhado com uma imagem, pelo que a imagem é a única etiqueta que tem. Sem um atributo `alt` (ou um `aria-label` ou `aria-labelledby`), as tecnologias de apoio não têm nada para anunciar além de "botão", ou leem o nome do ficheiro da imagem.

Como a imagem funciona como um botão, o seu texto alternativo deve descrever a ação, não a imagem. Um ícone de lupa deve ser anunciado como "Pesquisar", não como "Lupa".

A verificação consegue encontrar uma alternativa em falta ou vazia. Não consegue avaliar se o texto corresponde ao que o botão realmente faz, pelo que uma pessoa o deve rever.

## Quem é afetado

- As pessoas cegas e com baixa visão que utilizam um leitor de ecrã ou uma linha braille.
- Os utilizadores de controlo por voz, que precisam de um nome para dizer e ativar o botão.
- As pessoas que navegam com as imagens desativadas, ou cujas imagens não carregam, que veriam de outro modo um controlo vazio.
- As pessoas com incapacidades cognitivas, que beneficiam de uma palavra de ação clara.

## Como corrigir

1. Adicione um atributo `alt` a cada `<input type="image">`.
2. Escreva a ação que o botão executa: "Pesquisar", "Iniciar sessão", "Ir para o pagamento".
3. Se a imagem contiver texto, inclua esse texto no `alt`.
4. Não utilize `alt=""`. Ao contrário de uma imagem decorativa, um botão de imagem precisa sempre de um nome, porque é um controlo.
5. Considere utilizar um `<button type="submit">` com um `<img>` ou um SVG em linha no seu interior; é mais fácil de estilizar e de etiquetar.

## Exemplos

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Termos de pesquisa">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Termos de pesquisa">
  <input type="image" src="/icons/magnifier.svg" alt="Pesquisar">
</form>
```
