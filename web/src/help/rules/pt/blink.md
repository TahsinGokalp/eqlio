---
title: Remover o texto intermitente criado com o elemento blink
criteria: 2.2.2
---

## O que significa

A página usa um elemento `<blink>`. Era uma forma não normalizada de fazer o texto piscar, e não faz parte do HTML. Os navegadores modernos já não o animam, mas qualquer navegador ou ferramenta que ainda o faça não dá aos utilizadores forma de parar a intermitência.

A WCAG exige que tudo o que pisca, se desloca ou se move automaticamente durante mais de cinco segundos, em paralelo com outro conteúdo, possa ser colocado em pausa, parado ou ocultado. `<blink>` não oferece nenhum controlo desse tipo. Mesmo onde não pisca, é código inválido que não acrescenta significado e pode confundir as ferramentas que processam a página.

A verificação automática limita-se a encontrar o elemento. Não consegue dizer se uma animação CSS ou um script noutro sítio faz o texto piscar da mesma forma; procure esses casos manualmente.

## A quem afeta

- Pessoas com défices de atenção ou deficiências cognitivas, que se distraem com conteúdo em movimento e podem não conseguir concentrar-se no resto da página.
- Pessoas com baixa visão ou dificuldades de leitura, que não conseguem ler um texto que está sempre a desaparecer.
- Utilizadores de ampliadores de ecrã, que podem perder o ponto onde estavam quando o conteúdo muda.
- Pessoas com fotossensibilidade, para quem o conteúdo intermitente pode ser incómodo.

## Como corrigir

1. Elimine o elemento `<blink>` e mantenha o seu texto num elemento adequado como `<strong>` ou `<span>`.
2. Se precisar de chamar a atenção para algo, use um realce estático: negrito, uma cor com contraste suficiente, um ícone ou um cabeçalho.
3. Não recrie o efeito com uma animação CSS ou um script. Se o movimento for mesmo necessário, pare-o em cinco segundos ou disponibilize um botão de pausa visível.
4. Respeite a definição `prefers-reduced-motion` em todas as animações que mantiver.
5. Assegure que o significado não depende apenas do realce visual; palavras como "Importante:" ajudam toda a gente.

## Exemplos

```html incorrect
<p><blink>Os saldos acabam esta noite!</blink></p>
```

```html correct
<p><strong>Os saldos acabam esta noite!</strong></p>
```
