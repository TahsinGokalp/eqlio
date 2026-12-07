---
title: Não ocultar a página inteira da tecnologia de apoio
criteria: 1.3.1, 4.1.2
---

## O que significa

O elemento `<body>` tem `aria-hidden="true"`. Esse atributo remove um elemento e tudo o que está dentro dele da árvore de acessibilidade, pelo que, no body, oculta a página inteira. Os utilizadores que veem continuam a ver e a usar tudo, mas um leitor de ecrã não encontra nada para ler, ou comporta-se de forma imprevisível quando o utilizador chega com a tecla Tab a controlos que, segundo lhe foi dito, não existem.

Isto acontece muitas vezes por acidente. Os scripts de caixas de diálogo e de menus definem por vezes `aria-hidden` no fundo da página para manter os utilizadores de leitores de ecrã dentro de uma caixa de diálogo aberta, e um erro, ou uma caixa de diálogo colocada entre os filhos diretos do body, pode acabar por ocultar o próprio body. Por vezes o atributo fica esquecido depois de a caixa de diálogo fechar.

A verificação encontra o atributo no body no momento em que a página foi testada. Se só aparecer em certos estados, teste também esses estados.

## A quem afeta

- Utilizadores de leitores de ecrã, que podem encontrar uma página em branco ou nenhum conteúdo.
- Utilizadores de linhas braille, pelo mesmo motivo.
- Utilizadores de controlo por voz, cujas ferramentas podem não encontrar ligações nem botões para ativar.

## Como corrigir

1. Remova `aria-hidden` do `<body>`. Não tem nenhum uso correto aí.
2. Se for um script a acrescentá-lo, encontre o código (muitas vezes uma biblioteca de janelas modais, painéis laterais ou menus) e altere-o para atuar sobre o conteúdo por trás da caixa de diálogo, não sobre o body.
3. Para manter o foco e a leitura dentro de uma caixa de diálogo modal aberta, considere o atributo `inert` no conteúdo da página fora da caixa de diálogo, ou um `<dialog>` nativo aberto com `showModal()`, que trata disto automaticamente.
4. Coloque as caixas de diálogo fora do contentor do conteúdo principal, para que esse contentor possa ser ocultado ou tornado inerte sem afetar a caixa de diálogo.
5. Assegure que tudo o que é acrescentado quando uma caixa de diálogo abre é removido de novo quando fecha.

## Exemplos

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Iniciar sessão">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Iniciar sessão">…</div>
</body>
```
