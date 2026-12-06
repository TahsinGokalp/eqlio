---
title: Fazer com que a ordem de tabulação siga a ordem visual
criteria: 2.4.3
---

## O que significa

Quando alguém prime a tecla Tab, o foco deve percorrer a página numa ordem que corresponda ao seu significado, normalmente a ordem em que o conteúdo é lido. Se o foco salta de um lado para o outro, as pessoas perdem-se e podem não ver partes da página.

Durante a análise, um navegador real percorre a página com a tecla Tab. A verificação nunca reporta uma falha, apenas elementos para revisão: quando o foco volta para cima na página mais de meia altura de ecrã, e quando um elemento tem um `tabindex` positivo. As paragens em elementos fixos ou "sticky", como um cabeçalho fixo, são ignoradas nos saltos.

Nem todos os saltos são um problema: o foco pode, com razão, voltar a subir para uma barra lateral ou para a coluna seguinte de um esquema de página. Uma pessoa tem de decidir se a ordem continua a fazer sentido, por isso percorra os locais reportados com a tecla Tab.

## Quem é afetado

- Os utilizadores de teclado, que esperam que o foco se mova pela ordem de leitura.
- Os utilizadores de ampliadores de ecrã, que veem apenas uma parte do ecrã e se perdem quando o foco salta.
- Os utilizadores de leitores de ecrã, para quem a ordem do código decide a ordem em que a página é lida.
- As pessoas com dificuldades de atenção ou de memória.

## Como corrigir

1. Coloque os elementos no código pela mesma ordem em que aparecem no ecrã.
2. Não utilize um `tabindex` positivo (como `tabindex="1"`). Utilize `tabindex="0"` ou nenhum `tabindex`, e altere antes a ordem do código.
3. Evite CSS que altere a ordem visual de uma forma que altere o significado, como `order`, `flex-direction: row-reverse` ou o posicionamento absoluto.
4. Percorra a página com a tecla Tab e verifique que a ordem faz sentido.

## Exemplos

```html incorrect
<form>
  <label for="name">Nome</label>
  <input id="name" tabindex="2">
  <label for="email">Email</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Enviar</button>
</form>
```

```html correct
<form>
  <label for="name">Nome</label>
  <input id="name">
  <label for="email">Email</label>
  <input id="email">
  <button>Enviar</button>
</form>
```
