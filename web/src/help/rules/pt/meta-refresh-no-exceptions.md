---
title: Nunca recarregar nem redirecionar a página com um temporizador
criteria: 2.2.4, 3.2.5
---

## O que significa

A página tem um elemento `<meta http-equiv="refresh">` com um atraso. Passados esses segundos, o navegador recarrega a página ou envia o utilizador para outro endereço, sem que o utilizador o tenha pedido.

O nível A já reporta um temporizador destes quando é inferior a 20 horas. O nível AAA não permite qualquer exceção: as interrupções têm de depender do utilizador (2.2.4 Interrupções), e a página só pode mudar quando o utilizador o pede (3.2.5 Alteração a pedido). Por isso, qualquer atualização com atraso é reportada aqui, por mais longo que seja. Um redirecionamento com atraso zero não é reportado, porque acontece antes de o utilizador começar a utilizar a página.

Esta é uma regra de nível AAA. As WCAG não recomendam exigir o nível AAA como política geral para sites inteiros, e os resultados desta regra não alteram a pontuação.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que são enviados de volta para o topo da página e têm de recomeçar a ouvir.
- As pessoas que leem devagar ou precisam de mais tempo, como as pessoas com incapacidades cognitivas ou de aprendizagem.
- As pessoas com incapacidades motoras, que podem precisar de mais tempo para terminar um formulário ou chegar a uma ligação.
- Qualquer pessoa que seja interrompida a meio de uma tarefa e, ao voltar, encontre a página alterada.

## Como corrigir

1. Remova o elemento `<meta http-equiv="refresh">`.
2. Se a página mudou de endereço, utilize um redirecionamento no servidor (uma resposta HTTP 301 ou 302) em vez de um temporizado.
3. Se o conteúdo precisar de ser atualizado, dê ao utilizador um controlo visível para o atualizar, ou atualize apenas a parte que mudou quando o utilizador ativa as atualizações automáticas.

A verificação olha apenas para o elemento `<meta>`. Os temporizadores iniciados por scripts não são encontrados, por isso reveja-os manualmente.

## Exemplos

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Menu do dia</title>
</head>
```

```html correct
<head>
  <title>Menu do dia</title>
</head>
<body>
  <button type="button" id="refresh-menu">Mostrar o menu mais recente</button>
</body>
```
