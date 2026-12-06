---
title: Dar um nome a cada interruptor, caixa de verificação e botão de opção personalizados
criteria: 4.1.2
---

## O que significa

Um elemento construído como controlo personalizado de ligar/desligar não tem nome acessível. A verificação abrange elementos com as funções `checkbox`, `switch`, `radio`, `menuitemcheckbox` e `menuitemradio`. A tecnologia de apoio consegue anunciar o tipo de controlo e se está ligado ou desligado, mas não aquilo que liga ou desliga.

Os elementos nativos `<input type="checkbox">` e `<input type="radio">` obtêm o seu nome de um `<label>`. Um `<div>` ou `<span>` com uma função ARIA não pode usar `<label for>`, pelo que o nome tem de vir do seu próprio texto, de `aria-label` ou de `aria-labelledby`. Quando nenhum deles existe, o utilizador ouve algo como "interruptor, desligado" e nada mais.

A verificação automática encontra controlos sem qualquer nome. Não consegue avaliar se um nome existente descreve bem a definição; uma pessoa tem de o ler.

## A quem afeta

- Utilizadores de leitores de ecrã, que não conseguem saber que opção estão a alterar.
- Utilizadores de controlo por voz, que não têm um nome para dizer para operar o controlo.
- Pessoas com deficiências cognitivas, que dependem de etiquetas claras junto das definições e beneficiam quando a etiqueta visível está associada ao controlo.

## Como corrigir

1. Sempre que puder, use um `<input type="checkbox">` ou `<input type="radio">` nativo com um `<label>`. Obtém nome, suporte de teclado e estado sem esforço adicional.
2. Num controlo personalizado, coloque o texto da etiqueta dentro do elemento, ou faça `aria-labelledby` apontar para o `id` da etiqueta visível ao lado.
3. Use `aria-label` apenas quando não houver texto visível a que fazer referência, e mantenha a redação igual à que quem vê lê no ecrã.
4. Num grupo de botões de opção, dê nome a cada opção e também ao grupo, por exemplo com `role="radiogroup"` e `aria-labelledby` a apontar para a pergunta.
5. Verifique se o nome descreve a definição ("Notificações por e-mail"), não o estado ("Ligado"); o estado vem de `aria-checked`.

## Exemplos

```html incorrect
<span>Modo escuro</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Modo escuro</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Mostrar grelha</li>
```
