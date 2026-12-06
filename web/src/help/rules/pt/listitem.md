---
title: Colocar os itens de lista dentro de uma lista
criteria: 1.3.1
---

## O que significa

Um elemento `<li>` não está dentro de um elemento `<ul>`, `<ol>` ou `<menu>` (nem de um elemento com `role="list"`). Um item de lista só tem significado como parte de uma lista. Sozinho, os navegadores podem continuar a desenhar uma marca, mas as tecnologias de apoio não sabem a que lista pertence, quantos itens existem, nem onde a lista começa e acaba.

Isto acontece muitas vezes quando os itens de lista estão divididos por vários componentes, quando um `<div>` envolvente substitui o elemento de lista, ou quando a função da lista pai é alterada com ARIA, por exemplo `<ul role="navigation">`.

A verificação confirma o elemento pai. Não consegue saber se um conjunto de itens está agrupado da forma que o design visual sugere, pelo que uma pessoa deve observar a forma como os itens são apresentados.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que de outro modo ouviriam "lista, 4 itens" e poderiam passar de item em item.
- Os utilizadores de linhas braille, cuja saída depende da estrutura da lista.
- As pessoas que utilizam modos de leitura ou folhas de estilos próprias, que dependem de um código correto para dispor o conteúdo.

## Como corrigir

1. Envolva os elementos `<li>` num `<ul>` (para itens sem ordem) ou num `<ol>` (quando a ordem importa).
2. Se um componente apresentar elementos `<li>` individuais, certifique-se de que o componente pai apresenta o elemento de lista à sua volta.
3. Não substitua a função da lista pai. Se precisar de um marco (landmark) de navegação, envolva a lista num elemento `<nav>` em vez de dar à lista `role="navigation"`.
4. Se o item não fizer de todo parte de uma lista, substitua o `<li>` por um elemento mais adequado, como um `<p>` ou um `<div>`.
5. Se remover as marcas da lista com CSS, mantenha o código da lista; alguns navegadores retiram a semântica de lista quando `list-style: none` está definido, pelo que adicionar `role="list"` ao `<ul>` pode ajudar.

## Exemplos

```html incorrect
<div class="menu">
  <li><a href="/">Início</a></li>
  <li><a href="/contact">Contacto</a></li>
</div>
```

```html correct
<nav aria-label="Principal">
  <ul class="menu">
    <li><a href="/">Início</a></li>
    <li><a href="/contact">Contacto</a></li>
  </ul>
</nav>
```
