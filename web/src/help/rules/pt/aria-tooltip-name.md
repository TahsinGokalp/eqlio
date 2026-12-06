---
title: Dar texto legível a cada descrição (tooltip)
criteria: 4.1.2
---

## O que significa

Um elemento com `role="tooltip"` não tem nome acessível. Uma descrição (tooltip) existe apenas para conter um pequeno texto; quando está vazia, ou o seu conteúdo está oculto da tecnologia de apoio, a informação adicional que devia dar nunca chega aos utilizadores de leitores de ecrã.

As descrições são muitas vezes preenchidas por um script mesmo antes de aparecerem, ou contêm apenas um ícone. Se a verificação for executada enquanto a descrição está vazia, ou se o texto estiver num sítio a que a tecnologia de apoio não chega, este problema é assinalado.

A verificação consegue dizer que a descrição não tem nome. Não consegue dizer se o controlo que abre a descrição faz de facto referência a ela, nem se o texto é útil; reveja esses pontos manualmente.

## A quem afeta

- Utilizadores de leitores de ecrã, que perdem sugestões, atalhos de teclado ou instruções de campos que quem vê obtém ao passar o rato.
- Utilizadores de teclado que dependem da tecnologia de apoio para ler a descrição quando um controlo recebe o foco.
- Pessoas com deficiências cognitivas, que beneficiam da explicação adicional quando esta é simultaneamente visível e anunciada.

## Como corrigir

1. Coloque o texto da descrição dentro do elemento com `role="tooltip"`. O conteúdo de texto simples é a fonte de nome mais fiável.
2. Se a descrição tiver de ficar visualmente compacta, pode usar antes `aria-label` ou `aria-labelledby`, mas o conteúdo de texto simples é normalmente melhor.
3. Não coloque `aria-hidden="true"` na descrição nem no seu texto.
4. Ligue a descrição ao controlo que descreve com `aria-describedby` nesse controlo, a apontar para o `id` da descrição. Caso contrário, o texto tem nome mas nunca é anunciado no momento certo.
5. Se o script preencher a descrição mais tarde, assegure que ela nunca fica vazia na página; remova-a ou mantenha o texto no lugar.
6. Reserve as descrições para sugestões curtas e não essenciais. A informação de que as pessoas precisam para concluir uma tarefa pertence à própria página.

## Exemplos

```html incorrect
<button aria-describedby="tip-save">Guardar</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Guardar</button>
<div role="tooltip" id="tip-save">Guarda um rascunho. Prima Ctrl+S para guardar a qualquer momento.</div>
```
