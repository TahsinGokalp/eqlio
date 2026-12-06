---
title: Substituir o texto em movimento de marquee por conteúdo estático
criteria: 2.2.2
---

## O que significa

A página utiliza um elemento `<marquee>`. Este faz com que texto ou imagens se desloquem sozinhos pelo ecrã e não oferece nenhuma forma integrada de o utilizador colocar o movimento em pausa, pará-lo ou ocultá-lo. O elemento está obsoleto em HTML e os navegadores tratam-no de forma inconsistente.

O conteúdo em movimento é difícil de ler e difícil de ignorar. O texto que não para de se deslocar pode passar completamente despercebido a quem lê devagar, e o movimento desvia a atenção do resto da página. O conteúdo que se move durante mais de cinco segundos ao lado de outro conteúdo precisa de uma forma de o utilizador o colocar em pausa, parar ou ocultar, e `<marquee>` não tem nenhuma.

A verificação encontra o próprio elemento. Não deteta outros tipos de conteúdo em movimento, como animações CSS ou faixas de notícias feitas com scripts, que têm de ser revistos por uma pessoa segundo o mesmo requisito.

## Quem é afetado

- As pessoas com incapacidades cognitivas ou ligadas à atenção, que têm dificuldade em concentrar-se no resto da página enquanto algo não para de se mover.
- As pessoas com baixa visão ou dificuldades de leitura, incluindo a dislexia, que não conseguem ler o texto em movimento com rapidez suficiente.
- Os utilizadores de ampliadores de ecrã, que veem apenas parte do ecrã e perdem o texto em movimento quando este sai da vista.
- As pessoas com perturbações vestibulares, para quem o movimento pode causar mal-estar.

## Como corrigir

1. Remova o elemento `<marquee>` e mostre o seu conteúdo como texto normal e estático.
2. Se o conteúdo for uma lista de notícias ou de avisos, mostre-a como uma lista curta, ou mostre um item de cada vez e permita passar de item em item com botões.
3. Se tiver mesmo de manter o movimento, construa-o com CSS ou com um script e forneça um controlo visível de pausa ou de paragem que funcione com o teclado.
4. Respeite a media query `prefers-reduced-motion`, desativando a animação para quem pede menos movimento.
5. Certifique-se de que a mensagem completa está disponível sem ter de esperar que passe pelo ecrã.

## Exemplos

```html incorrect
<marquee>Os nossos escritórios estão fechados na segunda-feira para manutenção.</marquee>
```

```html correct
<p class="notice">Os nossos escritórios estão fechados na segunda-feira para manutenção.</p>
```
