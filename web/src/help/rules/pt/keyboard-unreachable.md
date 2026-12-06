---
title: Tornar os elementos clicáveis acessíveis com o teclado
criteria: 2.1.1
---

## O que significa

Tudo o que se pode fazer com um rato também tem de ser possível com o teclado. Um `<div>` ou `<span>` que reage a cliques parece um botão, mas o navegador não deixa o foco do teclado chegar até ele, pelo que os utilizadores de teclado não o conseguem utilizar.

A verificação reporta para revisão os elementos que parecem clicáveis, porque têm um cursor de ponteiro ou um atributo `onclick`, mas não podem receber o foco do teclado e não contêm nada que possa. Nunca reporta uma falha: um cursor de ponteiro, por si só, não prova que o elemento faça alguma coisa, e a mesma ação pode estar disponível de outra forma.

Os tratamentos de cliques adicionados por scripts não são visíveis a partir da página, pelo que a verificação pode não detetar alguns elementos. Experimente a página com o teclado para os encontrar.

## Quem é afetado

- Os utilizadores de teclado, que não conseguem chegar ao controlo nem ativá-lo.
- As pessoas que utilizam manípulos ou outros meios de entrada semelhantes a um teclado.
- Os utilizadores de leitores de ecrã, a quem não é dito que o elemento é um controlo.
- Os utilizadores de controlo por voz, que podem não conseguir nomear o elemento.

## Como corrigir

1. Utilize um `<button>` para as ações e um `<a href>` para as ligações. Podem receber o foco e funcionam com Enter e Espaço sem código adicional.
2. Se tiver mesmo de construir um controlo personalizado, dê-lhe `tabindex="0"`, uma `role` adequada (como `role="button"`) e o tratamento das teclas Enter e Espaço.
3. Dê ao controlo um indicador de foco visível e um nome acessível.
4. Remova o cursor de ponteiro dos elementos que não fazem nada quando são clicados.

## Exemplos

```html incorrect
<div class="add-to-cart" onclick="addToCart()">Adicionar ao carrinho</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">Adicionar ao carrinho</button>
```
