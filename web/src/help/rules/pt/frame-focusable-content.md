---
title: Permitir que os utilizadores de teclado cheguem ao conteúdo dos frames
criteria: 2.1.1
---

## O que significa

Um `<iframe>` ou `<frame>` tem `tabindex="-1"`, mas o documento que contém tem ligações, botões, campos de formulário ou outros elementos que podem receber o foco. Um `tabindex` negativo num frame retira-o da ordem de tabulação e, em vários navegadores, isso significa também que a tecla Tab nunca entra no documento incorporado. Todos os elementos interativos no seu interior só podem então ser usados com o rato ou por toque.

Os autores acrescentam muitas vezes `tabindex="-1"` para impedir que um conteúdo incorporado "roube" o foco, ou por julgarem que o frame é decorativo. Se o frame contiver algo que uma pessoa possa operar, como um leitor de vídeo, um mapa, um formulário de pagamento ou um widget de conversação, essa suposição deixa de fora os utilizadores de teclado.

A verificação só consegue analisar o interior dos frames cujo conteúdo lhe é permitido ler. Um frame carregado de outra origem pode ser ignorado, por isso uma pessoa tem ainda de percorrer com a tecla Tab os conteúdos incorporados de terceiros.

## A quem afeta

- Pessoas que usam apenas o teclado, incluindo muitas com deficiências motoras ou tremores.
- Utilizadores de leitores de ecrã, que percorrem a página com o teclado e podem nunca ouvir os controlos do frame.
- Pessoas que usam manípulos ou outros dispositivos de entrada que funcionam como um teclado.
- Utilizadores experientes que simplesmente preferem o teclado e perdem o acesso a parte da página.

## Como corrigir

1. Remova `tabindex="-1"` do frame se o seu conteúdo tiver algo focável. Os frames fazem parte da ordem de tabulação por si; raramente precisam de um `tabindex`.
2. Se o frame tiver mesmo de ficar oculto para todos, oculte-o completamente com o atributo `hidden` ou com `display: none`, em vez de apenas o retirar da ordem de tabulação.
3. Se o conteúdo incorporado for puramente decorativo e não tiver controlos, assegure que o documento dentro do frame também não tem elementos focáveis, para que o frame não tenha de ser ignorado.
4. Depois da alteração, percorra a página com a tecla Tab e confirme que o foco entra no frame, passa pelos seus controlos por uma ordem lógica e volta a sair.
5. Nos conteúdos incorporados de terceiros, consulte as definições do fornecedor; alguns oferecem uma opção que mantém os seus controlos acessíveis pelo teclado.

## Exemplos

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Reservar uma mesa"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Reservar uma mesa"></iframe>
```
