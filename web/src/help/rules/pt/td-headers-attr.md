---
title: Apontar os atributos headers das tabelas para células de cabeçalho da mesma tabela
criteria: 1.3.1
---

## O que significa

Uma célula de tabela tem um atributo `headers`, mas um ou mais dos valores `id` nele indicados não correspondem a uma célula da mesma tabela. O `id` pode estar mal escrito, pertencer a uma célula de outra tabela, não existir de todo ou apontar para a própria célula.

O atributo `headers` lista as células de cabeçalho que descrevem uma célula de dados, para que um leitor de ecrã as possa anunciar à medida que o utilizador percorre a tabela. Quando a associação está quebrada, o utilizador ouve os cabeçalhos errados ou nenhum, e perde a noção do que um valor significa.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que dependem dos cabeçalhos anunciados para compreender cada valor.
- Os utilizadores de linhas braille, que leem uma célula de cada vez.
- As pessoas que utilizam ferramentas que convertem as tabelas noutros formatos, como os modos de leitura.

## Como corrigir

1. Para cada `id` no atributo `headers`, verifique que existe na mesma tabela uma célula de cabeçalho com exatamente esse `id`. Os valores distinguem maiúsculas de minúsculas e são separados por espaços.
2. Corrija os valores mal escritos e remova os que já não existem.
3. Certifique-se de que uma célula não indica o seu próprio `id`.
4. Dê a cada célula de cabeçalho um `id` único e utilize `<th>` nessas células.
5. Numa tabela simples, com uma linha de cabeçalhos de coluna e talvez uma coluna de cabeçalhos de linha, pode normalmente remover `headers` e utilizar antes `<th>` com `scope`.

A verificação confirma que as referências se resolvem. Não consegue saber se os cabeçalhos escolhidos são os certos para cada célula, por isso leia a tabela com um leitor de ecrã ou verifique a associação manualmente.

## Exemplos

```html incorrect
<table>
  <tr><th id="item">Artigo</th><th id="price">Preço</th></tr>
  <tr><td headers="itme">Chá</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Artigo</th><th id="price">Preço</th></tr>
  <tr><td headers="item">Chá</td><td headers="price">3,50</td></tr>
</table>
```
