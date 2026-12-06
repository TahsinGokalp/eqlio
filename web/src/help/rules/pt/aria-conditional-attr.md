---
title: Usar atributos ARIA apenas onde a função do elemento os permite
criteria: 4.1.2
---

## O que significa

Alguns atributos ARIA só são permitidos num elemento em determinadas condições. Esta regra analisa dois casos comuns:

- Uma caixa de verificação nativa, `<input type="checkbox">`, tem um valor `aria-checked` que contradiz o seu estado real. O navegador já indica se a caixa está marcada, por isso `aria-checked` não acrescenta nada e, quando está desatualizado, dá informação contraditória à tecnologia de apoio.
- Uma linha de tabela (`<tr>`) usa atributos que só pertencem às linhas de uma grelha em árvore, como `aria-expanded`, `aria-level`, `aria-posinset` ou `aria-setsize`, dentro de uma tabela normal. As linhas de uma tabela simples não podem ser expandidas nem aninhadas, por isso estes atributos não são suportados aí.

Em ambos os casos, um leitor de ecrã pode anunciar o estado errado, ou ignorar o atributo, e a informação que o autor queria transmitir nunca chega.

## A quem afeta

- Utilizadores de leitores de ecrã, que podem ouvir "não marcada" numa caixa que está marcada, ou não saber que uma linha pode ser expandida.
- Utilizadores de linhas braille, que recebem o mesmo estado errado ou em falta.
- Utilizadores de controlo por voz, cujas ferramentas descrevem os controlos a partir da mesma informação.

## Como corrigir

1. Nas caixas de verificação nativas, remova `aria-checked` e deixe o atributo e a propriedade `checked` transmitir o estado. Para um estado "parcialmente marcado", defina antes a propriedade `indeterminate` do elemento por script.
2. Se por algum motivo precisar de manter `aria-checked`, assegure que o script o atualiza sempre que a caixa muda, para que os dois nunca se contradigam. Removê-lo é mais simples e mais seguro.
3. Para linhas de tabela que se expandem, recolhem ou aninham, decida se a tabela é realmente uma grelha em árvore. Se for, defina `role="treegrid"` no `<table>` e implemente o comportamento de teclado de que uma grelha em árvore precisa.
4. Se a tabela for uma tabela de dados simples, remova das linhas os atributos próprios das árvores e apresente o controlo de mostrar/ocultar como um botão dentro de uma célula, com `aria-expanded` nesse botão.
5. A verificação assinala a contradição; uma pessoa tem ainda de confirmar que o estado restante corresponde ao que é mostrado no ecrã.

## Exemplos

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Enviar-me a newsletter</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Enviar-me a newsletter</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Faturas 2025</td><td>12 ficheiros</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Faturas 2025</button></td>
    <td>12 ficheiros</td>
  </tr>
</table>
```
