---
title: Colocar os itens de um widget dentro do contentor a que pertencem
criteria: 1.3.1
---

## O que significa

Um elemento tem um `role` que só faz sentido dentro de um determinado tipo de contentor, mas não está dentro de nenhum. Por exemplo, um `tab` tem de estar numa `tablist`, uma `option` numa `listbox` ou num `group` dentro dela, um `listitem` numa `list`, um `menuitem` num `menu` ou `menubar`, um `treeitem` numa `tree`, e uma `row` numa `table`, `grid`, `treegrid` ou `rowgroup`.

O item e o seu contentor funcionam como um todo. A tecnologia de apoio usa o contentor para comunicar quantos itens existem, em que posição do conjunto está o item atual e que teclas permitem passar de um para outro. Um item órfão pode ser anunciado sem esse contexto, com a função errada, ou nem sequer como elemento interativo.

A verificação procura o contentor exigido entre os antecessores do item. Não consegue dizer se o widget no seu conjunto se comporta como as suas funções prometem, por isso continuam a ser necessários testes com o teclado e com um leitor de ecrã.

## A quem afeta

- Utilizadores de leitores de ecrã, que perdem posições como "separador 2 de 4" e podem não reconhecer os itens como partes de um mesmo controlo.
- Utilizadores de linhas braille, pelo mesmo motivo.
- Utilizadores de teclado, quando o comportamento esperado das teclas de seta está associado ao contentor.

## Como corrigir

1. Envolva os itens num elemento com a função de contentor exigida, como `role="tablist"` à volta de um conjunto de separadores.
2. Procure elementos intermédios que acrescentem uma função própria, como um `<ul>` ou `<li>`, e remova essa função ou defina-os com `role="none"`, para que a relação não seja quebrada.
3. Se os itens forem gerados num componente separado do seu contentor, assegure que o código final continua a aninhá-los corretamente.
4. Se o elemento não fizer realmente parte de um widget deste tipo, remova a sua função e use HTML simples.
5. Dê um nome ao contentor, por exemplo com `aria-label`, quando houver mais do que um widget semelhante na página.

## Exemplos

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Visão geral</button>
  <button role="tab" aria-selected="false">Opiniões</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Detalhes do produto">
  <button role="tab" aria-selected="true">Visão geral</button>
  <button role="tab" aria-selected="false">Opiniões</button>
</div>
```
