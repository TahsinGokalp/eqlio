---
title: Fazer com que ligações com o mesmo nome levem ao mesmo destino
criteria: 2.4.9
---

## O que significa

A página tem várias ligações com o mesmo nome acessível que levam a destinos diferentes, ou ligações com o mesmo nome cuja finalidade é diferente. O nível AAA exige que a finalidade de cada ligação possa ser identificada apenas pelo texto da ligação, sem a frase, o parágrafo ou o item de lista que a rodeia.

Muitos utilizadores de leitores de ecrã percorrem uma página listando todas as suas ligações. Nessa lista, "Ler mais", "Detalhes" ou "Clique aqui" aparecem várias vezes sem contexto, e não é possível saber qual delas é a pretendida.

A verificação automática compara as ligações que partilham um nome e pede a uma pessoa que reveja as que levam a endereços diferentes. Saber se dois endereços são realmente o mesmo recurso, e se um nome descreve bem a sua ligação, exige o juízo de uma pessoa.

Este é um critério de sucesso de nível AAA. As WCAG não recomendam exigir o nível AAA como política geral para sites inteiros, e os resultados desta regra não alteram a pontuação.

## Quem é afetado

- Os utilizadores de leitores de ecrã que navegam com uma lista de ligações ou saltam de ligação em ligação.
- As pessoas que utilizam o controlo por voz, que dizem o texto da ligação para a seguir.
- As pessoas com incapacidades cognitivas, que beneficiam de um texto de ligação claro por si só.

## Como corrigir

1. Escreva um texto de ligação que diga para onde a ligação leva ou o que faz, por exemplo "Ler mais sobre a nossa política de devoluções".
2. Se o texto visível tiver de ser curto, acrescente as palavras em falta à própria ligação, por exemplo com texto visualmente oculto dentro da ligação.
3. Dê o mesmo nome às ligações que levam ao mesmo destino, e nomes diferentes às ligações que levam a destinos diferentes.
4. Evite nomes genéricos como "Clique aqui", "Mais" e "Detalhes" isolados.

## Exemplos

```html incorrect
<h2>Devoluções</h2>
<p>Pode devolver os artigos no prazo de 30 dias. <a href="/returns">Ler mais</a></p>
<h2>Entrega</h2>
<p>Entregamos em dois dias úteis. <a href="/delivery">Ler mais</a></p>
```

```html correct
<h2>Devoluções</h2>
<p>Pode devolver os artigos no prazo de 30 dias. <a href="/returns">Ler mais sobre devoluções</a></p>
<h2>Entrega</h2>
<p>Entregamos em dois dias úteis. <a href="/delivery">Ler mais sobre a entrega</a></p>
```
