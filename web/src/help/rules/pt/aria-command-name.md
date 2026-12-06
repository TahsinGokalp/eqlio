---
title: Dar um nome aos botões, ligações e itens de menu personalizados
criteria: 4.1.2
---

## O que significa

Um elemento com `role="button"`, `role="link"` ou `role="menuitem"` não tem nome acessível. Trata-se de controlos personalizados construídos com elementos como `<div>` ou `<span>`. Como não são botões nem ligações nativos, só obtêm um nome a partir do seu conteúdo de texto, de `aria-label`, de `aria-labelledby` ou de `title`, e aqui nenhum deles fornece algo utilizável.

Uma causa comum é um controlo só com ícone: o conteúdo visível é um SVG ou um glifo de uma fonte de ícones, pelo que não há texto que a tecnologia de apoio possa ler. Um leitor de ecrã anuncia então apenas "botão" ou "ligação", e o utilizador tem de adivinhar o que faz.

A verificação consegue encontrar um controlo sem nome. Não consegue dizer se um nome encontrado é claro e exato, o que continua a exigir uma revisão humana.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem a função sem qualquer indicação do que o controlo faz.
- Utilizadores de controlo por voz, que não conseguem ativar um controlo a que não podem dar nome.
- Pessoas que usam a lista de ligações e botões do navegador ou da tecnologia de apoio para se deslocarem na página.

## Como corrigir

1. Sempre que possível, substitua o controlo personalizado por um `<button>` ou `<a href>` nativo. Estes trazem suporte de teclado e a função correta sem esforço adicional, embora continuem a precisar de um nome.
2. Se o controlo tiver texto visível, assegure que é texto real no elemento e que não está oculto da tecnologia de apoio.
3. Para um controlo só com ícone, acrescente um `aria-label` que diga o que faz ("Fechar", "Página seguinte"), ou acrescente texto visualmente oculto no seu interior.
4. Se já existir uma etiqueta visível noutro sítio, aponte para ela com `aria-labelledby`.
5. Marque o próprio ícone decorativo com `aria-hidden="true"` para não acrescentar ruído.
6. Use como nome a ação ou o destino, não uma descrição do ícone: "Pesquisar", não "Lupa".

## Exemplos

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Fechar">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Ajuda</span>
```
