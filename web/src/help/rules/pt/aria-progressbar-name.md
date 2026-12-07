---
title: Dar um nome a cada barra de progresso
criteria: 1.1.1
---

## O que significa

Um elemento com `role="progressbar"` não tem nome acessível. Uma barra de progresso mostra em que ponto está uma tarefa, como um carregamento, uma instalação ou um formulário com vários passos. Quem vê compreende-a pela sua posição e por algum texto próximo. A tecnologia de apoio consegue comunicar o valor, mas sem nome um leitor de ecrã diz apenas "barra de progresso, 45 por cento", e o utilizador não sabe a que tarefa pertence.

Isto é mais importante quando várias coisas estão a carregar ao mesmo tempo, ou quando a barra de progresso aparece depois de uma ação e o utilizador precisa de saber que está relacionada com o que acabou de fazer.

A verificação encontra barras de progresso sem nome. Não consegue dizer se o nome descreve a tarefa com clareza, nem se o valor é atualizado à medida que a tarefa avança.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem uma percentagem sem contexto.
- Utilizadores de linhas braille, que leem o mesmo valor sem etiqueta.
- Pessoas com deficiências cognitivas que dependem de etiquetas claras para compreender o que está a acontecer na página.

## Como corrigir

1. Se houver texto visível que descreva a tarefa, dê-lhe um `id` e faça referência a ele com `aria-labelledby` na barra de progresso.
2. Se não houver texto visível, acrescente um `aria-label` como "A carregar relatorio.pdf".
3. Considere o elemento nativo `<progress>`, com uma etiqueta `<label for>`.
4. Mantenha `aria-valuenow` atualizado à medida que a tarefa avança. Se o progresso não puder ser medido, omita `aria-valuenow` para que a barra seja comunicada como indeterminada.
5. Use `aria-valuetext` quando um simples número não for claro, por exemplo "Passo 2 de 4".
6. Quando a tarefa terminar, informe o utilizador, por exemplo com uma mensagem de estado, em vez de deixar a barra desaparecer sem aviso.

## Exemplos

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="A carregar relatorio.pdf">
  <div class="bar" style="width: 45%"></div>
</div>
```
