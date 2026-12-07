---
title: Acrescentar os estados e as propriedades de que uma função precisa
criteria: 4.1.2
---

## O que significa

Um elemento tem um `role` que precisa de certos estados ou propriedades ARIA para funcionar, e falta pelo menos um deles. Por exemplo, `role="checkbox"` e `role="switch"` precisam de `aria-checked`, `role="slider"` precisa de `aria-valuenow` e `role="combobox"` precisa de `aria-expanded`. Os elementos nativos como `<input type="checkbox">` fornecem esta informação por si; os widgets personalizados construídos com `<div>` ou `<span>` têm de a fornecer no código.

Sem o atributo obrigatório, a tecnologia de apoio não consegue comunicar a situação atual do widget. Um leitor de ecrã pode dizer "caixa de verificação" sem dizer se está marcada, ou "controlo de deslize" sem valor, e o utilizador não consegue saber em que estado está o controlo nem se a sua ação alterou alguma coisa.

A verificação encontra os atributos em falta. Não consegue dizer se os valores definidos são mantidos atualizados à medida que o utilizador interage, o que continua a exigir testes.

## A quem afeta

- Utilizadores de leitores de ecrã, que não ouvem se um controlo está ligado ou desligado, aberto ou fechado, nem que valor tem.
- Utilizadores de linhas braille, que perdem a mesma informação de estado.
- Utilizadores de controlo por voz e de manípulos, cujas ferramentas podem descrever o controlo de forma incorreta.

## Como corrigir

1. Sempre que possível, use antes o elemento nativo: `<input type="checkbox">`, `<input type="range">` ou `<select>`. O navegador gere então o estado.
2. Se mantiver o widget personalizado, acrescente cada atributo obrigatório com um valor inicial válido, como `aria-checked="false"`.
3. Atualize o atributo por script sempre que o estado mudar, seja com o rato, o teclado ou o toque.
4. Verifique se o `role` é o pretendido. Se um atributo obrigatório não fizer sentido para o widget, talvez o widget precise de outra função.
5. Teste o widget com um leitor de ecrã para confirmar que o estado é anunciado e muda quando o utiliza.

## Exemplos

```html incorrect
<div role="checkbox" tabindex="0">Enviar-me um e-mail sobre novas versões</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Selecionar uma cidade</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Enviar-me um e-mail sobre novas versões</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Selecionar uma cidade</div>
```
