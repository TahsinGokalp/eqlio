---
title: Colocar o tipo certo de itens dentro de widgets compostos e listas
criteria: 1.3.1
---

## O que significa

Um elemento tem um `role` que espera determinadas funções nos elementos filhos, mas o seu conteúdo não corresponde. Algumas funções só fazem sentido como contentores de itens específicos: uma `list` contém elementos `listitem`, uma `listbox` contém elementos `option`, uma `tablist` contém elementos `tab`, um `menu` contém itens de menu, uma `tree` contém elementos `treeitem`, e uma `table` ou `grid` contém linhas. Aqui o contentor não tem os itens esperados, ou contém diretamente elementos com outras funções.

A tecnologia de apoio usa esta estrutura para dizer quantos itens existem, qual está selecionado e como passar de um para outro. Quando está quebrada, um leitor de ecrã pode anunciar "lista, 0 itens", não encontrar as opções, ou o comportamento de teclado que os utilizadores esperam pode não funcionar.

A verificação analisa as funções no código. Não consegue dizer se os itens acrescentados mais tarde por script vão preencher corretamente o contentor, por isso teste o widget em cada estado.

## A quem afeta

- Utilizadores de leitores de ecrã, que perdem o número de itens, as posições e a informação de seleção.
- Utilizadores de linhas braille, pelo mesmo motivo.
- Utilizadores de teclado com tecnologia de apoio que depende da estrutura para passar de item em item.

## Como corrigir

1. Verifique que funções de elementos filhos a função do contentor exige e dê essa função a cada item, como `role="option"` dentro de uma `listbox`.
2. Remova qualquer elemento entre o contentor e os seus itens que acrescente uma função própria. Um caso comum é um `<li>` dentro de `role="tablist"`: o `<li>` mantém a sua função de item de lista, por isso marque-o com `role="none"` ou reorganize o código.
3. Mova os cabeçalhos, botões e outros conteúdos não relacionados para fora do contentor.
4. Se o contentor estiver vazio de propósito enquanto o conteúdo carrega, considere acrescentar `aria-busy="true"` e preenchê-lo antes de ser mostrado.
5. Se o elemento não se comportar realmente como esse widget, remova a função e use HTML simples.

## Exemplos

```html incorrect
<div role="listbox" tabindex="0" aria-label="Tamanho">
  <div>Pequeno</div>
  <div>Médio</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Tamanho">
  <div role="option" aria-selected="true">Pequeno</div>
  <div role="option" aria-selected="false">Médio</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Visão geral</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Visão geral</button></li>
</ul>
```
