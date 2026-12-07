---
title: Dar aos controlos pelo menos 44 por 44 píxeis CSS
criteria: 2.5.5
---

## O que significa

O nível AAA exige alvos de clique e de toque com pelo menos 44 por 44 píxeis CSS. Ao contrário do critério de nível AA (24 por 24 píxeis), não tem exceção de espaçamento: um controlo pequeno é reportado mesmo que haja espaço à sua volta.

A verificação mede todos os elementos clicáveis da página tal como foi carregada: ligações, botões, campos de formulário, elementos com uma função de controlo, um tratamento de cliques ou um índice de tabulação, e elementos que definem um cursor de ponteiro. Não reporta as ligações dentro de uma frase, cujo tamanho é definido pela linha de texto. Deixa para revisão um campo de formulário desenhado pelo próprio navegador, um campo com uma etiqueta que pode ser clicada em vez dele e um elemento que só se sabe ser clicável pelo cursor de ponteiro. Saber se outro controlo da página faz o mesmo com um tamanho suficiente, ou se um tamanho é essencial, exige a decisão de uma pessoa.

Este é um critério de sucesso de nível AAA. As WCAG não recomendam exigir o nível AAA como política geral para sites inteiros, e os resultados desta regra não alteram a pontuação.

## Quem é afetado

- As pessoas com tremores, destreza limitada ou outras incapacidades motoras.
- As pessoas que utilizam um ecrã tátil, um ponteiro de cabeça ou outros dispositivos apontadores.
- As pessoas com baixa visão que ampliam o ecrã e utilizam um ponteiro com menos precisão.
- Qualquer pessoa que utilize um dispositivo em movimento.

## Como corrigir

1. Dê ao controlo um tamanho de pelo menos 44 por 44 píxeis CSS, com `min-width`, `min-height` ou preenchimento (padding).
2. Se for necessário um ícone visual pequeno, mantenha o ícone pequeno mas aumente a área clicável à sua volta com preenchimento.
3. Se um controlo pequeno não puder crescer, ofereça na mesma página outro controlo que faça o mesmo e seja suficientemente grande.

## Exemplos

```html incorrect
<button type="button" aria-label="Fechar" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Fechar" style="min-width: 44px; min-height: 44px">×</button>
```
