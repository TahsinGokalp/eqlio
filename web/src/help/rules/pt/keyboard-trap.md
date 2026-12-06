---
title: Permitir que o foco do teclado saia de todas as partes da página
criteria: 2.1.2
---

## O que significa

Os utilizadores de teclado têm de conseguir mover o foco para dentro de uma parte da página e voltar a sair dela apenas com o teclado. Um bloqueio do teclado é um ponto onde o foco fica preso: a tecla Tab volta sempre ao mesmo elemento, ou anda à volta dentro do mesmo grupo de elementos, e nenhuma tecla o faz sair. Leitores multimédia incorporados, editores e caixas de diálogo mal construídas são causas frequentes.

Durante a análise, um navegador real percorre a página com a tecla Tab e, quando o foco deixa de avançar, experimenta a tecla Escape. A verificação reporta uma falha quando a tecla Tab mantém o foco num elemento, ou o faz andar à volta dentro de uma parte da página que não tem nenhum botão nem ligação, e a tecla Escape não o liberta. Reporta essa parte para revisão quando o foco anda à volta dentro de uma parte que tem botões ou ligações e a tecla Escape não o liberta, porque um deles pode fechá-la, como o botão de fechar de uma caixa de diálogo.

A verificação utiliza apenas as teclas Tab e Escape. Um widget pode ser abandonado de outra forma documentada, e uma pessoa tem de decidir se essa forma é clara para os utilizadores. Verifique as partes reportadas com o teclado.

## Quem é afetado

- Os utilizadores de teclado, que não conseguem chegar ao resto da página e podem ter de a recarregar ou desistir.
- Os utilizadores de leitores de ecrã, que percorrem a página com o teclado.
- As pessoas que utilizam manípulos ou outros meios de entrada semelhantes a um teclado.

## Como corrigir

1. Permita que Tab e Shift+Tab movam o foco para fora de todos os widgets, incluindo leitores multimédia incorporados e editores de texto.
2. Se um widget precisar da tecla Tab para si, informe os utilizadores, antes de entrarem nele, de como sair, e garanta que essa forma funciona.
3. As caixas de diálogo que mantêm o foco no seu interior enquanto estão abertas têm de fechar com a tecla Escape e com um botão de fechar visível.
4. Quando uma caixa de diálogo fecha, devolva o foco ao elemento que a abriu.
5. Percorra toda a página com Tab e Shift+Tab e verifique que consegue sempre avançar.

## Exemplos

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Editar morada</h2>
  …
  <button type="button" onclick="closeDialog()">Fechar</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
