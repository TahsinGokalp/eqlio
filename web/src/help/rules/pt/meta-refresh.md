---
title: Não recarregar nem redirecionar a página com um temporizador
criteria: 2.2.1
---

## O que significa

A página tem um elemento `<meta http-equiv="refresh">` com um atraso. Passados esses segundos, o navegador recarrega a página ou envia o utilizador para outro endereço, e o utilizador não tem forma de o impedir, de o abrandar ou de pedir mais tempo.

Uma mudança temporizada como esta pode retirar a página a alguém que ainda está a ler ou a preencher um formulário. A posição na página perde-se, e tudo o que foi escrito pode desaparecer. Um redirecionamento com atraso zero não é reportado, porque acontece antes de o utilizador começar a utilizar a página. Os atrasos de 20 horas ou mais também não são reportados, porque o limite de tempo é suficientemente longo para não incomodar ninguém.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que são enviados de volta para o topo da página e têm de recomeçar a ouvir.
- As pessoas que leem devagar ou precisam de mais tempo, como as pessoas com incapacidades cognitivas ou de aprendizagem.
- As pessoas com incapacidades motoras, que podem precisar de mais tempo para terminar um formulário ou chegar a uma ligação.
- Qualquer pessoa que seja interrompida a meio de uma tarefa e, ao voltar, encontre a página alterada.

## Como corrigir

1. Remova o elemento `<meta http-equiv="refresh">`.
2. Se a página mudou de endereço, utilize um redirecionamento no servidor (uma resposta HTTP 301 ou 302) em vez de um temporizado.
3. Se o conteúdo precisar de ser atualizado, atualize apenas a parte que mudou com um script e anuncie a mudança de forma discreta, em vez de recarregar a página inteira.
4. Se for realmente necessário recarregar, dê ao utilizador um controlo visível para o fazer, ou permita-lhe desativar a atualização automática, prolongá-la ou definir um intervalo maior antes de começar.
5. Se mostrar um aviso de "vai ser redirecionado", dê também uma ligação que o utilizador possa seguir quando estiver pronto.

A verificação olha apenas para o elemento `<meta>`. Os temporizadores iniciados por scripts não são encontrados, por isso reveja-os manualmente.

## Exemplos

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Resultados em direto</title>
</head>
```

```html correct
<head>
  <title>Resultados em direto</title>
</head>
<body>
  <button type="button" id="refresh-scores">Atualizar resultados</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Esta página mudou de endereço. <a href="/new-location">Ir para a nova página</a>.</p>
```
