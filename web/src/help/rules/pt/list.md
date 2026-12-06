---
title: Colocar apenas itens de lista diretamente dentro das listas
criteria: 1.3.1
---

## O que significa

Um elemento `<ul>` ou `<ol>` tem um filho direto que não é um `<li>`. As listas só podem conter elementos `<li>`, além dos elementos não apresentados `<script>` e `<template>`. Qualquer outra coisa, como um `<div>`, um `<p>`, texto simples ou um `<li>` cuja função foi alterada com ARIA, quebra a estrutura.

Os leitores de ecrã anunciam uma lista com o seu número de itens ("lista, 5 itens") e permitem passar de item em item. Quando a estrutura está quebrada, a contagem pode estar errada, algum conteúdo pode ser ignorado ou lido fora da lista, e a navegação entre itens deixa de funcionar como esperado.

A verificação olha apenas para o código. Não consegue saber se o conteúdo deveria ser uma lista, pelo que uma pessoa deve confirmar que a estrutura da lista corresponde ao que é mostrado.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que dependem dos anúncios de lista e da contagem de itens para compreender grupos de conteúdo relacionado.
- Os utilizadores de linhas braille, para quem a estrutura da lista determina a forma como o conteúdo é apresentado.
- As pessoas que utilizam modos de leitura ou folhas de estilos próprias, que dependem de um código correto.

## Como corrigir

1. Certifique-se de que cada filho direto de `<ul>` e `<ol>` é um `<li>`.
2. Coloque os elementos envolventes, como `<div>`, dentro do `<li>` em vez de à sua volta.
3. Se um cabeçalho ou uma nota pertencer à lista como um todo, coloque-o antes da lista e não dentro dela.
4. Não altere a função de um `<li>` ou da própria lista com `role="presentation"` ou outra função, a menos que retire o significado de lista de propósito.
5. Se uma framework inserir elementos envolventes à volta de cada item, configure-a para apresentar o `<li>` diretamente ou para colocar o elemento envolvente dentro do item.
6. Se o conteúdo não for realmente uma lista, utilize outros elementos em vez de o forçar a sê-lo.

## Exemplos

```html incorrect
<ul>
  <h3>Horário de funcionamento</h3>
  <div><li>De segunda a sexta: 9:00 às 18:00</li></div>
  <li>Sábado: 10:00 às 14:00</li>
</ul>
```

```html correct
<h3>Horário de funcionamento</h3>
<ul>
  <li>De segunda a sexta: 9:00 às 18:00</li>
  <li>Sábado: 10:00 às 14:00</li>
</ul>
```
