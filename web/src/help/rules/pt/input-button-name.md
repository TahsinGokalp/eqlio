---
title: Dar uma etiqueta de texto aos botões de entrada
criteria: 4.1.2
---

## O que significa

Um `<input>` do tipo `button`, `submit` ou `reset` não tem nome acessível. Nestes botões, a etiqueta visível vem do atributo `value`. Um input `type="button"` sem `value`, ou com um valor vazio, aparece como um botão em branco, e as tecnologias de apoio anunciam apenas "botão", sem nada que diga o que faz.

Os inputs de submissão e de reposição recebem do navegador uma etiqueta predefinida ("Submeter", "Repor") quando falta `value`, pelo que normalmente passam. A regra assinala-os mesmo assim quando `value=""` é definido explicitamente, o que remove essa predefinição.

A verificação consegue saber se existe um nome. Não consegue saber se "Ir" ou "OK" é suficientemente claro no contexto; uma pessoa deve ler a etiqueta ao lado do formulário a que pertence.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que ouvem "botão" sem qualquer indicação do que fará.
- Os utilizadores de controlo por voz, que precisam de um nome para dizer e premir o botão.
- Os utilizadores que veem, que encontram um controlo vazio ou pouco claro quando falta o `value`.
- As pessoas com incapacidades cognitivas, que dependem de etiquetas claras e específicas.

## Como corrigir

1. Adicione um atributo `value` que diga o que o botão faz: `value="Pesquisar"`, `value="Adicionar ao carrinho"`.
2. Prefira um verbo específico a um genérico; "Enviar mensagem" é mais claro do que "Submeter".
3. Se precisar de um ícone ou de conteúdo mais complexo, utilize antes um elemento `<button>`, que pode conter texto e imagens.
4. Utilize `aria-label` apenas quando não houver forma de dar texto visível ao botão, e mantenha-o coerente com o ícone apresentado.
5. Remova `value=""` dos inputs de submissão e de reposição, a menos que o substitua por texto real.
6. Evite `type="reset"` sempre que possível; é fácil de premir por engano e apaga o que o utilizador introduziu.

## Exemplos

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Aplicar filtros" onclick="applyFilters()">
<input type="submit" value="Enviar mensagem">
```
