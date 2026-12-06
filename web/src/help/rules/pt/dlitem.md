---
title: Colocar os termos e as descrições dentro de uma lista de descrições
criteria: 1.3.1
---

## O que significa

Um elemento `<dt>` ou `<dd>` não está dentro de um `<dl>`. Estes elementos só têm significado como partes de uma lista de descrições: `<dt>` indica um termo e `<dd>` dá a sua descrição ou valor. Fora de um `<dl>` são inválidos, e os navegadores não os expõem como itens de lista, pelo que se perde a ligação entre cada termo e a sua descrição.

Um `<div>` que envolva um termo e a sua descrição é permitido, mas apenas quando esse `<div>` é ele próprio filho direto de um `<dl>`. Este problema aparece muitas vezes quando um componente gera pares `<dt>` e `<dd>` e o `<dl>` à volta falta ou foi substituído por outro elemento.

A verificação automática encontra os elementos mal colocados. Não consegue decidir se se pretendia uma lista de descrições ou outra coisa; isso é um juízo sobre o conteúdo.

## A quem afeta

- Utilizadores de leitores de ecrã, que deixam de ouvir que o conteúdo é uma lista, quantos itens tem, ou que valor corresponde a que termo.
- Utilizadores de linhas braille, que perdem a mesma estrutura.
- Pessoas que usam ferramentas que reformatam ou simplificam as páginas, que dependem de código válido.

## Como corrigir

1. Envolva os elementos `<dt>` e `<dd>` num `<dl>`.
2. Se usar um `<div>` para agrupar um par por motivos de estilo, assegure que esse `<div>` fica diretamente dentro do `<dl>` e contém apenas elementos `<dt>` e `<dd>`.
3. Verifique os modelos e componentes que geram os pares separadamente, e acrescente o `<dl>` no elemento principal que os apresenta.
4. Se o conteúdo não for realmente um conjunto de termos e descrições, substitua `<dt>` e `<dd>` por cabeçalhos e parágrafos, ou por uma lista simples.

## Exemplos

```html incorrect
<div class="specs">
  <dt>Peso</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Peso</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Cor</dt><dd>Verde-floresta</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Cor</dt><dd>Verde-floresta</dd></div>
</dl>
```
