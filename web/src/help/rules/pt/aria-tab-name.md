---
title: Dar um nome acessível a cada separador
criteria: 4.1.2
---

## O que significa

Um elemento com `role="tab"` não tem nome acessível. Um separador é o controlo que se usa para alternar entre os painéis de um conjunto de separadores; quando não tem nome, um leitor de ecrã anuncia apenas "separador, 2 de 4" e o utilizador tem de adivinhar o que cada um abre.

Isto acontece normalmente quando um separador mostra apenas um ícone, quando o seu texto está oculto da tecnologia de apoio, ou quando `aria-labelledby` aponta para um `id` que não existe na página.

A verificação automática consegue dizer que falta um nome. Não consegue dizer se um nome encontrado é claro, por isso verifique se o nome de cada separador corresponde ao cabeçalho ou ao conteúdo do painel que controla.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem cada separador anunciado sem etiqueta e não conseguem distinguir os painéis.
- Utilizadores de controlo por voz, que precisam de um nome visível e falado para dizer quando querem mudar de separador.
- Pessoas que usam linhas braille, que recebem o mesmo anúncio vazio em forma de texto.

## Como corrigir

1. Coloque texto visível dentro de cada elemento com `role="tab"`. É a correção mais simples e mais robusta, e ajuda também quem vê.
2. Se um separador mostrar apenas um ícone, acrescente `aria-label` com um nome curto, ou inclua texto visualmente oculto dentro do separador. Marque o próprio ícone com `aria-hidden="true"` para não ser lido duas vezes.
3. Se usar `aria-labelledby`, assegure que cada `id` indicado existe e contém texto.
4. Mantenha os nomes dos separadores curtos e distintos. Dois separadores chamados "Detalhes" no mesmo conjunto confundem tanto como a ausência de nomes.
5. Assegure que o texto visível e o nome acessível coincidem, ou pelo menos que o nome começa pelas palavras visíveis, para que os utilizadores de controlo por voz possam dizer o que veem.
6. Aproveite para verificar o resto do padrão de separadores: os separadores ficam dentro de um elemento com `role="tablist"`, e cada separador aponta para o seu painel com `aria-controls`.

## Exemplos

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Visão geral"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Definições</button>
</div>
```
