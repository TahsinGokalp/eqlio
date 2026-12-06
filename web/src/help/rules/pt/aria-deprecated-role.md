---
title: Substituir funções ARIA obsoletas por funções atuais
criteria: 4.1.2
---

## O que significa

Um elemento usa um valor de `role` que as especificações ARIA declararam obsoleto. As funções obsoletas continuam listadas por compatibilidade com versões anteriores, mas os autores são aconselhados a não as usar, e os navegadores e a tecnologia de apoio podem deixar de as suportar ou podem nunca as ter suportado bem. Exemplos são `directory` e as funções de publicação digital `doc-biblioentry` e `doc-endnote`.

Uma função obsoleta pode ser anunciada de forma vaga, ou ser descartada, e o elemento é tratado como se não tivesse função. Em qualquer dos casos, a estrutura pretendida pelo autor, como uma lista de entradas, não é transmitida de forma fiável.

A verificação reconhece as funções obsoletas nas especificações que conhece. Uma função pode tornar-se obsoleta numa versão posterior, por isso convém consultar a especificação atual ao criar novos componentes.

## A quem afeta

- Utilizadores de leitores de ecrã, que podem não saber que um conjunto de itens é uma lista nem quantos itens contém.
- Utilizadores de linhas braille, que perdem as mesmas pistas de estrutura.
- Pessoas que navegam por tipo de elemento, por exemplo saltando de lista em lista.

## Como corrigir

1. Para `role="directory"`, use antes uma lista simples: um `<ul>` ou `<ol>` com itens `<li>`, ou `role="list"` e `role="listitem"` se não puder usar elementos nativos.
2. Para itens `doc-endnote`, remova a função de cada nota e coloque as notas como itens de lista numa lista dentro do contentor marcado com `role="doc-endnotes"`.
3. Para itens `doc-biblioentry`, faça o mesmo dentro de um contentor marcado com `role="doc-bibliography"`: itens de lista dentro de uma lista.
4. Se uma função foi acrescentada apenas como gancho para estilos ou scripts, use antes uma classe ou um atributo de dados.
5. Verifique o resultado com um leitor de ecrã para confirmar que a lista e o número de itens são anunciados.

## Exemplos

```html incorrect
<ul role="directory">
  <li><a href="#intro">Introdução</a></li>
  <li><a href="#setup">Instalação</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Introdução</a></li>
  <li><a href="#setup">Instalação</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Dados do inquérito de 2024.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Dados do inquérito de 2024.</li>
  </ol>
</section>
```
