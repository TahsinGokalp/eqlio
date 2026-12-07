---
title: Garantir que cada cabeçalho de tabela identifica dados
criteria: 1.3.1
---

## O que significa

Uma tabela de dados tem uma célula de cabeçalho, marcada com `<th>` ou com uma função de cabeçalho, que não descreve nenhuma célula de dados. Muitas vezes, um cabeçalho de coluna não tem células por baixo, um cabeçalho de linha não tem células ao lado, ou `<th>` foi utilizado apenas para pôr o texto em negrito.

Os leitores de ecrã utilizam as células de cabeçalho para dizer aos utilizadores em que linha e coluna estão. Um cabeçalho sem nada para identificar torna a estrutura da tabela confusa, e pode significar que a verdadeira relação entre cabeçalhos e dados não está marcada corretamente.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que percorrem as tabelas célula a célula e dependem dos cabeçalhos.
- Os utilizadores de linhas braille, que leem uma célula de cada vez.
- As pessoas que utilizam modos de leitura ou ferramentas que convertem as tabelas noutros formatos.

## Como corrigir

1. Encontre a célula de cabeçalho assinalada e observe a linha e a coluna a que pertence.
2. Se faltarem dados, acrescente as células que pertencem por baixo ou ao lado do cabeçalho. As células `<td>` vazias são aceitáveis onde não há valor.
3. Se o cabeçalho não pertencer à tabela, remova-o.
4. Se a célula não for um cabeçalho, mas apenas texto destacado, mude-a para `<td>` e dê-lhe estilo com CSS.
5. Se a tabela for utilizada apenas para o esquema da página, remova todos os elementos `<th>` e dê-lhe `role="presentation"` ou, melhor ainda, utilize CSS para o esquema.
6. Nos cabeçalhos que abrangem várias colunas ou linhas, defina `colspan`, `rowspan` e `scope` para que o navegador consiga determinar que células abrangem.

A verificação consegue encontrar cabeçalhos sem células de dados correspondentes. Uma pessoa continua a ter de decidir se a estrutura da tabela corresponde ao significado dos dados.

## Exemplos

```html incorrect
<table>
  <tr><th>Nome</th><th>Função</th><th>Telefone</th></tr>
  <tr><td>Ana Silva</td><td>Editora</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Nome</th><th>Função</th></tr>
  <tr><td>Ana Silva</td><td>Editora</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```
